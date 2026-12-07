#requires -Version 5.1
<#
.SYNOPSIS
  Preflight de la demo NetCoreConf: por defecto solo comprueba assets.
.DESCRIPTION
  -ExerciseLocal consulta exclusivamente localhost:5080 y ejecuta tres fixtures
  sintéticos. Nunca llama a Azure, Foundry, Copilot Studio o Terraform.
.EXAMPLE
  ./tools/conference-preflight.ps1
.EXAMPLE
  ./tools/conference-preflight.ps1 -ExerciseLocal
#>
[CmdletBinding()]
param([switch]$ExerciseLocal)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$required = @(
    'slides/slides.md',
    'slides/components/ConferenceCover.vue',
    'slides/components/ConferenceSponsors.vue',
    'slides/components/ConferenceThanks.vue',
    'slides/components/IncidentImprovement.vue',
    'slides/components/MissionControl.vue',
    'slides/public/conference/official-cover.webp',
    'slides/public/conference/official-sponsors.webp',
    'slides/public/conference/official-thanks.webp',
    'slides/public/conference/erika.webp',
    'slides/public/conference/david.webp',
    'slides/public/conference/mvp-badge.png',
    'slides/data/replay.json',
    'slides/package-lock.json',
    'docs/conference-mode.md',
    'docs/demo-runbook.md',
    'policies/guardrails.yaml'
)

Write-Host '[MerlinOps] Conference preflight: ningun cambio cloud'
foreach ($relative in $required) {
    $path = Join-Path $root ($relative -replace '/', [System.IO.Path]::DirectorySeparatorChar)
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Falta un recurso de escenario: $relative"
    }
}
Write-Host "[PASS] $($required.Count) recursos de escenario versionados."

if (-not $ExerciseLocal) {
    Write-Host '[NEXT] Arranca la API .NET (localhost:5080) y Slidev (localhost:3030).'
    Write-Host '[NEXT] Repite con -ExerciseLocal para los tres casos sinteticos.'
    return
}

foreach ($command in @('dotnet', 'node', 'npm')) {
    if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
        throw "Falta $command; instala primero las herramientas locales."
    }
}

$base = 'http://localhost:5080'
try {
    $health = Invoke-RestMethod -Uri "$base/health" -Method Get -TimeoutSec 6
    $preflight = Invoke-RestMethod -Uri "$base/api/integrations/preflight" -Method Get -TimeoutSec 6
} catch {
    throw "La API no responde en $base. Arranca 'dotnet run --project src/MerlinOps.Api'. Detalle: $($_.Exception.Message)"
}
if ($preflight.cloudWritesEnabled -ne $false) {
    throw 'BLOQUEADO: cloudWritesEnabled no es false; este test requiere modo local seguro.'
}
Write-Host '[PASS] API local disponible; cloudWritesEnabled=false.'
Write-Host "[INFO] Copilot Studio: $($preflight.copilotStudio); Foundry: $($preflight.foundry); MAF: $($preflight.maf)."
Write-Host '[INFO] Este preflight NO acredita conexion LIVE con la nube.'

$cases = @(
    @{ name = 'incident-improvement'; expectedDecision = 'PASS' },
    @{ name = 'incident-policy-block'; expectedDecision = 'DENY' },
    @{ name = 'incident-regression'; expectedDecision = 'PASS' }
)
foreach ($case in $cases) {
    $name = $case.name
    $body = @{ caseId = $name } | ConvertTo-Json -Compress
    try {
        $result = Invoke-RestMethod -Uri "$base/api/incident/compare" -Method Post -ContentType 'application/json' -Body $body -TimeoutSec 45
    } catch {
        throw "Fallo en ${name}: $($_.Exception.Message)"
    }
    if ($result.mode -ne 'SIMULATED') { throw "${name}: se esperaba SIMULATED." }
    if ($result.foundry.status -ne 'NOT_CONNECTED') { throw "${name}: Foundry no corresponde al fallback local documentado." }
    if ($result.cloudWritesEnabled -ne $false) { throw "${name}: cloudWritesEnabled no es false." }
    if ($result.technicalDecision -ne $case.expectedDecision) {
        throw "${name}: la decision fue $($result.technicalDecision), esperaba $($case.expectedDecision)."
    }
    if ($name -eq 'incident-improvement') {
        if ($result.v1.toolCalls -ne 9 -or $result.v2.toolCalls -ne 4) {
            throw 'El fixture del guion ya no tiene 9 y 4 llamadas.'
        }
        if ($result.humanApproval -ne 'NOT_REQUESTED') {
            throw 'La simulacion local no puede afirmar consentimiento humano.'
        }
    }
    if ($name -eq 'incident-policy-block') {
        $unsafe = @($result.audit | Where-Object { $_.kind -match 'approval|deployment' })
        if ($unsafe.Count -gt 0) { throw 'El caso DENY contiene eventos de aprobacion o despliegue.' }
    }
    if ($name -eq 'incident-regression') {
        if ($null -eq $result.rollback -or $result.rollback.verified -ne $true -or $result.rollback.restoredVersion -ne 'v1') {
            throw 'Restauracion local v2->v1 no verificada.'
        }
    }
    Write-Host "[PASS] $name : $($result.technicalDecision), $($result.outcome)."
}
Write-Host '[PASS] Tres casos ejecutados con fixtures sinteticos; FULL LIVE aun no demostrado.'
