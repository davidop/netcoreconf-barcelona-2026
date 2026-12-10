# Requires PowerShell 7+ and an authenticated Azure CLI (az login --tenant <designated-tenant>).
# Deploys the MerlinOps API image to the existing Container App, with Foundry (managed identity)
# and Application Insights telemetry. See docs/live-hosting.md.
#
# DEFAULT IS READ-ONLY: without -Apply it only runs "show"/"list" commands and prints the plan.
# -Apply builds and pushes an image, assigns a system identity and updates the app: each of these is a
# cloud change that needs the owner's explicit confirmation for that run.
# Resource names, tenant and subscription are parameters: never commit them.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][Guid]$TenantId,
    [Parameter(Mandatory = $true)][Guid]$SubscriptionId,
    [Parameter(Mandatory = $true)][string]$ResourceGroup,
    [Parameter(Mandatory = $true)][string]$ContainerApp,
    [Parameter(Mandatory = $true)][string]$Registry,
    [Parameter(Mandatory = $true)][string]$FoundryAccount,
    [string]$AppInsights,
    [string]$ImageTag,
    [string]$PrimaryDeployment = 'gpt-5-mini',
    [string]$FallbackDeployment = 'gpt-5-nano',
    [int]$MissionTimeoutSeconds = 90,
    # Deploy the new image with Foundry disabled, e.g. while the identity has no data-plane role yet.
    [switch]$SkipFoundry,
    # Turn on the A2A adapter (CopilotA2A.cs) and advertise this app's FQDN in its card. Leaving the switch off
    # does not turn A2A off on an app where it is already on: set MerlinOps__CopilotDelegation__A2AEnabled=false for that.
    [switch]$EnableA2A,
    [switch]$Apply
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

# Roles whose data actions cover OpenAI v1 chat completions on the Foundry account.
$InferenceRoles = @('Foundry User', 'Azure AI User', 'Azure AI Developer', 'Cognitive Services OpenAI User')

# Plain function on purpose: $args passes "-o", "-g" etc. through to az instead of binding them here.
function Invoke-Az {
    $output = & az @args --only-show-errors
    if ($LASTEXITCODE -ne 0) { throw "az $($args[0..1] -join ' ') failed." }
    return $output
}

function Write-Step([string]$Text) { Write-Host "`n== $Text" -ForegroundColor Cyan }

if (-not (Get-Command az -ErrorAction SilentlyContinue)) { throw 'Azure CLI was not found.' }
foreach ($name in @($ResourceGroup, $ContainerApp, $Registry, $FoundryAccount, $AppInsights) | Where-Object { $_ }) {
    if ($name -notmatch '^[A-Za-z0-9][A-Za-z0-9_.()-]{0,89}$') { throw "Refusing unexpected resource name '$name'." }
}

Write-Step 'Tenant and subscription guard'
$account = Invoke-Az account show --query '{tenant:tenantId, sub:id}' -o json | ConvertFrom-Json
if ($account.tenant -ne $TenantId.ToString()) { throw 'The signed-in tenant is not the designated tenant. Run az login --tenant <designated-tenant>.' }
if ($account.sub -ne $SubscriptionId.ToString()) { Invoke-Az account set --subscription $SubscriptionId.ToString() | Out-Null }
Write-Host 'Designated tenant and subscription selected.'

Write-Step 'Current Container App (read-only)'
$app = Invoke-Az containerapp show -g $ResourceGroup -n $ContainerApp -o json | ConvertFrom-Json
# Another deployment (another presenter or session) may be running: fail before building rather than mid-way.
if ($app.properties.provisioningState -notin @('Succeeded', 'Failed', 'Canceled')) {
    throw "The Container App is '$($app.properties.provisioningState)': another operation is in progress. Coordinate, wait for it to finish and re-run."
}
$fqdn = $app.properties.configuration.ingress.fqdn
$currentImage = $app.properties.template.containers[0].image
$principalId = $app.identity.principalId
Write-Host "Image:    $currentImage"
Write-Host "Identity: $(if ($principalId) { 'system-assigned present' } else { 'none' })"

if (-not $ImageTag) { $ImageTag = (Get-Date -Format 'yyyyMMdd') + '-' + (git rev-parse --short HEAD) }
$newImage = "$Registry.azurecr.io/merlinops-api:$ImageTag"

Write-Step 'Foundry (read-only)'
$foundry = Invoke-Az cognitiveservices account show -g $ResourceGroup -n $FoundryAccount -o json | ConvertFrom-Json
$foundryEndpoint = ($foundry.properties.endpoints.'OpenAI Language Model Instance API').TrimEnd('/') + '/openai/v1/'
$hasRole = $false
if ($principalId) {
    $roles = Invoke-Az role assignment list --assignee $principalId --scope $foundry.id --include-inherited --query '[].roleDefinitionName' -o json | ConvertFrom-Json
    $hasRole = [bool]($roles | Where-Object { $InferenceRoles -contains $_ })
}
Write-Host "Container App identity can call the models: $hasRole"

$connectionString = $null
if ($AppInsights) {
    Write-Step 'Application Insights (read-only)'
    $connectionString = Invoke-Az monitor app-insights component show -g $ResourceGroup -a $AppInsights --query connectionString -o tsv
    Write-Host "Connection string found: $([bool]$connectionString) (never printed)"
}

Write-Step 'Plan'
Write-Host "1. Build and push $newImage with ACR Tasks (src/MerlinOps.Api/Dockerfile)."
Write-Host "2. $(if ($principalId) { 'Keep' } else { 'Assign' }) the system-assigned identity of the Container App."
if (-not $SkipFoundry) {
    Write-Host "3. Foundry: Credential=ManagedIdentity, $PrimaryDeployment then $FallbackDeployment."
    if (-not $hasRole) {
        Write-Host "   BLOCKED until a subscription Owner grants an inference role to the app identity:" -ForegroundColor Yellow
        Write-Host "   az role assignment create --assignee-object-id <app-principal-id> --assignee-principal-type ServicePrincipal --role 'Foundry User' --scope <foundry-account-id>" -ForegroundColor Yellow
    }
} else { Write-Host '3. Foundry stays disabled (-SkipFoundry).' }
Write-Host "4. Telemetry: $(if ($connectionString) { 'APPLICATIONINSIGHTS_CONNECTION_STRING as a Container App secret' } else { 'not configured' })."
Write-Host "5. A2A adapter: $(if ($EnableA2A) { "on, card advertises https://<app-fqdn>/api/integrations/copilot/a2a" } else { 'unchanged' })."
Write-Host "6. Smoke test: /health 200 and /api/config 404 on the public surface$(if ($EnableA2A) { '; A2A card 200 and anonymous A2A call 401' })."

if (-not $Apply) {
    Write-Host "`nREAD-ONLY: nothing was changed. Re-run with -Apply after the owner confirms this deployment." -ForegroundColor Green
    return
}

Write-Step 'Apply: build and push image'
$repoRoot = (git rev-parse --show-toplevel)
Invoke-Az acr build --registry $Registry --image "merlinops-api:$ImageTag" --file (Join-Path $repoRoot 'src/MerlinOps.Api/Dockerfile') $repoRoot | Out-Null
Write-Host "Pushed $newImage"

if (-not $principalId) {
    Write-Step 'Apply: assign system identity'
    $principalId = Invoke-Az containerapp identity assign -g $ResourceGroup -n $ContainerApp --system-assigned --query principalId -o tsv
    Write-Host 'System-assigned identity created.'
}

$envVars = @("MerlinOps__CopilotDelegation__MissionTimeoutSeconds=$MissionTimeoutSeconds")
if (-not $SkipFoundry) {
    $roles = Invoke-Az role assignment list --assignee $principalId --scope $foundry.id --include-inherited --query '[].roleDefinitionName' -o json | ConvertFrom-Json
    if (-not ($roles | Where-Object { $InferenceRoles -contains $_ })) {
        throw "The Container App identity has no inference role on the Foundry account yet. Ask the Owner to grant 'Foundry User' to principal $principalId, or re-run with -SkipFoundry."
    }
    $envVars += @(
        'MerlinOps__Foundry__Enabled=true',
        "MerlinOps__Foundry__Endpoint=$foundryEndpoint",
        'MerlinOps__Foundry__Credential=ManagedIdentity',
        "MerlinOps__Foundry__PrimaryDeployment=$PrimaryDeployment",
        "MerlinOps__Foundry__FallbackDeployment=$FallbackDeployment")
}
if ($EnableA2A) {
    $envVars += @(
        'MerlinOps__CopilotDelegation__A2AEnabled=true',
        "MerlinOps__CopilotDelegation__A2APublicBaseUrl=https://$fqdn")
}
if ($connectionString) {
    Write-Step 'Apply: telemetry secret'
    Invoke-Az containerapp secret set -g $ResourceGroup -n $ContainerApp --secrets "appinsights-conn=$connectionString" | Out-Null
    $envVars += 'APPLICATIONINSIGHTS_CONNECTION_STRING=secretref:appinsights-conn'
}

Write-Step 'Apply: update Container App'
Invoke-Az containerapp update -g $ResourceGroup -n $ContainerApp --image $newImage --set-env-vars @envVars | Out-Null

# Smoke-test the NEW revision: /health also answers from the old one while traffic is still switching.
Write-Step 'Wait for the new revision'
$revision = Invoke-Az containerapp show -g $ResourceGroup -n $ContainerApp --query properties.latestRevisionName -o tsv
$ready = $false
foreach ($attempt in 1..40) {
    $state = Invoke-Az containerapp revision show -g $ResourceGroup -n $ContainerApp --revision $revision `
        --query '{health:properties.healthState, traffic:properties.trafficWeight}' -o json | ConvertFrom-Json
    if ($state.health -eq 'Healthy' -and $state.traffic -eq 100) { $ready = $true; break }
    Start-Sleep -Seconds 6
}
if (-not $ready) { throw "Revision $revision is not healthy with all traffic after 4 minutes: check its logs." }
Write-Host "Revision $revision is healthy and takes all traffic."
Start-Sleep -Seconds 10  # let the ingress drain the previous revision

Write-Step 'Smoke test'
$health = $null
foreach ($attempt in 1..20) {
    try { $health = Invoke-WebRequest -Uri "https://$fqdn/health" -SkipHttpErrorCheck -TimeoutSec 15; if ($health.StatusCode -eq 200) { break } } catch { }
    Start-Sleep -Seconds 6
}
$config = Invoke-WebRequest -Uri "https://$fqdn/api/config" -SkipHttpErrorCheck -TimeoutSec 15
Write-Host "/health:     $($health.StatusCode) (expected 200)"
Write-Host "/api/config: $($config.StatusCode) (expected 404: delegation-only surface)"
if ($health.StatusCode -ne 200 -or $config.StatusCode -ne 404) { throw 'Smoke test failed: check the revision logs before the talk.' }
if ($EnableA2A) {
    $a2a = "https://$fqdn/api/integrations/copilot/a2a"
    $card = Invoke-WebRequest -Uri "$a2a/.well-known/agent-card.json" -SkipHttpErrorCheck -TimeoutSec 15
    $anonymous = Invoke-WebRequest -Uri $a2a -Method Post -ContentType 'application/json' -Body '{}' -SkipHttpErrorCheck -TimeoutSec 15
    $cardUrl = if ($card.StatusCode -eq 200) { ($card.Content | ConvertFrom-Json).url } else { $null }
    Write-Host "A2A card:           $($card.StatusCode) (expected 200), advertises this app: $($cardUrl -eq $a2a)"
    Write-Host "A2A anonymous call: $($anonymous.StatusCode) (expected 401)"
    if ($card.StatusCode -ne 200 -or $cardUrl -ne $a2a -or $anonymous.StatusCode -ne 401) { throw 'A2A smoke test failed: check the revision logs.' }
}
Write-Host "`nDeployed $newImage. Next: a mission with a real token (docs/live-hosting.md)." -ForegroundColor Green
