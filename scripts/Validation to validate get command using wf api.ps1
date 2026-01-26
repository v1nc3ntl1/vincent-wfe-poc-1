$processId = "d82aaebd-f851-4365-a897-3d59348faae6"
$identityId = "E41B48E3-C03D-484F-8764-1711248C4F8A"

$available = Invoke-RestMethod -Method Post `
  -Uri "https://localhost:44338/workflow-api/rpc/get-available-commands" `
  -Headers @{ 
    "accept" = "application/json"
    "Workflow-Api-Tenant-ID" = "Tenant_Tenant2"  # <-- Add this!
  } `
  -ContentType "application/json" `
  -Body (@{
    processId = $processId
    identityIds = @($identityId)
    conditionCheck = $true
  } | ConvertTo-Json)

$available