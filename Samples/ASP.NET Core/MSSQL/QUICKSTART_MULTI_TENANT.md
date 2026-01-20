# Quick Start: Multi-Tenant Database Setup

## What This Does

Configures WorkflowEngine to use **separate databases per tenant** - each tenant gets isolated workflow data.

## 5-Minute Setup

### 1. Update autofac.json

Replace the existing `PersistenceProviderContainer` registration:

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

### 2. Add Connection Strings to appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WFSample;Trusted_Connection=True;",
    
    "Tenant_CompanyA": "Server=localhost;Database=WFSample_CompanyA;Trusted_Connection=True;",
    "Tenant_CompanyB": "Server=localhost;Database=WFSample_CompanyB;Trusted_Connection=True;"
  }
}
```

### 3. Create Tenant Databases

```sql
CREATE DATABASE WFSample_CompanyA;
CREATE DATABASE WFSample_CompanyB;
GO
```

Run migrations on each:

```powershell
dotnet ef database update --connection "Server=localhost;Database=WFSample_CompanyA;Trusted_Connection=True;"
dotnet ef database update --connection "Server=localhost;Database=WFSample_CompanyB;Trusted_Connection=True;"
```

### 4. Test It

The system now automatically:
- ✅ Gets current employee from HTTP context
- ✅ Looks up employee's tenant from database
- ✅ Switches to tenant-specific database
- ✅ All workflow operations use tenant's database

## How It Works

```
Request → CurrentUserSettings.GetCurrentUser()
       → Employee.TenantId
       → Connection string "Tenant_{TenantId}"
       → Separate database per tenant
```

## Testing

```csharp
// Login as Employee from Tenant A
// Create workflow process
// Process is stored in WFSample_CompanyA database

// Login as Employee from Tenant B  
// Create workflow process
// Process is stored in WFSample_CompanyB database
```

## Need More Control?

You can also pass tenant ID via:

**Query String:**
```
/Designer/Index?tenantId=CompanyA
```

**HTTP Header:**
```javascript
fetch('/api/workflow', {
  headers: { 'X-Tenant-Id': 'CompanyA' }
})
```

**Route:**
```
/{tenantId}/Designer/Index
```

## Files Created

- ✅ `MultiTenantPersistenceProviderContainer.cs` - Main implementation
- ✅ `TenantHelper.cs` - Helper methods
- ✅ `MULTI_TENANT_DATABASE_SETUP.md` - Full documentation

## What's Next?

See `MULTI_TENANT_DATABASE_SETUP.md` for:
- Dynamic database creation
- Security best practices
- Performance optimization
- Migration from single-database
- Troubleshooting

## Rollback

To go back to single database:

1. Revert `autofac.json` to use `PersistenceProviderContainer`
2. Remove tenant connection strings from `appsettings.json`
3. Restart application

Your data remains safe in the tenant databases for future use.
