# Multi-Tenant Database Configuration Guide

## Overview
This guide shows how to configure WorkflowEngine.NET Core to use **separate databases per tenant**, similar to the `AddWorkflowTenants` method in WorkflowEngine Web API.

## Architecture

```
Tenant A → Database: WFSample_TenantA
Tenant B → Database: WFSample_TenantB  
Tenant C → Database: WFSample_TenantC
```

Each tenant gets their own isolated database instance with separate workflow schemes, processes, and history.

---

## Implementation Steps

### Step 1: Configure Connection Strings

Add tenant-specific connection strings to `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WFSample;Trusted_Connection=True;MultipleActiveResultSets=true",
    
    "Tenant_CompanyA": "Server=localhost;Database=WFSample_CompanyA;Trusted_Connection=True;MultipleActiveResultSets=true",
    "Tenant_CompanyB": "Server=localhost;Database=WFSample_CompanyB;Trusted_Connection=True;MultipleActiveResultSets=true",
    "Tenant_CompanyC": "Server=localhost;Database=WFSample_CompanyC;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

### Step 2: Register Multi-Tenant Provider

Update `autofac.json` to use the new `MultiTenantPersistenceProviderContainer`:

```json
{
  "components": [
    {
      "type": "WF.Sample.MsSql.Implementation.MultiTenantPersistenceProviderContainer, WF.Sample.MsSql",
      "services": [
        {
          "type": "OptimaJet.Workflow.Core.Persistence.IPersistenceProviderContainer, OptimaJet.Workflow.Core"
        }
      ],
      "instanceScope": "single-instance",
      "injectProperties": true
    }
  ]
}
```

### Step 3: Create Tenant Databases

Run this SQL script to create separate databases for each tenant:

```sql
-- Create database for Tenant A
CREATE DATABASE WFSample_CompanyA;
GO

-- Create database for Tenant B
CREATE DATABASE WFSample_CompanyB;
GO

-- Create database for Tenant C
CREATE DATABASE WFSample_CompanyC;
GO

-- For each database, run the WorkflowEngine schema migration
-- You can use the same migration scripts from WF.Sample.Business\Scripts\
```

Alternatively, use Entity Framework migrations:

```powershell
# Navigate to WF.Sample.MsSql project
cd WF.Sample.MsSql

# Update each tenant database
dotnet ef database update --connection "Server=localhost;Database=WFSample_CompanyA;Trusted_Connection=True;"
dotnet ef database update --connection "Server=localhost;Database=WFSample_CompanyB;Trusted_Connection=True;"
dotnet ef database update --connection "Server=localhost;Database=WFSample_CompanyC;Trusted_Connection=True;"
```

### Step 4: Tenant ID Resolution

The `MultiTenantPersistenceProviderContainer` supports multiple ways to identify the current tenant:

#### Option 1: From Employee (Recommended)
Create a helper to get tenant from current user:

```csharp
// Add to MultiTenantPersistenceProviderContainer.cs
private async Task<string> GetTenantIdFromEmployee(Guid employeeId)
{
    var employeeRepo = DataServiceProvider.Get<IEmployeeRepository>();
    var employee = await employeeRepo.GetAsync(employeeId);
    
    if (employee?.TenantId != null)
    {
        return employee.TenantId.Value.ToString();
    }
    
    return null;
}
```

Update `GetCurrentTenantId()`:

```csharp
private string GetCurrentTenantId()
{
    var httpContext = _httpContextAccessor?.HttpContext;
    if (httpContext == null) return null;

    // Get from CurrentUserSettings
    var employeeId = CurrentUserSettings.GetCurrentUser(httpContext);
    var tenantId = GetTenantIdFromEmployee(employeeId).Result;
    
    if (!string.IsNullOrEmpty(tenantId))
        return tenantId;
    
    // Fallback to other methods...
}
```

#### Option 2: From HTTP Header
Client passes tenant ID in header:

```javascript
fetch('/api/workflow', {
  headers: {
    'X-Tenant-Id': 'CompanyA'
  }
})
```

#### Option 3: From Query String
```
https://yourapp.com/Designer/Index?tenantId=CompanyA
```

#### Option 4: From Route
```csharp
// In Startup.cs routing
endpoints.MapControllerRoute(
    name: "tenant",
    pattern: "{tenantId}/{controller=Document}/{action=Index}/{id?}");
```

URL: `https://yourapp.com/CompanyA/Designer/Index`

---

## Advanced Configuration

### Dynamic Database Creation

Add a method to create databases on-the-fly when new tenants register:

```csharp
public class TenantService
{
    private readonly IConfiguration _config;
    private readonly MultiTenantPersistenceProviderContainer _providerContainer;
    
    public async Task<bool> CreateTenantDatabase(string tenantId)
    {
        var baseConnectionString = _config.GetConnectionString("DefaultConnection");
        var builder = new SqlConnectionStringBuilder(baseConnectionString);
        
        // Create new database
        builder.InitialCatalog = $"WFSample_{tenantId}";
        var newDbName = builder.InitialCatalog;
        builder.InitialCatalog = "master";
        
        using (var connection = new SqlConnection(builder.ConnectionString))
        {
            await connection.OpenAsync();
            var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE [{newDbName}]";
            await command.ExecuteNonQueryAsync();
        }
        
        // Run migrations on new database
        builder.InitialCatalog = newDbName;
        await RunMigrations(builder.ConnectionString);
        
        // Register with provider container
        _providerContainer.RegisterTenant(tenantId, builder.ConnectionString);
        
        return true;
    }
}
```

### Pre-warming Tenant Connections

Register all tenants at startup for better performance:

```csharp
// In Startup.cs Configure method
public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
{
    // ... existing code ...
    
    // Pre-register all known tenants
    var multiTenantProvider = Container.Resolve<IPersistenceProviderContainer>() 
        as MultiTenantPersistenceProviderContainer;
    
    if (multiTenantProvider != null)
    {
        multiTenantProvider.RegisterTenant("CompanyA", 
            Configuration.GetConnectionString("Tenant_CompanyA"));
        multiTenantProvider.RegisterTenant("CompanyB", 
            Configuration.GetConnectionString("Tenant_CompanyB"));
        multiTenantProvider.RegisterTenant("CompanyC", 
            Configuration.GetConnectionString("Tenant_CompanyC"));
    }
    
    Runtime = WorkflowInit.Create(new DataServiceProvider(Container));
}
```

### Connection String Patterns

For dynamic tenant databases, use naming conventions:

```csharp
private string ModifyConnectionStringForTenant(string baseConnectionString, string tenantId)
{
    var builder = new SqlConnectionStringBuilder(baseConnectionString);
    
    // Pattern 1: Separate database on same server
    builder.InitialCatalog = $"WFSample_{tenantId}";
    
    // Pattern 2: Separate server per tenant
    // builder.DataSource = $"tenant-{tenantId}.database.windows.net";
    
    // Pattern 3: Schema-based separation (single database)
    // Keep same database, use SchemaName filter in queries
    // builder.InitialCatalog = "WFSample";
    // Note: Would need to modify queries to include schema
    
    return builder.ConnectionString;
}
```

---

## Testing Multi-Tenancy

### Test Script

```csharp
[Fact]
public async Task TestTenantIsolation()
{
    // Create process for Tenant A
    var processIdA = await CreateProcessForTenant("CompanyA", "SimpleWF");
    
    // Create process for Tenant B
    var processIdB = await CreateProcessForTenant("CompanyB", "SimpleWF");
    
    // Verify isolation: Tenant A cannot see Tenant B's process
    var tenantAProcesses = await GetProcessesForTenant("CompanyA");
    Assert.Contains(processIdA, tenantAProcesses);
    Assert.DoesNotContain(processIdB, tenantAProcesses);
}
```

### Manual Testing

1. **Switch Tenant via Header:**
   ```powershell
   curl http://localhost:5000/Designer/Index -H "X-Tenant-Id: CompanyA"
   ```

2. **Switch Tenant via Query:**
   ```
   http://localhost:5000/Designer/Index?tenantId=CompanyB
   ```

3. **Verify Database Separation:**
   ```sql
   -- Check CompanyA database
   USE WFSample_CompanyA;
   SELECT * FROM WorkflowProcessInstance;
   
   -- Check CompanyB database
   USE WFSample_CompanyB;
   SELECT * FROM WorkflowProcessInstance;
   ```

---

## Migration from Single-Database

If you're migrating from current single-database setup:

### Step 1: Export Tenant Data

```sql
-- Export Tenant A data
SELECT * INTO TempProcessInstances_A 
FROM WorkflowProcessInstance wpi
INNER JOIN TenantWorkflowScheme tws ON wpi.SchemeCode = tws.SchemeCode
WHERE tws.TenantId = 'CompanyA-GUID';

-- Repeat for other tables...
```

### Step 2: Import into Tenant Database

```sql
-- In WFSample_CompanyA database
INSERT INTO WorkflowProcessInstance 
SELECT * FROM WFSample.dbo.TempProcessInstances_A;
```

### Step 3: Update Application

1. Add `MultiTenantPersistenceProviderContainer`
2. Configure connection strings
3. Update `autofac.json`
4. Deploy and test

### Step 4: Remove Old Tenant Tables

After successful migration, you can drop the tenant association tables from the original single database:

```sql
-- Optional: Drop old multi-tenancy tables
DROP TABLE TenantWorkflowScheme;
DROP TABLE TenantEmployee;
```

---
### Script to add new employee to tenant2

```
--  Insert into Tenant values(NEWID(), 'Tenant2')
-- 84EEB904-A3F1-4EF0-9436-AB7C71EAFC6B
Insert into Employee values (NEWID(), 'hagred', 'B14F5D81-5B0D-4ACC-92B8-27CBBE39086B', 0)
-- 398EE323-B503-41E5-8234-776E393C0559

Insert into TenantEmployee values (NEWID(), '398EE323-B503-41E5-8234-776E393C0559', '84EEB904-A3F1-4EF0-9436-AB7C71EAFC6B')
-- 40E6DCB6-7CDE-4525-A19F-4EE1FA89116C

Insert into EmployeeRole values ('398EE323-B503-41E5-8234-776E393C0559', '71FFFB5B-B707-4B3C-951C-C37FDFCC8DFB')
```

## Comparison: WorkflowEngine Core vs Web API

| Feature | WorkflowEngine Core (Your Setup) | WorkflowEngine Web API |
|---------|----------------------------------|------------------------|
| Multi-tenancy | Custom `IPersistenceProviderContainer` | Built-in `AddWorkflowTenants()` |
| Configuration | Manual DI registration | Fluent API configuration |
| Connection switching | HTTP context resolution | Automatic from API key |
| Setup complexity | Medium (need custom class) | Easy (built-in) |

**WorkflowEngine Web API Example:**
```csharp
services.AddWorkflowEngine()
    .AddWorkflowTenants(tenants =>
    {
        tenants.AddTenant("CompanyA", "connection-string-A");
        tenants.AddTenant("CompanyB", "connection-string-B");
    });
```

**WorkflowEngine Core (Your Custom Solution):**
```csharp
// Create MultiTenantPersistenceProviderContainer
// Register in autofac.json
// Implement tenant resolution logic
// See implementation in this guide
```

---

## Security Considerations

1. **Connection String Security:**
   - Store in Azure Key Vault or AWS Secrets Manager
   - Use environment variables for production
   - Encrypt `appsettings.json` in production

2. **Tenant Validation:**
   ```csharp
   private bool IsValidTenant(string tenantId)
   {
       var allowedTenants = _config.GetSection("AllowedTenants").Get<string[]>();
       return allowedTenants?.Contains(tenantId) ?? false;
   }
   ```

3. **Prevent Tenant Hopping:**
   - Always validate tenant belongs to current user
   - Don't trust client-provided tenant ID blindly
   - Use secure employee → tenant lookup

---

## Performance Optimization

### Connection Pooling

Each tenant database gets its own connection pool. Monitor with:

```sql
SELECT 
    DB_NAME(database_id) as DatabaseName,
    COUNT(*) as ConnectionCount
FROM sys.dm_exec_connections
GROUP BY database_id;
```

### Caching

Cache tenant → connection string mappings:

```csharp
private readonly MemoryCache _tenantConnectionCache;

private string GetCachedConnectionString(string tenantId)
{
    return _tenantConnectionCache.GetOrCreate(
        $"tenant_conn_{tenantId}",
        entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromMinutes(30);
            return BuildConnectionString(tenantId);
        });
}
```

---

## Troubleshooting

### Issue: "Cannot resolve IPersistenceProviderContainer"

**Solution:** Ensure `autofac.json` has the correct type registration and `injectProperties: true`.

### Issue: "Login failed for user" on tenant database

**Solution:** Ensure SQL Server login has access to all tenant databases:

```sql
USE WFSample_CompanyA;
CREATE USER [YourAppUser] FOR LOGIN [YourAppLogin];
EXEC sp_addrolemember 'db_owner', 'YourAppUser';
```

### Issue: Default connection always used

**Solution:** Debug `GetCurrentTenantId()` to ensure tenant ID is correctly resolved from HTTP context.

---

## Summary

You now have a **full multi-tenant database solution** similar to WorkflowEngine Web API's `AddWorkflowTenants`:

✅ Separate database per tenant  
✅ Automatic connection switching  
✅ Tenant resolution from HTTP context  
✅ Dynamic database registration  
✅ Complete data isolation  

The `MultiTenantPersistenceProviderContainer` provides the same functionality as Web API's built-in multi-tenancy, but with more flexibility for customization.
