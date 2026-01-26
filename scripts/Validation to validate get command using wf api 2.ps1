$processId = "70b7343d-8200-46a5-abed-a494103e3274"
$identityId = "81537e21-91c5-4811-a546-2dddff6bf409"

$available = Invoke-RestMethod -Method Post `
  -Uri "https://localhost:44338/workflow-api/rpc/get-available-commands" `
  -Headers @{ 
    "accept" = "application/json"
    "Workflow-Api-Tenant-ID" = "Tenant_Tenant2"
  } `
  -ContentType "application/json" `
  -Body (@{
    processId = $processId
    identityIds = @($identityId)
    conditionCheck = $true
  } | ConvertTo-Json)

$available.availableCommands