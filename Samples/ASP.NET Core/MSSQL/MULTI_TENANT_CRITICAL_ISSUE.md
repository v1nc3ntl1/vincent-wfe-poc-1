# CRITICAL FIX: Multi-Tenant Provider Issue

## Problem Identified

You correctly identified that:

```csharp
var provider = DataServiceProvider.Get<IPersistenceProviderContainer>().Provider;
```

This is called **ONCE at startup** when:
- ❌ No HTTP context exists (no logged-in user)
- ❌ `GetCurrentTenantId()` returns `null`
- ❌ Always uses `DefaultConnection`
- ❌ Never switches to tenant databases

## Why My Initial Solution Won't Work

WorkflowEngine.NET Core Runtime is a **singleton** that's created once at application startup. The provider is "baked in" at that moment and never changes.

```
Startup → WorkflowInit.Create() → provider resolved (no HTTP context!)
                                 → cached forever
                                 → always uses DefaultConnection
```

## The Real Architecture Issue

| WorkflowEngine Edition | Multi-Tenancy Support |
|------------------------|----------------------|
| **Web API** | ✅ Built-in `AddWorkflowTenants()` |
| **Core Runtime** | ❌ Not designed for tenant switching |

The Core Runtime is designed for:
- Single database per application
- Or `.AsMultiServer()` mode with external job server

## Actual Solutions

### Option 1: Logical Tenant Separation (Current Approach)

**Keep single database**, use `TenantWorkflowScheme` and `SchemeActionMapping` tables:

```
All Tenants → Same Database → Different SchemeCode → Filtered by tenant
```

**Pros:**
- ✅ Already implemented and working
- ✅ No code changes needed
- ✅ Simple to manage

**Cons:**
- ❌ No physical data isolation
- ❌ All tenant data in one database

### Option 2: Separate WorkflowRuntime Per Tenant

Create **multiple runtime instances** (one per tenant):

```csharp
public class MultiTenantWorkflowRuntimeManager
{
    private readonly ConcurrentDictionary<string, WorkflowRuntime> _runtimes;
    private readonly IConfiguration _config;
    
    public WorkflowRuntime GetRuntimeForTenant(string tenantId)
    {
        return _runtimes.GetOrAdd(tenantId, tid => 
        {
            var connectionString = _config.GetConnectionString($"Tenant_{tid}");
            var provider = new MSSQLProvider(connectionString);
            
            // Create separate runtime for this tenant
            var builder = new WorkflowBuilder<XElement>(provider, new XmlWorkflowParser(), provider);
            var runtime = new WorkflowRuntime()
                .WithBuilder(builder)
                .WithPersistenceProvider(provider)
                .Start();
                
            return runtime;
        });
    }
}
```

**Usage:**
```csharp
// In controllers
var tenantId = GetCurrentTenantId();
var runtime = _multiTenantManager.GetRuntimeForTenant(tenantId);
await runtime.CreateInstanceAsync("SimpleWF", processId);
```

**Pros:**
- ✅ True database isolation per tenant
- ✅ Each tenant has separate runtime

**Cons:**
- ❌ High memory usage (multiple runtimes)
- ❌ Need to update all controllers to use tenant-specific runtime
- ❌ Complex management

### Option 3: Use WorkflowEngine Web API (Recommended)

If you need true multi-tenant database isolation, **upgrade to WorkflowEngine Web API**:

```csharp
services.AddWorkflowEngine()
    .AddWorkflowTenants(tenants =>
    {
        tenants.AddTenant("Tenant1", connectionString1);
        tenants.AddTenant("Tenant2", connectionString2);
    });
```

This is **built-in** and handles all the complexity.

### Option 4: Database-Per-Tenant with Manual Switching

Create separate **WorkflowRuntime** at startup for each known tenant:

```csharp
public class Startup
{
    public Dictionary<string, WorkflowRuntime> TenantRuntimes { get; private set; }
    
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        TenantRuntimes = new Dictionary<string, WorkflowRuntime>();
        
        // Load tenant configurations
        var tenantConfig = Configuration.GetSection("Tenants").Get<Dictionary<string, string>>();
        
        foreach (var tenant in tenantConfig)
        {
            var provider = new MSSQLProvider(tenant.Value);
            var builder = new WorkflowBuilder<XElement>(provider, new XmlWorkflowParser(), provider);
            var runtime = new WorkflowRuntime()
                .WithBuilder(builder)
                .WithPersistenceProvider(provider)
                // ... configure plugins
                .Start();
                
            TenantRuntimes[tenant.Key] = runtime;
        }
    }
}
```

**appsettings.json:**
```json
{
  "Tenants": {
    "CompanyA": "Server=localhost;Database=WFSample_CompanyA;...",
    "CompanyB": "Server=localhost;Database=WFSample_CompanyB;..."
  }
}
```

**In Controllers:**
```csharp
public class DocumentController : Controller
{
    private readonly Startup _startup;
    
    public async Task<IActionResult> Create(string schemeCode)
    {
        var tenantId = GetCurrentEmployeeTenantId();
        var runtime = _startup.TenantRuntimes[tenantId];
        
        var processId = await runtime.CreateInstanceAsync(schemeCode, Guid.NewGuid());
        return Ok(processId);
    }
}
```

**Pros:**
- ✅ True database isolation
- ✅ Pre-warmed runtimes
- ✅ Explicit tenant selection

**Cons:**
- ❌ Need to update every controller that uses WorkflowRuntime
- ❌ Fixed set of tenants (need restart for new tenants)

## Recommended Approach

Given your current setup:

### For Production: Stay with Single Database (Option 1)

Your **current implementation is actually correct** for WorkflowEngine Core:

```
Employee → Tenant → SchemeCode → Actions filtering
```

This is how WorkflowEngine Core is **designed to work**. Multi-tenancy via:
- Logical separation (TenantWorkflowScheme table)
- Security filtering in controllers
- Scheme-based action filtering

### If You MUST Have Separate Databases: Option 4

Implement the dictionary of runtimes approach. But this requires:

1. Update `WorkflowInit.cs` to return dictionary:
   ```csharp
   public static Dictionary<string, WorkflowRuntime> CreateMultiTenant(IDataServiceProvider dataServiceProvider, Dictionary<string, string> tenantConnections)
   ```

2. Update `Startup.cs` to store multiple runtimes

3. Update **every controller** that uses `WorkflowInit.Runtime`:
   - `DocumentController`
   - `DesignerController`
   - `AssignmentController`

4. Add tenant resolution at start of every action:
   ```csharp
   var tenantId = GetCurrentTenantId();
   var runtime = _tenantRuntimes[tenantId];
   ```

This is **significant refactoring**.

## My Apology

I apologize for providing a solution (`MultiTenantPersistenceProviderContainer`) that **fundamentally doesn't work** with WorkflowEngine Core's singleton runtime architecture.

The `.Provider` property getter is evaluated once at startup, and there's no way to make WorkflowEngine re-evaluate it per request.

## Action Items

**Should I:**

1. ✅ **Do nothing** - Your current single-database multi-tenancy works fine
2. Implement **Option 4** - Dictionary of runtimes (major refactoring)
3. Provide guidance on **upgrading to Web API** for native multi-tenant support
4. Create a **hybrid approach** using connection string switching at repository level (not runtime level)

Let me know which direction you want to go!
