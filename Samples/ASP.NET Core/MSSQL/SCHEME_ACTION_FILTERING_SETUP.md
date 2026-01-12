# Scheme-Specific Action Filtering - Setup Guide

This guide explains how to set up and use database-driven action filtering for WorkflowEngine Designer.

## Overview

The system filters which actions appear in the Activity dialog dropdown based on the current workflow scheme code. The mappings are stored in a database table and loaded dynamically.

---

## Setup Steps

### 1. Run the SQL Migration

Execute the SQL script to create the database table:

```bash
# Path: WF.Sample.Business\Migrations\CreateSchemeActionMapping.sql
```

Run this script against your MSSQL database. It will:
- Create the `SchemeActionMapping` table
- Add indexes for performance
- Insert sample data for SimpleWF, ApprovalWF, and InvoiceWF
- Create a view `vw_SchemeActionMapping` for easy querying

### 2. Build the Project

The following files have been added:
- **Domain**: `WF.Sample.Domain\SchemeActionMapping.cs`
- **Repository Interface**: `WF.Sample.Business\DataAccess\ISchemeActionMappingRepository.cs`
- **Repository Implementation**: `WF.Sample.MsSql\Implementation\SchemeActionMappingRepository.cs`
- **API Controller**: `WF.Sample\Controllers\SchemeActionMappingController.cs`

Build the solution to ensure all dependencies are resolved.

### 3. Dependency Injection is Configured

The repository is registered in `autofac.json` and will be automatically injected.

### 4. Test the Setup

Start the application and navigate to:
```
http://localhost:[port]/Designer?code=SimpleWF
```

Open an activity dialog and check the Implementation actions dropdown. It should only show:
- MyAction
- MyAsyncAction
- ParamSetAction
- CollectCustomFields

---

## How It Works

### 1. **Database Storage**
```sql
-- Table structure
SchemeActionMapping
- Id (uniqueidentifier)
- SchemeCode (nvarchar) - e.g., "SimpleWF"
- ActionName (nvarchar) - e.g., "MyAction"
- IsEnabled (bit)
- CreatedDate (datetime)
- ModifiedDate (datetime)
```

### 2. **Backend Flow**
```
DesignerController.Index()
  ↓
ISchemeActionMappingRepository.GetAllSchemeMappingsAsync()
  ↓
Returns: Dictionary<string, List<string>>
  {
    "SimpleWF": ["MyAction", "MyAsyncAction", ...],
    "ApprovalWF": ["MyAsyncAction", "CollectCustomFields"]
  }
  ↓
Serialized to JSON → ViewBag.SchemeActionMappings
  ↓
Passed to JavaScript → window.schemeCodes
```

### 3. **Frontend Filtering**
```javascript
// In activity.html
methods.getFilteredActions = function () {
  var allActions = me.graph.getActionNames();
  var currentScheme = me.graph.designer.schemecode;
  
  if (window.schemeCodes[currentScheme]) {
    return allActions.filter(action => 
      window.schemeCodes[currentScheme].includes(action)
    );
  }
  
  return []; // No actions if scheme not configured
}
```

---

## Managing Mappings

### Option 1: Direct SQL

```sql
-- Add a mapping
INSERT INTO SchemeActionMapping (SchemeCode, ActionName, IsEnabled)
VALUES ('MyCustomWF', 'MyAction', 1);

-- View all mappings
SELECT * FROM vw_SchemeActionMapping;

-- Disable a mapping (soft delete)
UPDATE SchemeActionMapping 
SET IsEnabled = 0 
WHERE SchemeCode = 'SimpleWF' AND ActionName = 'MyAction';

-- Delete a mapping (hard delete)
DELETE FROM SchemeActionMapping 
WHERE SchemeCode = 'SimpleWF' AND ActionName = 'MyAction';
```

### Option 2: REST API

The API controller provides endpoints for programmatic management:

#### Get all mappings
```http
GET /api/SchemeActionMapping
Response: {
  "SimpleWF": ["MyAction", "MyAsyncAction"],
  "ApprovalWF": ["MyAsyncAction"]
}
```

#### Get actions for specific scheme
```http
GET /api/SchemeActionMapping/SimpleWF
Response: ["MyAction", "MyAsyncAction", "ParamSetAction"]
```

#### Add or update a mapping
```http
POST /api/SchemeActionMapping
Content-Type: application/json

{
  "schemeCode": "SimpleWF",
  "actionName": "NewAction",
  "isEnabled": true
}
```

#### Bulk replace mappings for a scheme
```http
POST /api/SchemeActionMapping/bulk
Content-Type: application/json

{
  "schemeCode": "SimpleWF",
  "actionNames": ["MyAction", "MyAsyncAction", "ParamSetAction"]
}
```

#### Delete a mapping
```http
DELETE /api/SchemeActionMapping/SimpleWF/MyAction
```

### Option 3: Using Postman/Curl

```bash
# Get all mappings
curl http://localhost:5000/api/SchemeActionMapping

# Add a mapping
curl -X POST http://localhost:5000/api/SchemeActionMapping \
  -H "Content-Type: application/json" \
  -d '{"schemeCode":"SimpleWF","actionName":"NewAction","isEnabled":true}'

# Bulk insert for a scheme
curl -X POST http://localhost:5000/api/SchemeActionMapping/bulk \
  -H "Content-Type: application/json" \
  -d '{"schemeCode":"SimpleWF","actionNames":["Action1","Action2","Action3"]}'
```

---

## Configuration Examples

### Example 1: SimpleWF with 4 actions
```sql
INSERT INTO SchemeActionMapping (SchemeCode, ActionName, IsEnabled) VALUES
('SimpleWF', 'MyAction', 1),
('SimpleWF', 'MyAsyncAction', 1),
('SimpleWF', 'ParamSetAction', 1),
('SimpleWF', 'CollectCustomFields', 1);
```

### Example 2: Restricted ApprovalWF
```sql
-- Only allow 2 specific actions for approval workflows
INSERT INTO SchemeActionMapping (SchemeCode, ActionName, IsEnabled) VALUES
('ApprovalWF', 'MyAsyncAction', 1),
('ApprovalWF', 'CollectCustomFields', 1);
```

### Example 3: Add a new custom scheme
```sql
-- Create mappings for a new custom workflow
INSERT INTO SchemeActionMapping (SchemeCode, ActionName, IsEnabled) VALUES
('CustomWorkflow', 'MyAction', 1),
('CustomWorkflow', 'CustomBusinessLogic', 1);
```

---

## Troubleshooting

### Issue: Actions not filtering
**Check:**
1. Database table exists: `SELECT * FROM SchemeActionMapping`
2. Mappings exist for your scheme: `SELECT * FROM SchemeActionMapping WHERE SchemeCode = 'YourScheme'`
3. Browser console shows loaded mappings: `console.log(window.schemeCodes)`
4. Correct scheme code in URL: `?code=SimpleWF`

### Issue: No actions showing at all
**Cause:** Scheme code not in database
**Solution:** Add mappings for your scheme code or add it to the table

### Issue: Repository not found error
**Cause:** Dependency injection not configured
**Solution:** Verify `autofac.json` has the SchemeActionMappingRepository registration

### Issue: SQL script fails
**Cause:** Table already exists or permission issues
**Solution:** 
- Check if table exists: `SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'SchemeActionMapping'`
- Verify database user has CREATE TABLE permissions

---

## Database Schema Details

### Primary Table: SchemeActionMapping
| Column | Type | Description |
|--------|------|-------------|
| Id | uniqueidentifier | Primary key (GUID) |
| SchemeCode | nvarchar(256) | Workflow scheme identifier |
| ActionName | nvarchar(256) | Action name from ActionProvider |
| IsEnabled | bit | Active flag (1=active, 0=disabled) |
| CreatedDate | datetime | When record was created |
| ModifiedDate | datetime | When record was last updated |

### Constraints
- **Primary Key**: Id
- **Unique Constraint**: (SchemeCode, ActionName)
- **Index**: SchemeCode with included columns

### View: vw_SchemeActionMapping
```sql
-- Shows only enabled mappings
SELECT SchemeCode, ActionName, IsEnabled, CreatedDate, ModifiedDate
FROM SchemeActionMapping
WHERE IsEnabled = 1;
```

---

## Advanced Scenarios

### Scenario 1: Dynamic Action Registration
When you add a new action to `ActionProvider.cs`, add it to the database:

```sql
-- New action added to ActionProvider
INSERT INTO SchemeActionMapping (SchemeCode, ActionName, IsEnabled)
VALUES ('SimpleWF', 'YourNewAction', 1);
```

### Scenario 2: Multi-Tenant Support
Add a TenantId column to filter by organization:

```sql
ALTER TABLE SchemeActionMapping ADD TenantId nvarchar(50) NULL;
CREATE INDEX IX_SchemeActionMapping_Tenant ON SchemeActionMapping(TenantId, SchemeCode);
```

### Scenario 3: Role-Based Action Filtering
Combine with user roles to further restrict actions:

```sql
CREATE TABLE SchemeActionRoleMapping (
    Id uniqueidentifier PRIMARY KEY DEFAULT NEWID(),
    SchemeCode nvarchar(256),
    ActionName nvarchar(256),
    RoleName nvarchar(256),
    IsEnabled bit
);
```

---

## Performance Considerations

### Caching
Consider implementing caching for the mappings:

```csharp
// In DesignerController
private static Dictionary<string, List<string>> _cachedMappings;
private static DateTime _cacheExpiry = DateTime.MinValue;

public async Task<ActionResult> Index(string schemeName)
{
    if (_cachedMappings == null || DateTime.Now > _cacheExpiry)
    {
        _cachedMappings = await _schemeActionMappingRepository.GetAllSchemeMappingsAsync();
        _cacheExpiry = DateTime.Now.AddMinutes(10); // Cache for 10 minutes
    }
    
    ViewBag.SchemeActionMappings = JsonSerializer.Serialize(_cachedMappings);
    return View();
}
```

### Database Indexing
The provided migration includes optimized indexes:
- Primary key on Id
- Unique constraint on (SchemeCode, ActionName)
- Non-clustered index on SchemeCode with included columns

---

## Summary

✅ Database table created with sample data
✅ Repository pattern implemented with Dapper
✅ Dependency injection configured in autofac.json
✅ DesignerController updated to load mappings
✅ Index.cshtml configured for Mode 2 (object mapping)
✅ activity.html filters actions based on window.schemeCodes
✅ REST API available for managing mappings

**Next Steps:**
1. Run the SQL migration script
2. Build and start the application
3. Test with: `/Designer?code=SimpleWF`
4. Manage mappings via SQL or REST API as needed
