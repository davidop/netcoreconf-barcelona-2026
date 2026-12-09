# Live demo hosting: MerlinOps API on Azure Container Apps

[← Copilot Studio integration design](copilot-studio-integration-design.md) · [Foundry adapter](foundry-adapter.md) · [Infrastructure](../infra/README.md) · [Security](security.md)

**Status (2026-12-09): deployed in the owner's development subscription, delegation route live behind Entra and exercised with a real presenter token, not yet called by Copilot Studio. Evaluation is still local and synthetic (`provenance: LOCAL_SYNTHETIC`); Foundry is not called.** Tenant, subscription, host names and app IDs are deliberately not recorded here.

## What runs where

| Piece | How it is created | Notes |
| --- | --- | --- |
| Resource group, Log Analytics, App Insights, Container Apps environment, ACR (Basic) | `infra/` Terraform with `deploy_enabled`, `enable_observability`, `enable_containerapps_hosting` | Local, git-ignored `terraform.tfvars` and state. |
| Foundry account (Entra-only, `disableLocalAuth=true`), project and model deployments | `infra/` Terraform with `foundry_mode = "create"` | Not yet called by the API. Calling it needs the **Azure AI User** role, which a subscription Owner must grant. |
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

What this proves: Entra validation, the scope and allow-list gate, the strict contract, idempotency and the PASS/DENY semantics work in the hosted app. What it does **not** prove: Foundry inference (not wired; needs the **Azure AI User** role), a Copilot Studio call (design step 3, separate approval) or any human approval (a technical PASS is not approval).

Still to verify: the Copilot Studio connection, and Foundry inference once the role is granted and an adapter exists.

## Tear down

`terraform destroy` in `infra/` (with the same local `terraform.tfvars`), then delete the Container App's leftovers if any and the Entra app registration.
