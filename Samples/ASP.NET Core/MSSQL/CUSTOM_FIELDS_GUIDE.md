# Custom Fields Storage and Retrieval Guide

## ✅ IMPLEMENTATION COMPLETE

Custom fields are now **automatically saved as Annotations** in the workflow scheme XML! The templates have been updated to:
1. **Save** custom fields as annotations when you click "Save" in the designer
2. **Load** custom fields from annotations when you open an activity/transition

## � Quick Start - Get Annotations from ProcessInstance

```csharp
// Option 1: From ProcessInstance (most common)
var activity = processInstance.ProcessScheme
    .FindActivity(processInstance.CurrentActivityName);
var priority = activity.Annotations
    .FirstOrDefault(a => a.Name == "CustomPriority")?.Value;

// Option 2: From Runtime
var scheme = await runtime.Builder.GetProcessSchemeAsync("SimpleWF");
var activity = scheme.Activities.FirstOrDefault(a => a.Name == "ActivityName");
var priority = activity.Annotations
    .FirstOrDefault(a => a.Name == "CustomPriority")?.Value;

// Option 3: Using Extension Method (see below)
var priority = processInstance.GetCurrentActivity().GetAnnotation("CustomPriority");
```

---

## �📦 How Custom Fields Are Stored

Your custom fields are stored as **Annotations** in the workflow scheme XML. Annotations are WorkflowEngine's native system for storing custom metadata.

### Storage Location

1. **In Memory**: Temporarily in `FormData` Vue object while editing
2. **On Save**: Converted to Annotations and included in the Activity/Transition definition
3. **In Database**: Stored in the `WorkflowScheme` table → `Scheme` column as XML
4. **In XML**: Inside `<Annotations>` tags within each `<Activity>` or `<Transition>`

### Example in XML

After saving an activity with custom fields, your XML will look like this:

```xml
<Activity Name="VacationRequestCreated" State="VacationRequestCreated" 
          IsInitial="true" IsFinal="false" IsForSetState="true" IsAutoSchemeUpdate="true">
  <Designer X="320" Y="220" Color="#27AE60" Hidden="false" />
  <Annotations>
    <Annotation Name="CustomPriority">
      <JsonValue>high</JsonValue>
    </Annotation>
    <Annotation Name="CustomCategory">
      <JsonValue>Approval</JsonValue>
    </Annotation>
    <Annotation Name="CustomNotes">
      <JsonValue>Requires manager approval within 24 hours</JsonValue>
    </Annotation>
  </Annotations>
</Activity>
```

For transitions:

```xml
<Transition Name="Draft_ManagerSigning_1" To="ManagerSigning" From="VacationRequestCreated" 
            Classifier="Direct" AllowConcatenationType="And">
  <Annotations>
    <Annotation Name="CustomTransitionType">
      <JsonValue>standard</JsonValue>
    </Annotation>
    <Annotation Name="CustomDuration">
      <JsonValue>2</JsonValue>
    </Annotation>
    <Annotation Name="CustomConditionDescription">
      <JsonValue>Requires approval from direct manager</JsonValue>
    </Annotation>
    <Annotation Name="CustomRequiresApproval">
      <JsonValue>true</JsonValue>
    </Annotation>
    <Annotation Name="CustomNotifyUsers">
      <JsonValue>true</JsonValue>
    </Annotation>
  </Annotations>
  <!-- ... triggers, conditions, etc ... -->
</Transition>
```

---

## 🔍 How to Retrieve Custom Fields

### Getting the Scheme: Multiple Approaches

#### Option 1: From WorkflowRuntime (Recommended)

```csharp
using OptimaJet.Workflow.Core.Runtime;

// Get your runtime instance (how you get this depends on your setup)
WorkflowRuntime runtime = /* your runtime instance */;

// Method A: Get scheme by code
string schemeCode = "SimpleWF";
var processDefinition = await runtime.Builder.GetProcessSchemeAsync(schemeCode);

// Method B: Get scheme by process ID
Guid processId = /* your process instance ID */;
var processInstance = await runtime.GetProcessInstanceAsync(processId);
var processDefinitionFromInstance = processInstance.ProcessScheme;
```

#### Option 2: From ProcessInstance (During Execution)

```csharp
using OptimaJet.Workflow.Core.Model;
using OptimaJet.Workflow.Core.Runtime;

// In an Action Provider or Rule Provider
public void ExecuteAction(string name, ProcessInstance processInstance, 
    WorkflowRuntime runtime, string actionParameter, CancellationToken token)
{
    // Get the scheme directly from ProcessInstance
    var scheme = processInstance.ProcessScheme;
    
    // Or get it from runtime
    var schemeFromRuntime = await runtime.Builder
        .GetProcessSchemeAsync(processInstance.SchemeCode);
}
```

#### Option 3: From Dependency Injection (ASP.NET Core)

```csharp
// In your Startup.cs or Program.cs, register WorkflowRuntime
services.AddSingleton<WorkflowRuntime>(serviceProvider =>
{
    var runtime = /* your runtime initialization */;
    return runtime;
});

// In your controller or service
public class DocumentController : Controller
{
    private readonly WorkflowRuntime _runtime;
    
    public DocumentController(WorkflowRuntime runtime)
    {
        _runtime = runtime;
    }
    
    public async Task<IActionResult> GetActivityAnnotations(string activityName)
    {
        var scheme = await _runtime.Builder.GetProcessSchemeAsync("SimpleWF");
        var activity = scheme.Activities.FirstOrDefault(a => a.Name == activityName);
        
        if (activity != null)
        {
            var annotations = activity.Annotations.Select(a => new 
            {
                Name = a.Name,
                Value = a.Value
            });
            return Json(annotations);
        }
        
        return NotFound();
    }
}
```

#### Option 4: From Static/Global Runtime Instance

```csharp
// If you have a static runtime instance (common pattern)
public static class WorkflowInit
{
    public static WorkflowRuntime Runtime { get; set; }
}

// Anywhere in your code
var scheme = await WorkflowInit.Runtime.Builder.GetProcessSchemeAsync("SimpleWF");
```

---

### Method 1: Using the WorkflowEngine C# SDK (Recommended)

Custom fields are automatically saved as Annotations, so you can retrieve them using the standard WorkflowEngine API.

#### Get the Workflow Scheme

```csharp
using OptimaJet.Workflow.Core.Model;
using OptimaJet.Workflow.Core.Runtime;

// Get the runtime instance
var runtime = WorkflowInit.Runtime; // Or however you access it in your app

// Get the scheme code
string schemeCode = "SimpleWF"; // Your scheme code

// Get the process definition
var processDefinition = await runtime.Builder.GetProcessSchemeAsync(schemeCode);
```

#### Access Activity Custom Properties

```csharp
// Get a specific activity
var activity = processDefinition.Activities
    .FirstOrDefault(a => a.Name == "VacationRequestCreated");

if (activity != null)
{
    // Method A: Access via Annotations
    var priorityAnnotation = activity.Annotations
        .FirstOrDefault(ann => ann.Name == "CustomPriority");
    
    if (priorityAnnotation != null)
    {
        string priority = priorityAnnotation.Value; // e.g., "high"
        Console.WriteLine($"Activity Priority: {priority}");
    }
    
    // Get all custom annotations
    var customAnnotations = activity.Annotations
        .Where(ann => ann.Name.StartsWith("Custom"))
        .ToList();
    
    foreach (var annotation in customAnnotations)
    {
        Console.WriteLine($"{annotation.Name}: {annotation.Value}");
    }
}
```

#### Access Transition Custom Properties

```csharp
// Get a specific transition
var transition = processDefinition.Transitions
    .FirstOrDefault(t => t.Name == "Approve");

if (transition != null)
{
    // Access via Annotations (if you converted them)
    var transitionType = transition.Annotations
        .FirstOrDefault(ann => ann.Name == "CustomTransitionType")?.Value;
    
    var duration = transition.Annotations
        .FirstOrDefault(ann => ann.Name == "CustomDuration")?.Value;
    
    Console.WriteLine($"Transition Type: {transitionType}");
    Console.WriteLine($"Duration: {duration} hours");
}
```

---

### Method 2: Access During Process Execution

You can access custom fields during workflow execution through **Action Providers** or **Rule Providers**.

#### Example 1: Get Current Activity Annotations

```csharp
public class CustomActionProvider : IWorkflowActionProvider
{
    public void ExecuteAction(string name, ProcessInstance processInstance, 
        WorkflowRuntime runtime, string actionParameter, CancellationToken token)
    {
        if (name == "CheckActivityPriority")
        {
            // Method A: Get from ProcessInstance.ProcessScheme
            var currentActivity = processInstance.ProcessScheme.FindActivity(
                processInstance.CurrentActivityName);
            
            // Method B: Get from runtime
            var scheme = runtime.Builder.GetProcessSchemeAsync(
                processInstance.SchemeCode).Result;
            var activity = scheme.FindActivity(processInstance.CurrentActivityName);
            
            // Get priority annotation
            var priority = currentActivity.Annotations
                .FirstOrDefault(a => a.Name == "CustomPriority")?.Value;
            
            if (priority == "critical")
            {
                // Send urgent notification
                SendUrgentNotification(processInstance);
            }
        }
    }
}
```

#### Example 2: Get Annotations from a Specific Transition

```csharp
public class TransitionActionProvider : IWorkflowActionProvider
{
    public void ExecuteAction(string name, ProcessInstance processInstance, 
        WorkflowRuntime runtime, string actionParameter, CancellationToken token)
    {
        if (name == "OnTransitionExecuting")
        {
            // Get the current transition (if transitioning)
            var history = processInstance.TransitionHistories
                .OrderByDescending(h => h.TransitionTime)
                .FirstOrDefault();
            
            if (history != null)
            {
                // Find the transition in the scheme
                var transition = processInstance.ProcessScheme.Transitions
                    .FirstOrDefault(t => t.Name == history.TransitionName);
                
                if (transition != null)
                {
                    // Get custom annotations
                    var requiresApproval = transition.Annotations
                        .FirstOrDefault(a => a.Name == "CustomRequiresApproval")?.Value;
                    
                    var notifyUsers = transition.Annotations
                        .FirstOrDefault(a => a.Name == "CustomNotifyUsers")?.Value;
                    
                    if (notifyUsers == "true")
                    {
                        SendTransitionNotification(processInstance, transition);
                    }
                }
            }
        }
    }
}
```

#### Example 3: Access in Rule Provider

```csharp
public class CustomRuleProvider : IWorkflowRuleProvider
{
    public async Task<bool> CheckAsync(
        ProcessInstance processInstance, 
        WorkflowRuntime runtime, 
        string identityId, 
        string ruleName, 
        string parameter, 
        CancellationToken token)
    {
        if (ruleName == "CheckActivityCategory")
        {
            var activity = processInstance.ProcessScheme
                .FindActivity(processInstance.CurrentActivityName);
            
            var category = activity.Annotations
                .FirstOrDefault(a => a.Name == "CustomCategory")?.Value;
            
            // Only allow if category matches parameter
            return category == parameter;
        }
        
        return false;
    }
}
```

#### Example 4: In a Controller/Service

```csharp
public class DocumentController : Controller
{
    private readonly WorkflowRuntime _runtime;
    
    public DocumentController(WorkflowRuntime runtime)
    {
        _runtime = runtime;
    }
    
    [HttpGet("api/document/{id}/current-activity-info")]
    public async Task<IActionResult> GetCurrentActivityInfo(Guid id)
    {
        // Get the process instance
        var processInstance = await _runtime.GetProcessInstanceAsync(id);
        
        if (processInstance == null)
            return NotFound();
        
        // Get current activity from the scheme
        var currentActivity = processInstance.ProcessScheme
            .FindActivity(processInstance.CurrentActivityName);
        
        if (currentActivity == null)
            return NotFound();
        
        // Extract custom annotations
        var activityInfo = new
        {
            Name = currentActivity.Name,
            State = currentActivity.State,
            Priority = currentActivity.Annotations
                .FirstOrDefault(a => a.Name == "CustomPriority")?.Value,
            Category = currentActivity.Annotations
                .FirstOrDefault(a => a.Name == "CustomCategory")?.Value,
            Notes = currentActivity.Annotations
                .FirstOrDefault(a => a.Name == "CustomNotes")?.Value,
            AllAnnotations = currentActivity.Annotations.Select(a => new 
            {
                Name = a.Name,
                Value = a.Value
            })
        };
        
        return Json(activityInfo);
    }
    
    [HttpGet("api/scheme/{schemeCode}/activities-by-priority/{priority}")]
    public async Task<IActionResult> GetActivitiesByPriority(
        string schemeCode, string priority)
    {
        var scheme = await _runtime.Builder.GetProcessSchemeAsync(schemeCode);
        
        var activities = scheme.Activities
            .Where(a => a.Annotations.Any(ann => 
                ann.Name == "CustomPriority" && ann.Value == priority))
            .Select(a => new 
            {
                Name = a.Name,
                State = a.State,
                Priority = a.Annotations
                    .FirstOrDefault(ann => ann.Name == "CustomPriority")?.Value
            })
            .ToList();
        
        return Json(activities);
    }
}
```

---

### Method 3: Helper Extension Methods

Create extension methods for easier access:

```csharp
public static class WorkflowExtensions
{
    // Get annotation value from activity
    public static string GetAnnotation(this ActivityDefinition activity, string name)
    {
        return activity.Annotations
            .FirstOrDefault(a => a.Name == name)?.Value;
    }
    
    // Get annotation value from transition
    public static string GetAnnotation(this TransitionDefinition transition, string name)
    {
        return transition.Annotations
            .FirstOrDefault(a => a.Name == name)?.Value;
    }
    
    // Get current activity from process instance
    public static ActivityDefinition GetCurrentActivity(this ProcessInstance processInstance)
    {
        return processInstance.ProcessScheme
            .FindActivity(processInstance.CurrentActivityName);
    }
    
    // Get custom annotations (those starting with "Custom")
    public static Dictionary<string, string> GetCustomAnnotations(
        this ActivityDefinition activity)
    {
        return activity.Annotations
            .Where(a => a.Name.StartsWith("Custom"))
            .ToDictionary(a => a.Name, a => a.Value);
    }
}

// Usage:
var priority = currentActivity.GetAnnotation("CustomPriority");
var customFields = currentActivity.GetCustomAnnotations();
```

---

### Method 4: Query via Database/XML (Advanced)

If you need to access the raw XML (not recommended, use SDK instead):

```csharp
using System.Xml.Linq;

// Get the scheme XML from database
var schemeEntity = await _context.WorkflowScheme
    .FirstOrDefaultAsync(s => s.Code == "SimpleWF");

if (schemeEntity != null)
{
    var xmlDoc = XDocument.Parse(schemeEntity.Scheme);
    
    // Query activity annotations
    var activity = xmlDoc.Descendants("Activity")
        .FirstOrDefault(a => (string)a.Attribute("Name") == "VacationRequestCreated");
    
    if (activity != null)
    {
        var annotations = activity.Element("Annotations");
        if (annotations != null)
        {
            var annotationElements = annotations.Elements("Annotation");
            foreach (var ann in annotationElements)
            {
                var name = (string)ann.Element("Name");
                var value = (string)ann.Element("JsonValue");
                Console.WriteLine($"{name}: {value}");
            }
        }
    }
}
```

---

## 🎯 Why Annotations?

Custom fields are now stored as Annotations because:

1. ✅ **Native WorkflowEngine feature** - Fully supported by the SDK
2. ✅ **Type-safe** - Can store JSON, strings, numbers, etc.
3. ✅ **Query-able** - Easy to filter and search
4. ✅ **Version-safe** - Won't break when WorkflowEngine updates
5. ✅ **Designer-compatible** - Already integrated in the designer UI

---

## 📋 Complete Example: Using Custom Fields in Your Application

### Scenario: Get all high-priority activities in a process

```csharp
public class WorkflowAnalyzer
{
    private readonly WorkflowRuntime _runtime;
    
    public WorkflowAnalyzer(WorkflowRuntime runtime)
    {
        _runtime = runtime;
    }
    
    public async Task<List<ActivityInfo>> GetHighPriorityActivitiesAsync(string schemeCode)
    {
        // Get the scheme
        var scheme = await _runtime.Builder.GetProcessSchemeAsync(schemeCode);
        
        var highPriorityActivities = new List<ActivityInfo>();
        
        foreach (var activity in scheme.Activities)
        {
            // Check for priority annotation
            var priorityAnnotation = activity.Annotations
                .FirstOrDefault(a => a.Name == "CustomPriority");
            
            if (priorityAnnotation?.Value == "high" || 
                priorityAnnotation?.Value == "critical")
            {
                highPriorityActivities.Add(new ActivityInfo
                {
                    Name = activity.Name,
                    State = activity.State,
                    Priority = priorityAnnotation.Value,
                    Category = activity.Annotations
                        .FirstOrDefault(a => a.Name == "CustomCategory")?.Value,
                    Notes = activity.Annotations
                        .FirstOrDefault(a => a.Name == "CustomNotes")?.Value
                });
            }
        }
        
        return highPriorityActivities;
    }
}

public class ActivityInfo
{
    public string Name { get; set; }
    public string State { get; set; }
    public string Priority { get; set; }
    public string Category { get; set; }
    public string Notes { get; set; }
}
```

---

## 🔧 Testing Your Custom Fields

### 1. In the Designer
1. Open an activity dialog
2. Fill in the custom fields (Priority, Category, Notes)
3. Click Save
4. Click "Download XML" button
5. Open the XML file and search for your custom data

### 2. In Code
```csharp
// In your controller or service
var scheme = await _runtime.Builder.GetProcessSchemeAsync("SimpleWF");
var activity = scheme.Activities.FirstOrDefault(a => a.Name == "YourActivityName");

// Log all annotations
foreach (var annotation in activity.Annotations)
{
    _logger.LogInformation($"Annotation: {annotation.Name} = {annotation.Value}");
}
```

---

## � Common Patterns Summary

### Pattern 1: Get Current Activity Annotations
```csharp
var activity = processInstance.ProcessScheme.FindActivity(processInstance.CurrentActivityName);
var priority = activity.Annotations.FirstOrDefault(a => a.Name == "CustomPriority")?.Value;
```

### Pattern 2: Get Scheme from Runtime
```csharp
var scheme = await runtime.Builder.GetProcessSchemeAsync("SimpleWF");
var activities = scheme.Activities;
```

### Pattern 3: Get Scheme from ProcessInstance
```csharp
var scheme = processInstance.ProcessScheme;
var transitions = scheme.Transitions;
```

### Pattern 4: Filter Activities by Annotation
```csharp
var highPriorityActivities = scheme.Activities
    .Where(a => a.Annotations.Any(ann => ann.Name == "CustomPriority" && ann.Value == "high"))
    .ToList();
```

### Pattern 5: Get All Custom Annotations
```csharp
var customAnnotations = activity.Annotations
    .Where(a => a.Name.StartsWith("Custom"))
    .ToDictionary(a => a.Name, a => a.Value);
```

---

## �📚 Additional Resources

- [WorkflowEngine.NET Documentation](https://workflowengine.io/documentation/)
- [Activity Annotations Documentation](https://workflowengine.io/documentation/scheme/activities#annotations)
- [Designer API Reference](https://workflowengine.io/documentation/main-terms/designer)
- [ProcessInstance API](https://workflowengine.io/documentation/main-terms/process-instance)

---

## ⚠️ Important Notes

1. **Field Names**: Custom field names are case-sensitive
2. **Data Types**: Annotations store values as strings. Parse as needed (`int.Parse`, `bool.Parse`, etc.)
3. **Performance**: Annotations are loaded with the scheme and cached in memory
4. **Versioning**: When you update a scheme, existing process instances may need migration
5. **Access**: Always access via `ProcessInstance.ProcessScheme` or `Runtime.Builder.GetProcessSchemeAsync()`
6. **Null Checks**: Always use `?.Value` or check for null before accessing annotation values

---

## 💡 Pro Tips

1. **Use Extension Methods**: Create helper extensions for cleaner code
2. **Cache Scheme**: If accessing frequently, cache the scheme to avoid repeated calls
3. **Validation**: Add validation in templates to ensure required custom fields are filled
4. **Documentation**: Document your custom field names and their purposes
5. **Migration**: Plan for scheme version migration if custom fields change

