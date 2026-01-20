# WorkflowEngine Multi-Tenancy: The Reality

## The Truth About WorkflowEngine Core

After extensive investigation, here's what we discovered:

### ❌ What Doesn't Work

**WorkflowEngine.NET Core Runtime does NOT support multiple databases with a single runtime instance.**

Why? The `WorkflowRuntime` caches the `PersistenceProvider` at initialization:

```csharp
// During startup (no HTTP context)
runtime.WithPersistenceProvider(provider)  // ← Provider is cached forever
```

Once set, WorkflowEngine uses this **same provider** for all operations, regardless of HTTP context.

### ✅ What DOES Work

**Option 1: Single Database with Logical Tenant Separation (RECOMMENDED)**

Your current implementation:
- One database
- `TenantEmployee` table links employees to tenants
- `TenantWorkflowScheme` table links schemes to tenants
- `SchemeActionMapping` table filters actions per scheme
- Filter data in controllers based on employee's tenant

```csharp
// In controllers
var currentEmployee = CurrentUserSettings.GetCurrentUser();
var tenantSchemes = await _tenantSchemeRepo.GetByTenantIdAsync(employee.TenantId);
var documents = await _documentRepo.GetBySchemeCodesAsync(tenantSchemes.Select(s => s.SchemeCode));
```

**Pros:**
- ✅ Already implemented and working
- ✅ Simple architecture
- ✅ One database to manage
- ✅ No code changes needed

**Cons:**
- ❌ No physical database isolation
- ❌ All tenant data in same database

---

**Option 2: Multiple WorkflowRuntime Instances (One Per Tenant)**

Create separate runtime instances:

```csharp
public class MultiTenantRuntimeManager
{
    private readonly Dictionary<string, WorkflowRuntime> _runtimes;
    
    public MultiTenantRuntimeManager(IConfiguration config)
    {
        _runtimes = new Dictionary<string, WorkflowRuntime>();
        
        // Create runtime for Tenant1
        var provider1 = new MSSQLProvider(config.GetConnectionString("Tenant_Tenant1"));
        _runtimes["Tenant1"] = CreateRuntime(provider1);
        
        // Create runtime for Tenant2
        var provider2 = new MSSQLProvider(config.GetConnectionString("Tenant_Tenant2"));
        _runtimes["Tenant2"] = CreateRuntime(provider2);
    }
    
    public WorkflowRuntime GetRuntimeForTenant(string tenantId)
    {
        return _runtimes[tenantId];
    }
    
    private WorkflowRuntime CreateRuntime(IWorkflowProvider provider)
    {
        var builder = new WorkflowBuilder<XElement>(provider, new XmlWorkflowParser(), provider);
        var runtime = new WorkflowRuntime()
            .WithBuilder(builder)
            .WithPersistenceProvider(provider)
            // ... configure plugins
            .Start();
        return runtime;
    }
}
```

**Usage in controllers:**
```csharp
public class DocumentController : Controller
{
    private readonly MultiTenantRuntimeManager _runtimeManager;
    
    public async Task<IActionResult> Create(string schemeCode)
    {
        var tenantId = GetCurrentTenantId();
        var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);
        
        var processId = await runtime.CreateInstanceAsync(schemeCode, Guid.NewGuid());
        return Ok(processId);
    }
}
```

**Pros:**
- ✅ True database isolation per tenant
- ✅ Each tenant has own WorkflowRuntime

**Cons:**
- ❌ High memory usage (multiple runtimes)
- ❌ Must update ALL controllers to pass correct runtime
- ❌ Cannot use `WorkflowInit.Runtime` static property
- ❌ Complex management

---

**Option 3: Upgrade to WorkflowEngine Web API**

The Web API edition has built-in multi-tenancy:

```csharp
services.AddWorkflowEngine()
    .AddWorkflowTenants(tenants =>
    {
        tenants.AddTenant("Tenant1", connectionString1);
        tenants.AddTenant("Tenant2", connectionString2);
    });
```

**Pros:**
- ✅ Built-in tenant database switching
- ✅ Automatic tenant resolution
- ✅ Designed for multi-tenancy

**Cons:**
- ❌ Requires purchasing Web API edition
- ❌ Different product from Core

---

## Our Investigation Results

### What We Tried

1. **`MultiTenantPersistenceProviderContainer` with property getter**
   - ❌ Provider getter IS called, but only during startup (no HTTP context)
   - ❌ WorkflowRuntime caches the provider value internally

2. **Dynamic wrapper provider**
   - ❌ Too complex - requires implementing 100+ interface methods
   - ❌ Still won't work because runtime caches the wrapper instance

3. **Passing container instead of provider**
   - ❌ WorkflowEngine expects `IWorkflowProvider`, not a container
   - ❌ No way to inject dynamic behavior

### Why It Failed

```
App Startup (No HTTP Context)
  ↓
WorkflowInit.CreateRuntime()
  ↓
providerContainer.Provider  // ← Called once, HttpContext = null
  ↓
GetCurrentTenantId() returns null
  ↓
Returns DefaultProvider
  ↓
runtime.WithPersistenceProvider(DefaultProvider)  // ← CACHED FOREVER
  ↓
Later: HTTP Request comes in with X-Tenant-Id header
  ↓
runtime.PersistenceProvider  // ← Returns cached DefaultProvider
  ↓
Still uses DefaultConnection!  ❌
```

---

## Recommendation

**Stick with Option 1: Single Database with Logical Separation**

Your current implementation is:
- ✅ Already working
- ✅ Secure (Employee → Tenant → Scheme filtering)
- ✅ Simple to maintain
- ✅ No performance issues

Unless you have a **compliance requirement** for physical database isolation, there's no reason to change.

---

## If You MUST Have Separate Databases

Implement **Option 2: Multiple WorkflowRuntime Instances**

Required changes:
1. Create `MultiTenantRuntimeManager` class
2. Initialize one runtime per tenant at startup
3. Update **every controller** that uses `WorkflowInit.Runtime`:
   - `DocumentController`
   - `DesignerController`
   - `AssignmentController`
4. Add tenant resolution to get correct runtime

**Estimated effort:** 2-3 days of refactoring

---

## Conclusion

**WorkflowEngine.NET Core does NOT support dynamic database switching per request.**

The only way to achieve multi-tenant databases is:
- Multiple runtime instances (complex)
- Upgrade to Web API edition ($$$ cost)
- Or stick with single database (your current approach - RECOMMENDED)

Your current single-database implementation with tenant filtering is the **correct** approach for WorkflowEngine Core.
