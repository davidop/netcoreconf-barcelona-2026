# Live demo hosting: MerlinOps API on Azure Container Apps

[← Copilot Studio integration design](copilot-studio-integration-design.md) · [Foundry adapter](foundry-adapter.md) · [Infrastructure](../infra/README.md) · [Security](security.md)

**Status (2026-12-09): deployed in the owner's development subscription, delegation route live behind Entra and exercised with a real presenter token, not yet called by Copilot Studio. Evaluation is still local and synthetic (`provenance: LOCAL_SYNTHETIC`); Foundry is not called.** Tenant, subscription, host names and app IDs are deliberately not recorded here.

## What runs where

| Piece | How it is created | Notes |
| --- | --- | --- |
| Resource group, Log Analytics, App Insights, Container Apps environment, ACR (Basic) | `infra/` Terraform with `deploy_enabled`, `enable_observability`, `enable_containerapps_hosting` | Local, git-ignored `terraform.tfvars` and state. |
| Foundry account (Entra-only, `disableLocalAuth=true`), project and model deployments | `infra/` Terraform with `foundry_mode = "create"` | Not yet called by the hosted API. Calling it needs **Foundry User** (formerly *Azure AI User*) or **Azure AI Developer** on the account for the caller's identity, which a subscription Owner must grant. |
| Container App running `src/MerlinOps.Api/Dockerfile` | `az containerapp create` | Scale to zero, max 1 replica, HTTPS only. |
| Entra app registration (scope `incident.evaluate`, app role `MerlinOps.Operator`, v2 tokens) | `az ad app create` + Graph patch | The API validates issuer, audience, lifetime and signature. |

## Container App configuration

```text
MerlinOps__CopilotDelegation__Enabled=true
MerlinOps__CopilotDelegation__Authority=https://login.microsoftonline.com/<tenant-id>/v2.0
MerlinOps__CopilotDelegation__Audience=<api-app-client-id>
MerlinOps__CopilotDelegation__AllowedUsers__0=<presenter-object-id>
MerlinOps__PublicSurface=DelegationOnly
AllowedHosts=<container-app-fqdn>          # never "*"
```

- **`PublicSurface=DelegationOnly`** returns 404 for every route except `/health` and `/api/integrations/copilot/*`. The developer endpoints (`/api/incident/compare`, `/api/runs/*`, `/api/config`, …) are unauthenticated by design and must never be public. Startup fails if this mode is set without delegation.
- **`AllowedHosts`** stays `localhost` in `appsettings.json`; the hosted app sets only its own FQDN.
- **Image pull:** the deploying account is Contributor and cannot assign `AcrPull` to a managed identity, so the app pulls with a repository-scoped, read-only ACR token (`content/read`, `metadata/read` on `merlinops-api`) stored as an app secret. Switch to a managed identity once an Owner can assign the role.

## Verified from outside (2026-12-08)

| Request | Result |
| --- | --- |
| `GET /health` | 200 |
| `POST /api/integrations/copilot/mission` without token / with a forged token | 401 / 401 |
| `/api/config`, `/api/integrations/preflight`, `/api/incident/*`, `/api/runs/*` | 404 |
| Unknown `Host` header | 404 |
| Plain HTTP | 301 to HTTPS |

## Verified with a real Entra token (2026-12-09)

An allow-listed presenter signed in with Azure CLI (device code) and consented to the delegated scope. The access token was a v2 token for the API's audience with `scp = incident.evaluate`; it was never printed or stored.

| Request | Result |
| --- | --- |
| `POST …/mission`, scenario `incident-improvement` | 202, `PENDING_EVALUATION`, `cloudWritesEnabled: false` |
| Same request again (same correlation ID) | 202 with the **same** `missionId` (idempotent replay) |
| `GET …/mission/{missionId}` by the owner | 200: `COMPLETED`, technical decision **PASS** (`POLICY_PASSED_APPROVAL_REQUIRED`), outcome `AWAITING_HUMAN_REVIEW`, `humanApproval: NOT_REQUESTED` |
| `POST …/mission`, scenario `incident-policy-block` | 202, then `COMPLETED`, **DENY** (`INCIDENT_RETRY_LIMIT`), outcome `BLOCKED` |
| Same correlation ID with a different scenario | 409 `CORRELATION_ID_REUSED_WITH_DIFFERENT_PAYLOAD` |

What this proves: Entra validation, the scope and allow-list gate, the strict contract, idempotency and the PASS/DENY semantics work in the hosted app. What it does **not** prove: Foundry inference (not wired in the hosted app; needs **Foundry User** (formerly *Azure AI User*) or **Azure AI Developer**), a Copilot Studio call (design step 3, separate approval) or any human approval (a technical PASS is not approval).

Still to verify: the Copilot Studio connection, and Foundry inference once the role is granted and an adapter exists.

## Deploying a new image, Foundry and telemetry

[`tools/deploy-merlinops-api.ps1`](../tools/deploy-merlinops-api.ps1) is **read-only by default**. It checks that Azure CLI is signed in to the expected tenant, then reports the current image, the app's managed identity, whether that identity holds an inference role on the Foundry account and whether App Insights is reachable, and prints the plan. Nothing changes without `-Apply`, which needs the owner's confirmation for that specific deployment.

```powershell
# Plan only (no changes)
./tools/deploy-merlinops-api.ps1 -TenantId <tenant-id> -SubscriptionId <subscription-id> `
  -ResourceGroup <rg> -ContainerApp <app> -Registry <acr> -FoundryAccount <account> -AppInsights <appi>
# After the owner confirms: build, assign identity, wire Foundry and telemetry, smoke test
./tools/deploy-merlinops-api.ps1 ... -Apply
```

With `-Apply` the script:

1. builds the image in ACR (`az acr build`, tag `<date>-<commit>`);
2. enables the app's system-assigned managed identity;
3. stops if that identity has no inference role on the Foundry account (an Owner must grant **Foundry User** or **Azure AI Developer** to it first), unless `-SkipFoundry`;
4. stores the App Insights connection string as the app secret `appinsights-conn` (never printed);
5. updates the app with the new image and these settings (the Foundry ones are omitted with `-SkipFoundry`):

```text
MerlinOps__Foundry__Enabled=true
MerlinOps__Foundry__Endpoint=https://<account>.openai.azure.com/openai/v1/
MerlinOps__Foundry__Credential=ManagedIdentity      # TenantId is only needed with AzureCli
MerlinOps__Foundry__PrimaryDeployment=gpt-5-mini
MerlinOps__Foundry__FallbackDeployment=gpt-5-nano
MerlinOps__CopilotDelegation__MissionTimeoutSeconds=90
APPLICATIONINSIGHTS_CONNECTION_STRING=secretref:appinsights-conn
```

6. smoke-tests `/health` (200) and a developer route (404).

### Telemetry in Application Insights

When `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, the API exports OpenTelemetry traces and metrics through Azure Monitor; without it nothing is exported. Each mission is a `merlinops.mission.evaluate` span whose trace ID is the mission's `traceId`, so a Copilot Studio call can be found in App Insights by that ID (operation ID). Span tags carry the scenario, status, decision, reason, outcome, human-approval state and model evidence; they never carry the user, the correlation ID, prompts or model text. Metrics: `merlinops.missions` (by scenario, status and decision) and `merlinops.model.explanations` (by status and model).

## Tear down

`terraform destroy` in `infra/` (with the same local `terraform.tfvars`), then delete the Container App's leftovers if any and the Entra app registration.
