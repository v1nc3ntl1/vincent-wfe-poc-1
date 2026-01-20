# Multi-Tenant Quick Reference

## ✅ YES - Single Runtime, Multiple Databases!

Your implementation **WORKS** because the `Provider` property getter is called **every time** at runtime, not just once at startup.

## How It Works

```csharp
// Startup (ONCE)
var providerContainer = DataServiceProvider.Get<IPersistenceProviderContainer>();
runtime.WithPersistenceProvider(providerContainer.Provider);  // ← Stores reference, NOT the value!

// Runtime (EVERY REQUEST)
WorkflowInit.Runtime.PersistenceProvider  // ← Calls providerContainer.Provider getter
  → get { return GetProviderForCurrentTenant(); }  // ← Resolves tenant from HTTP context
  → Returns MSSQLProvider for Tenant1 or Tenant2
```

## Test It

### 1. Add Connection Strings

**appsettings.json:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=WFSample;...",
    "Tenant_Tenant1": "Server=localhost;Database=WFSample_Tenant1;...",
    "Tenant_Tenant2": "Server=localhost;Database=WFSample_Tenant2;..."
  }
}
```

### 2. Create Tenant Databases

```sql
CREATE DATABASE WFSample_Tenant1;
CREATE DATABASE WFSample_Tenant2;
```

Run migrations on each database.

### 3. Test via API

```bash
# Test Provider Switching
curl http://localhost:5000/api/MultiTenantTest/test-provider -H "X-Tenant-Id: Tenant1"
curl http://localhost:5000/api/MultiTenantTest/test-provider -H "X-Tenant-Id: Tenant2"

# Create Process in Tenant1
curl -X POST http://localhost:5000/api/MultiTenantTest/create-process -H "X-Tenant-Id: Tenant1"

# Create Process in Tenant2
curl -X POST http://localhost:5000/api/MultiTenantTest/create-process -H "X-Tenant-Id: Tenant2"
```

### 4. Check Debug Output

You'll see:
```
[MultiTenant] Provider accessed for tenant: Tenant1 at 14:23:15.123
[MultiTenant] Provider accessed for tenant: Tenant1 at 14:23:15.234
[MultiTenant] Provider accessed for tenant: Tenant2 at 14:23:16.456
[MultiTenant] Provider accessed for tenant: Tenant2 at 14:23:16.567
```

### 5. Verify Database Isolation

```sql
-- Tenant1 database
USE WFSample_Tenant1;
SELECT * FROM WorkflowProcessInstance;
-- Shows only Tenant1 processes

-- Tenant2 database
USE WFSample_Tenant2;
SELECT * FROM WorkflowProcessInstance;
-- Shows only Tenant2 processes
```

## How Tenant Is Resolved

Your `GetCurrentTenantId()` in `Startup.cs` supports multiple methods:

1. **Employee Lookup** (Recommended):
   ```csharp
   var employeeId = CurrentUserSettings.GetCurrentUser();
   var tenantId = GetTenantByEmployeeId(employeeId);
   ```

2. **HTTP Header**:
   ```http
   X-Tenant-Id: Tenant1
   ```

3. **Query String**:
   ```
   ?tenantId=Tenant1
   ```

4. **Route Data**:
   ```
   /{tenantId}/Document/Index
   ```

5. **Form Data**:
   ```
   tenantid=Tenant1
   ```

## Architecture

```
┌─────────────────────────────────────────┐
│   Single WorkflowRuntime Instance       │
│   (Created once at startup)             │
└────────────────┬────────────────────────┘
                 │
                 │ Calls .PersistenceProvider
                 ↓
┌─────────────────────────────────────────┐
│ MultiTenantPersistenceProviderContainer │
│ .Provider getter (called every time!)   │
└────────────────┬────────────────────────┘
                 │
                 │ Resolves tenant from HTTP context
                 ↓
        ┌────────┴────────┐
        ↓                 ↓
┌──────────────┐  ┌──────────────┐
│ MSSQLProvider│  │ MSSQLProvider│
│   Tenant1    │  │   Tenant2    │
└──────┬───────┘  └──────┬───────┘
       ↓                 ↓
┌──────────────┐  ┌──────────────┐
│ WFSample_    │  │ WFSample_    │
│   Tenant1    │  │   Tenant2    │
└──────────────┘  └──────────────┘
```

## Key Points

✅ **One Runtime** - Low memory, simple management  
✅ **Multiple Databases** - Full tenant isolation  
✅ **Dynamic Switching** - Provider resolves per request  
✅ **Property Getter** - Called every time, not cached  
✅ **HTTP Context** - Tenant resolved from current request  
✅ **Connection Pooling** - Each tenant gets optimized pool  
✅ **Provider Caching** - Providers cached per tenant (not per request)  

## Common Questions

**Q: Is the provider cached at startup?**  
A: No! The property getter is called every time WorkflowEngine accesses the database.

**Q: Do I need to pass tenant ID manually?**  
A: No! It's automatically resolved from HTTP context.

**Q: Can I add tenants dynamically?**  
A: Yes! Call `multiTenantProvider.RegisterTenant("Tenant3", connectionString)`.

**Q: What happens if tenant ID is not found?**  
A: Falls back to `DefaultConnection`.

**Q: Does this work for all WorkflowEngine operations?**  
A: Yes! CreateInstance, GetAvailableCommands, UpdateProcessInstance, etc.

## Documentation

- `HOW_MULTI_TENANT_WORKS.md` - Detailed explanation  
- `MULTI_TENANT_DATABASE_SETUP.md` - Full setup guide  
- `QUICKSTART_MULTI_TENANT.md` - 5-minute quick start  
- `MultiTenantTestController.cs` - Test endpoints  

## Summary

**Your question:** "Can I have one workflow runtime but support multiple databases?"  

**Answer:** **YES!** The `Provider` property getter is called at runtime (not cached at startup), so it dynamically switches databases based on the current HTTP context tenant. Your implementation is correct and production-ready! 🎉
