# Option 2: Multiple WorkflowRuntime Instances - Complete Guide

## YES! WorkflowEngine.NET Supports Multiple Runtimes in One Application

**Each runtime can connect to a different database.**

This is a **fully supported** scenario by WorkflowEngine.NET. You can have:

```
Single Web Application
├── Runtime1 (WorkflowRuntime) → Database1 (Tenant1)
├── Runtime2 (WorkflowRuntime) → Database2 (Tenant2)
├── Runtime3 (WorkflowRuntime) → Database3 (Tenant3)
└── ... (as many as needed)
```

---

## Implementation Architecture

### 1. Create a Runtime Manager

This manager holds multiple runtime instances:

```csharp
// WF.Sample.Business/Workflow/MultiTenantRuntimeManager.cs
using System.Collections.Generic;
using OptimaJet.Workflow.Core.Runtime;
using WF.Sample.Business.Model;

namespace WF.Sample.Business.Workflow
{
    public class MultiTenantRuntimeManager
    {
        private readonly Dictionary<string, WorkflowRuntime> _runtimes;
        private readonly IDataServiceProvider _dataServiceProvider;
        
        public MultiTenantRuntimeManager(
            IDataServiceProvider dataServiceProvider,
            List<TenantConfig> tenantConfigs)
        {
            _dataServiceProvider = dataServiceProvider;
            _runtimes = new Dictionary<string, WorkflowRuntime>();
            
            // Create one runtime per tenant
            foreach (var config in tenantConfigs)
            {
                var runtime = CreateRuntimeForTenant(config);
                _runtimes[config.Name] = runtime;
            }
        }
        
        public WorkflowRuntime GetRuntimeForTenant(string tenantId)
        {
            if (_runtimes.TryGetValue(tenantId, out var runtime))
            {
                return runtime;
            }
            
            // Return default runtime or throw exception
            throw new KeyNotFoundException($"No runtime found for tenant: {tenantId}");
        }
        
        private WorkflowRuntime CreateRuntimeForTenant(TenantConfig config)
        {
            // Create provider with tenant-specific connection string
            var provider = new MSSQLProvider(config.ConnectionString);
            
            // Create plugins (same for all tenants, or customize per tenant)
            var loopPlugin = new LoopPlugin();
            var filePlugin = new FilePlugin();
            var approvalPlugin = new ApprovalPlugin();
            var assignmentPlugin = new AssignmentPlugin();
            var auditPlugin = new AuditPlugin<TEnumActions, TEnumActionsAsync, TEnumConditions, TEnumConditionsAsync>(
                new AuditRepository());
            
            // Subscribe to events
            assignmentPlugin.OnDeadlineToCompleteAsync += WorkflowInit.CheckDeadlineToCompleteAsync;
            assignmentPlugin.OnDeadlineToStartAsync += WorkflowInit.CheckDeadlineToStartAsync;
            approvalPlugin.GetUserNamesByIds += WorkflowInit.GeUserNamesByIds;
            
            var basicPlugin = new BasicPlugin();
            basicPlugin.ApproversInStageAsync += WorkflowInit.ApproversInStageAsync;
            basicPlugin.UsersInRoleAsync += WorkflowInit.UsersInRoleAsync;
            basicPlugin.CheckPredefinedActorAsync += WorkflowInit.CheckPredefinedActorAsync;
            basicPlugin.GetPredefinedIdentitiesAsync += WorkflowInit.GetPredefinedIdentitiesAsync;
            basicPlugin.UpdateDocumentStateAsync += WorkflowInit.UpdateDocumentStateAsync;
            basicPlugin.WithActors(new List<string>() { "Manager", "Author" });
            
            var externalParametersProvider = new ExternalParametersProvider();
            externalParametersProvider.GetDocument += WorkflowInit.GetDocument;
            
            // Create builder with tenant-specific provider
            var builder = new WorkflowBuilder<XElement>(
                provider,
                new XmlWorkflowParser(),
                provider
            ).WithDefaultCache();
            
            // Create runtime instance
            var runtime = new WorkflowRuntime();
            
            runtime.GetUsersWithIdentitiesAsync += WorkflowInit.GetUsersWithIdentitiesAsync;
            runtime.GetUserByIdentityAsync += WorkflowInit.GetUserById;
            runtime.AssignmentApi.OnUpdateAssignment += WorkflowInit.OnUpdateAssignment;
            runtime.AssignmentApi.OnPostUpdateAssignment += WorkflowInit.OnPostUpdateAssignment;
            runtime.GetCustomTimerValueAsync += WorkflowInit.GetCustomTimerValueAsync;
            
            runtime
                .WithBuilder(builder)
                .WithActionProvider(new ActionProvider(_dataServiceProvider))
                .WithRuleProvider(new RuleProvider(_dataServiceProvider))
                .WithDesignerAutocompleteProvider(new AutoCompleteProvider())
                .WithPersistenceProvider(provider) // Tenant-specific provider!
                .SwitchAutoUpdateSchemeBeforeGetAvailableCommandsOn()
                .RegisterAssemblyForCodeActions(Assembly.GetExecutingAssembly())
                .WithPlugins(null, basicPlugin, loopPlugin, filePlugin, approvalPlugin, assignmentPlugin, auditPlugin)
                .WithExternalParametersProvider(externalParametersProvider)
                .CodeActionsDebugOn()
                .RunMigrations()
                .RunCustomMigration(typeof(Migration2000010CreateObjects).Assembly)
                .EnableCodeActions()
                .AsSingleServer()
                .Start();
            
            return runtime;
        }
    }
}
```

---

### 2. Register in Startup

```csharp
// Startup.cs
public void ConfigureContainer(ContainerBuilder builder)
{
    // ... existing registrations ...
    
    // Register MultiTenantRuntimeManager as singleton
    builder.Register(ctx =>
    {
        var dataServiceProvider = ctx.Resolve<IDataServiceProvider>();
        
        // Load tenant configs from appsettings.json or database
        var tenantConfigs = new List<TenantConfig>
        {
            new TenantConfig 
            { 
                Name = "Tenant1", 
                ConnectionString = Configuration.GetConnectionString("Tenant1") 
            },
            new TenantConfig 
            { 
                Name = "Tenant2", 
                ConnectionString = Configuration.GetConnectionString("Tenant2") 
            },
            new TenantConfig 
            { 
                Name = "Tenant3", 
                ConnectionString = Configuration.GetConnectionString("Tenant3") 
            }
        };
        
        return new MultiTenantRuntimeManager(dataServiceProvider, tenantConfigs);
    })
    .AsSelf()
    .SingleInstance(); // Important: Singleton to keep runtimes alive
}
```

---

### 3. Add Tenant Configuration to appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQL2022;Database=workflowengine_default;...",
    "Tenant1": "Server=.\\SQL2022;Database=workflowengine_tenant1;User ID=sa;Password=12345;...",
    "Tenant2": "Server=.\\SQL2022;Database=workflowengine_tenant2;User ID=sa;Password=12345;...",
    "Tenant3": "Server=.\\SQL2022;Database=workflowengine_tenant3;User ID=sa;Password=12345;..."
  }
}
```

---

### 4. Use in Controllers

#### Example: DocumentController

**Before (single runtime):**
```csharp
public class DocumentController : Controller
{
    public async Task<IActionResult> Create(string schemeCode)
    {
        var processId = Guid.NewGuid();
        
        // Uses single static runtime
        await WorkflowInit.Runtime.CreateInstanceAsync(schemeCode, processId);
        
        return Ok(processId);
    }
}
```

**After (multi-tenant):**
```csharp
public class DocumentController : Controller
{
    private readonly MultiTenantRuntimeManager _runtimeManager;
    private readonly IHttpContextAccessor _httpContextAccessor;
    
    public DocumentController(
        MultiTenantRuntimeManager runtimeManager,
        IHttpContextAccessor httpContextAccessor)
    {
        _runtimeManager = runtimeManager;
        _httpContextAccessor = httpContextAccessor;
    }
    
    private string GetCurrentTenantId()
    {
        // Get tenant from header
        var tenantId = _httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        
        // Or from query string
        if (string.IsNullOrEmpty(tenantId))
            tenantId = _httpContextAccessor.HttpContext?.Request.Query["tenantId"].FirstOrDefault();
        
        // Or from user claims
        if (string.IsNullOrEmpty(tenantId))
            tenantId = User.FindFirst("TenantId")?.Value;
        
        return tenantId ?? "Tenant1"; // Default tenant
    }
    
    public async Task<IActionResult> Create(string schemeCode)
    {
        var processId = Guid.NewGuid();
        
        // Get the correct runtime for current tenant
        var tenantId = GetCurrentTenantId();
        var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);
        
        // Use tenant-specific runtime
        await runtime.CreateInstanceAsync(schemeCode, processId);
        
        return Ok(new { processId, tenantId });
    }
    
    public async Task<IActionResult> GetAvailableCommands(Guid processId)
    {
        var tenantId = GetCurrentTenantId();
        var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);
        
        var commands = await runtime.GetAvailableCommandsAsync(processId, "Admin");
        
        return Ok(commands);
    }
}
```

---

### 5. Files That Need Updating

You'll need to update every controller that uses `WorkflowInit.Runtime`:

- ✅ `Controllers/DocumentController.cs`
- ✅ `Controllers/DesignerController.cs`
- ✅ `Api/WorkflowApiController.cs`
- ✅ `Controllers/AssignmentController.cs`

**Search and replace pattern:**
```csharp
// OLD
WorkflowInit.Runtime.SomeMethod()

// NEW
var tenantId = GetCurrentTenantId();
var runtime = _runtimeManager.GetRuntimeForTenant(tenantId);
runtime.SomeMethod()
```

---

## How It Works

### Memory Layout

```
Application Startup
  ↓
MultiTenantRuntimeManager.Constructor()
  ↓
Creates 3 WorkflowRuntime instances:
  ├── Runtime1 → MSSQLProvider("workflowengine_tenant1")
  ├── Runtime2 → MSSQLProvider("workflowengine_tenant2")
  └── Runtime3 → MSSQLProvider("workflowengine_tenant3")
  ↓
All 3 runtimes are .Start()ed and kept in memory
  ↓
HTTP Request arrives with X-Tenant-Id: Tenant2
  ↓
Controller: GetRuntimeForTenant("Tenant2")
  ↓
Returns Runtime2 (connected to workflowengine_tenant2)
  ↓
runtime.CreateInstanceAsync() → Saves to Database2 ✅
```

### Each Runtime Has Its Own:

- ✅ **PersistenceProvider** (database connection)
- ✅ **Scheme cache**
- ✅ **Timer manager**
- ✅ **Process instance cache**
- ✅ **Plugins** (can be configured per tenant)

---

## Pros and Cons

### ✅ Advantages

1. **True database isolation** - Each tenant has completely separate database
2. **No data mixing** - Impossible for tenant data to leak between databases
3. **Scalability** - Can put tenant databases on different servers
4. **Compliance ready** - Meets strict data isolation requirements
5. **Independent schemas** - Each tenant can have different workflow schemes
6. **Backup/restore per tenant** - Easy to manage individual tenant data

### ❌ Disadvantages

1. **Higher memory usage** - Each runtime consumes ~50-100MB
2. **Controller refactoring** - Must update every controller
3. **Startup time** - Creating multiple runtimes takes longer
4. **Designer complexity** - Need to pass tenant context to designer API
5. **Management overhead** - Multiple databases to maintain

---

## Memory Estimation

For **10 tenants**:
- 10 WorkflowRuntime instances × ~80MB = **~800MB RAM**
- Plus SQL connection pooling overhead

For **100 tenants**:
- This approach is **NOT recommended** (would use ~8GB RAM)
- Consider creating runtimes on-demand and caching them

---

## Alternative: Lazy Runtime Creation

If you have many tenants, create runtimes on-demand:

```csharp
public class MultiTenantRuntimeManager
{
    private readonly ConcurrentDictionary<string, WorkflowRuntime> _runtimes;
    private readonly SemaphoreSlim _creationLock = new SemaphoreSlim(1, 1);
    
    public async Task<WorkflowRuntime> GetOrCreateRuntimeAsync(string tenantId)
    {
        // Return existing runtime
        if (_runtimes.TryGetValue(tenantId, out var runtime))
            return runtime;
        
        // Create new runtime (thread-safe)
        await _creationLock.WaitAsync();
        try
        {
            // Check again after lock
            if (_runtimes.TryGetValue(tenantId, out runtime))
                return runtime;
            
            var config = GetTenantConfig(tenantId);
            runtime = CreateRuntimeForTenant(config);
            _runtimes[tenantId] = runtime;
            
            return runtime;
        }
        finally
        {
            _creationLock.Release();
        }
    }
}
```

---

## When to Use This Approach

**Use Option 2 (Multiple Runtimes) when:**

- ✅ You have **compliance requirements** for physical database separation
- ✅ You have **10 or fewer tenants**
- ✅ Each tenant needs **independent workflow schemes**
- ✅ You need to **scale tenant databases separately**
- ✅ You want to **backup/restore individual tenant data**

**Don't use Option 2 when:**

- ❌ You have **many tenants** (>50)
- ❌ Memory is constrained
- ❌ Tenants share the same workflow schemes
- ❌ You want simple architecture

---

## Summary

**YES, WorkflowEngine.NET fully supports multiple runtime instances in a single application.**

Each runtime:
- ✅ Connects to its own database
- ✅ Runs independently
- ✅ Has its own scheme cache
- ✅ Manages its own timers

This is **NOT a hack or workaround** - it's a legitimate, supported architecture pattern for WorkflowEngine.NET.

The only downside is:
- Higher memory usage
- Need to refactor controllers to use correct runtime per tenant

But if you need true database isolation, this is the **correct approach**.
