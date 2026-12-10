# Live demo hosting: MerlinOps API on Azure Container Apps

[← Copilot Studio integration design](copilot-studio-integration-design.md) · [Foundry adapter](foundry-adapter.md) · [Infrastructure](../infra/README.md) · [Security](security.md)

**Status (2026-12-09): deployed in the owner's development subscription, delegation route live behind Entra and exercised with a real presenter token, telemetry flowing to Application Insights, called through the Power Platform custom connector and by the published Copilot Studio agent from its test pane, Microsoft 365 Copilot and Teams ([runbook](../copilot-studio/live-connection.md)). Since 17:39 UTC the hosted app also calls Foundry with its managed identity, and the agent shows the model's explanation ([Foundry enabled](#foundry-enabled-in-the-hosted-app-2026-12-09)). The decision itself is still made by the local deterministic policy on synthetic data (`provenance: LOCAL_SYNTHETIC`).** Tenant, subscription, host names and app IDs are deliberately not recorded here.

## What runs where

| Piece | How it is created | Notes |
| --- | --- | --- |
| Resource group, Log Analytics, App Insights, Container Apps environment, ACR (Basic) | `infra/` Terraform with `deploy_enabled`, `enable_observability`, `enable_containerapps_hosting` | Local, git-ignored `terraform.tfvars` and state. |
| Foundry account (Entra-only, `disableLocalAuth=true`), project and model deployments | `infra/` Terraform with `foundry_mode = "create"` | Called by the hosted API since 2026-12-09 (managed identity). Calling it needs **Foundry User** (formerly *Azure AI User*) or **Azure AI Developer** on the account for the caller's identity, which a subscription Owner must grant. |
| Container App running `src/MerlinOps.Api/Dockerfile` | `az containerapp create` | Max 1 replica, HTTPS only. Created with scale to zero; kept at one replica for the talk since 2026-12-09 ([always on](#always-on-for-the-talk-2026-12-09)). |
| Entra app registration (scope `incident.evaluate`, app role `MerlinOps.Operator`, v2 tokens) | `az ad app create` + Graph patch | The API validates issuer, audience, lifetime and signature. |

## Container App configuration

```text
MerlinOps__CopilotDelegation__Enabled=true
MerlinOps__CopilotDelegation__Authority=https://login.microsoftonline.com/<tenant-id>/v2.0
MerlinOps__CopilotDelegation__Audience=<api-app-client-id>
MerlinOps__CopilotDelegation__AllowedUsers__0=<presenter-object-id>
MerlinOps__PublicSurface=DelegationOnly
AllowedHosts=<container-app-fqdn>          # never "*"
# A2A adapter (docs/copilot-studio-compatibility.md), set by the deploy script with -EnableA2A; on since 2026-12-10:
MerlinOps__CopilotDelegation__A2AEnabled=true
MerlinOps__CopilotDelegation__A2APublicBaseUrl=https://<container-app-fqdn>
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

Both were verified later the same day: the Copilot Studio connection ([runbook](../copilot-studio/live-connection.md), step 9) and hosted Foundry inference ([below](#foundry-enabled-in-the-hosted-app-2026-12-09)).

## Deployed with telemetry (2026-12-09)

With the owner's confirmation for this run, `tools/deploy-merlinops-api.ps1 ... -SkipFoundry -Apply` was executed from `main` at `034dd1c`:

| Step | Result |
| --- | --- |
| Image built with ACR Tasks | `merlinops-api:20261209-034dd1c`, now the latest ready revision |
| System-assigned managed identity | Created. It has **no** role on the Foundry account yet. |
| App Insights connection string | Stored as the app secret `appinsights-conn`; the app reads it through `secretref` (never printed) |
| Foundry | Left disabled (`-SkipFoundry`); missions report `modelStatus: NOT_CONNECTED` |
| Smoke test | `/health` 200, `/api/config` 404 |

Then one mission was sent with a real presenter token (scenario `incident-policy-block`): 202 `PENDING_EVALUATION`, then `COMPLETED`, outcome `BLOCKED`, with a 32-hex `traceId`. Searching Application Insights for that `traceId` as the operation ID returned, about five minutes later:

| Item | What it showed |
| --- | --- |
| `request` `POST /api/integrations/copilot/mission` | success, ~8 ms (the mission is accepted and evaluated in the background) |
| `dependency` (InProc) `merlinops.mission.evaluate`, same operation | ~0.5 s; tags `merlinops.decision=DENY`, `merlinops.decision_reason=INCIDENT_RETRY_LIMIT`, `merlinops.outcome=BLOCKED`, `merlinops.human_approval=NOT_REQUESTED`, `merlinops.data_provenance=LOCAL_SYNTHETIC`, `merlinops.model.status=NOT_CONNECTED`, `merlinops.cloud_writes_enabled=False` |
| `customMetrics` `merlinops.missions` | 1, by `merlinops.scenario`, `merlinops.mission.status`, `merlinops.decision` |

No user, object ID, correlation ID or request body appeared in the custom dimensions. What this proves: the hosted app exports traces and metrics, and a mission can be found by its `traceId`. What it does **not** prove: a Copilot Studio call, Foundry inference or a human approval.

## Redeployed with contract 0.3.1 (2026-12-09)

With the owner's confirmation for this run, `tools/deploy-merlinops-api.ps1 ... -SkipFoundry -Apply` was executed again from `main` at `23abd89`. That image includes the explainer fix (a PASS is not final) and contract 0.3.1 (properties without a value are omitted).

| Check | Result |
| --- | --- |
| Image | `merlinops-api:20261209-23abd89`; the existing system-assigned identity was kept, and it still has no Foundry role |
| Smoke test | `/health` 200, `/api/config` 404 |
| DENY mission with a real presenter token | `COMPLETED`, `DENY`, `BLOCKED`, `humanApproval: NOT_REQUESTED`, `modelStatus: NOT_CONNECTED` |
| `GetMission` body | **No `null` values.** The properties that do not apply without a model (`model`, `modelExplanation`, `modelInputTokens`, `modelOutputTokens`, `modelAttempts`) are absent. |

## Presenter access (2026-12-09)

With the owner's confirmation:

- **Allow-list:** the Container App now has three `AllowedUsers` entries: David (`__0`) and both of Érika's accounts in the tenant, her member account (`__1`) and her guest account (`__2`). Changing the environment variables created a new revision; the image is unchanged. Object IDs are not recorded here.
- **Operator role:** David's account was assigned the API app role `MerlinOps.Operator`, which lets `GetMission` return any mission by ID instead of only the caller's own. The `roles` claim appears only in tokens issued after the assignment; it has not yet been checked in a token.

The agent's calls through the connector are recorded in the [connector runbook](../copilot-studio/live-connection.md) (step 9): two missions from the Copilot Studio test pane, PASS and DENY, visible in Application Insights.

## Always on for the talk (2026-12-09)

With the owner's confirmation, the app was changed from scale to zero to **one replica at all times** (`minReplicas = 1`, `maxReplicas = 1`). With scale to zero, the first request after an idle period waited about 30 seconds while a replica started, which is too long for a call from Copilot Studio on stage.

| Check | Result |
| --- | --- |
| Scale | min 1 / max 1; the new revision is healthy, runs one replica and takes all traffic |
| Image | unchanged (`merlinops-api:20261209-23abd89`) |
| Smoke test | `/health` 200 in under one second with no cold start; `/api/config` 404 |

Redeploying with `tools/deploy-merlinops-api.ps1` does not change the scale settings. This adds a continuous charge for one replica (0.25 vCPU, 0.5 GiB) while it stays on. **After the talk, return to scale to zero:**

```bash
az containerapp update -n <app> -g <rg> --min-replicas 0
```

## Foundry enabled in the hosted app (2026-12-09)

With the owner's confirmation for each action:

1. **Role.** The tenant Global Administrator briefly turned on *Access management for Azure resources* (Entra → Properties), because the deploying account is only Contributor and the subscription Owner is another presenter. The Container App's system-assigned identity was granted **Foundry User**, scoped to the Foundry account only, at 17:33 UTC. The elevation was turned off straight away and a check confirmed no role was left at the root scope.
2. **Redeploy.** `tools/deploy-merlinops-api.ps1 ... -Apply` without `-SkipFoundry` was run from `main` at `f94d3b1`. The read-only plan detected the role before applying.

| Check | Result |
| --- | --- |
| Image and revision | `merlinops-api:20261209-f94d3b1`; the new revision is healthy and takes all traffic; scale unchanged (min 1 / max 1) |
| Foundry settings | `Enabled=true`, `Credential=ManagedIdentity`, primary `gpt-5-mini`, fallback `gpt-5-nano` |
| Smoke test | `/health` 200, `/api/config` 404 |
| PASS mission from Microsoft 365 Copilot, 17:41 UTC | PASS → `AWAITING_HUMAN_REVIEW`, `NOT_REQUESTED`; `modelStatus: LIVE_MODEL_RESPONSE`, `gpt-5-mini:OK`, no fallback; 315 tokens in / 239 out; model latency 11.5 s (first call, including the first managed-identity token) |
| DENY mission from Microsoft 365 Copilot, 17:49 UTC | DENY → `BLOCKED`, `INCIDENT_RETRY_LIMIT`; `LIVE_MODEL_RESPONSE`, `gpt-5-mini:OK`; 298 in / 210 out; 2.5 s |
| Application Insights | `merlinops.model.explain` spans with the status, model, attempts, tokens and latency; `gen_ai` chat spans for `gpt-5-mini`; `ManagedIdentityCredential.GetToken`; `POST /openai/v1/chat/completions` succeeded. Prompts and model text are not recorded. |

The role took effect in about 8 minutes this time (24 minutes for a user account in the morning). The decision fields did not change: the model only explains a decision that was already made ([Foundry adapter](foundry-adapter.md)). Both explanations said that the decision came from the deterministic policy and that the data is synthetic; the PASS one said that a PASS is not a final approval.

What this does **not** prove: model cost (`costUsd` is always null), quality evaluations, live event streaming or any human approval. The 55.6% fewer tool calls that the PASS explanation repeats comes from the synthetic fixture (9 vs 4 local calls), not from a measured saving.

## Review routes and A2A enabled in the hosted app (2026-12-10)

Two owner-confirmed deployments from `main` at about 02:00 UTC, by two sessions working in parallel:

1. **`--0000007`, image `20261210-7a016a6`**, by the session rolling out the human review (#77), as step 2 of its plan ([runbook](../copilot-studio/live-connection.md#human-review-tools)). It added the review routes. That session reported `/health` 200, `/api/config` 404, and 401 without a token on the review routes. Connector 0.4.0, the review tools and publishing are separate steps.
2. **`--0000008`, image `20261210-247575d`**, with `-EnableA2A`. It adds #84, the A2A adapter with an explicit scenario, and turns A2A on. The first attempt failed with `ContainerAppOperationInProgress` because it overlapped with deployment 1, and it changed nothing. It was re-run after checking with that session that nothing was being verified on `--0000007`: replacing a revision drops the reviews held in memory.

| Check (2026-12-10 02:18 UTC, from outside) | Result |
| --- | --- |
| Revision `--0000008` | Healthy, 100 % of traffic; `--0000007` no longer active |
| Settings | Unchanged (Entra, allow-list, Foundry with managed identity, App Insights), plus `A2AEnabled` and `A2APublicBaseUrl` |
| `GET /health` / `GET /api/config` | 200 / 404 |
| A2A card, `…/a2a/.well-known/agent-card.json` and `…/agent.json` | 200; `url` is this app's A2A endpoint; protocol versions 1.0 and 0.3 |
| `POST …/a2a` without a token | 401 |
| `POST /api/integrations/copilot/mission` and `GET …/missions/pending-review` without a token (02:24 UTC) | 401 / 401 |

- **Smoke-test race, fixed in the script.** The script's own A2A check reported 404: it ran while the previous revision, which has no A2A, still answered, because `/health` passes on either revision. The script now waits until the new revision is healthy and takes all traffic before it checks. It also refuses to start while another operation is in progress.
- **Connected later the same day.** See [A2A connected from the test pane](#a2a-connected-from-the-test-pane-2026-12-10).
- **Behaviour change for the published agent.** Since `--0000007`, a PASS mission returns `humanApproval: REQUESTED` (it was `NOT_REQUESTED`) and expires after 30 minutes without a review. The live connector is still 0.3.1, which declares no enum for that field. The agent's instructions still say "always `NOT_REQUESTED`" until the #77 rollout updates them.

## A2A connected from the test pane (2026-12-10)

With the owner's confirmation for each step, from about 02:30 to 02:58 UTC, on revision `--0000008` (no redeploy):

1. **Client app.** A separate Entra app, "MerlinOps A2A client", used only by the A2A connector. Admin consent (all principals) for `incident.evaluate` and `offline_access`.
2. **Secret.** One client secret, `a2a-wizard-endpoint`, expiring on **2026-12-17**. A first secret, `a2a-wizard`, made for the first connector, was deleted the same day (see cleanup below). Each was created straight into the clipboard, pasted once into the wizard's masked field, and the clipboard was then cleared. Neither value was printed, saved or shown on screen.
3. **Connector and redirect URI.** Wizard with OAuth 2.0 Manual. The app has a single web redirect URI: the per-connector one for `MerlinOps-A2A-Endpoint`. The first connector's URI was removed.
4. **Connection.** Created by David, with his own sign-in.
5. **Connected agent.** `MerlinOps-A2A-Endpoint` was added under **Connected agents** in the demo agent's **draft**. **Not published** at that point; it was published later the same day with A2A as the evaluation route ([runbook](../copilot-studio/live-connection.md#evaluation-over-a2a-2026-12-10)).

| Check (test pane, one conversation) | Result |
| --- | --- |
| First attempt, URL = card URL | `GET` card 200, then `POST …/a2a/.well-known/agent-card.json` 405 twice; the tool call failed in about 170 ms. Cause: the connector posts to the URL that was entered ([finding](copilot-studio-compatibility.md#a2a-adapter-built-locally-2026-12-10)) |
| Re-added with the endpoint URL | The wizard requested five card names under the endpoint, then the same names at the host root. `agent-card.json` and `agent.json` returned 200 and the rest 404, but name and description were not filled in |
| "…evaluar INC-2042 con el escenario incident-improvement" | Trace: "Se usó una herramienta: MerlinOps-A2A-Endpoint". `POST …/a2a` 200 (11.4 s). Reply: PASS, `POLICY_PASSED_APPROVAL_REQUIRED`, tool calls 9 → 4, `AWAITING_HUMAN_REVIEW`, `humanApproval: REQUESTED`, and "this PASS is not an approval" |
| Then, same conversation, "…incident-policy-block" | `POST …/a2a` 200 (3.1 s). Reply: DENY, `INCIDENT_RETRY_LIMIT`, `BLOCKED`, `humanApproval: NOT_REQUESTED`. Not refused as "two scenarios" |

- **What this proves.** A draft agent on the Microsoft Copilot harness can delegate to the MerlinOps API over A2A, with Entra OAuth and the caller's identity, through the same gates as REST. It does not prove publishing, Microsoft 365 Copilot or Teams, or Érika's connection.
- **The agent's own text.** The agent's reply restates the A2A reply in its own words; the fields above come from it and match the policy. Its instructions still name only the REST tools.
- **Two routes in the draft.** The draft now has both the REST tools and the A2A agent. The orchestrator chose A2A here because the request named it. Before publishing, decide which route the talk uses and adjust the instructions.
- **Cleaned up the same day (owner-confirmed).** The unused secret `a2a-wizard` was deleted from the client app, and the first custom connector, `MerlinOps-A2A`, was deleted from the environment together with its connection. Left: the custom connectors `MerlinOps Delegation` (REST) and `MerlinOps-A2A-Endpoint`, and their connections, all connected.
- **To clean up after the talk.** Delete the secret (or the whole client app) and its redirect URI, and remove the `MerlinOps-A2A-Endpoint` connector and its connection from the environment.

## Redeployed with the .NET 10.0.16 security fix (2026-12-10)

Advisory [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) is a high-severity .NET denial of service affecting 10.0.0–10.0.15. It was published at 01:42 UTC, after `--0000008` was built. That image pulled the vulnerable `Microsoft.Bcl.Cryptography` 10.0.2 transitively, through JwtBearer. #92 moved the packages to 10.0.16. With the owner's confirmation, the app was rebuilt from `main` at `5698973` (which includes #92) with `-EnableA2A`. The base images already carry runtime 10.0.16.

Two other sessions were warned first. One was testing reviews on the live API, so the deployment waited until it finished: a new revision drops the reviews and missions held in memory.

| Check (2026-12-10, about 11:29 UTC) | Result |
| --- | --- |
| Revision `--0000009`, image `20261210-5698973` | Healthy, 100 % of traffic. `--0000008` was briefly still active at 0 %; the app is in single-revision mode, so the platform then deactivated it (checked later: inactive, stopped, 0 replicas). No manual deactivation was needed |
| Script smoke test | `/health` 200, `/api/config` 404, A2A card 200 advertising this app, anonymous A2A call 401 |
| From outside, without a token | `…/a2a/.well-known/agent.json` 200; `POST …/a2a`, `POST …/mission` and `GET …/missions/pending-review` 401 |
| A2A mission from the test pane (draft agent, `MerlinOps-A2A-Endpoint`) | `incident-policy-block` returned DENY (`INCIDENT_RETRY_LIMIT`, `BLOCKED`, `humanApproval: NOT_REQUESTED`); `POST …/a2a` 200 served by `--0000009` |

- **No Copilot Studio change was needed.** The URL is unchanged, so the A2A connection and the REST connector kept working.
- **Side effect of the advisory.** Since 01:42 UTC, `dotnet restore` fails with NU1903 (warnings as errors) on any commit before #92, so older commits can no longer be rebuilt as they are.

## Redeployed with the traceId in the A2A reply (2026-12-10)

#103 makes the A2A reply carry the mission's `traceId`, both in the text and as `merlinops.traceId` in the message metadata. It is the same value the REST `GetMission` returns to the same caller: the Application Insights operation ID, with no user data. With the owner's confirmation, the app was rebuilt from `main` at `0cc586b` (which includes #103) with `-EnableA2A`.

| Check (2026-12-10, about 12:05 UTC) | Result |
| --- | --- |
| Revision `--0000010`, image `20261210-0cc586b` | Healthy, 100 % of traffic. `--0000009` was deactivated by single-revision mode (checked later: inactive, stopped, 0 replicas) |
| Script smoke test | `/health` 200, `/api/config` 404, A2A card 200 advertising this app, anonymous A2A call 401 |
| From outside, without a token | `/health` 200, `…/a2a/.well-known/agent.json` 200; `POST …/a2a`, `POST …/mission` and `GET …/missions/pending-review` 401 |
| `traceId` in a live A2A reply (checked about 12:23 UTC) | **Done.** From the draft's test pane, «Evalúa la propuesta de los ocho reintentos para INC-2042 y dime el traceId» went through `MerlinOps-A2A-Endpoint` and the reply gave DENY (`INCIDENT_RETRY_LIMIT`, `BLOCKED`, `humanApproval: NOT_REQUESTED`) with a 32-hex `traceId`. Searching Application Insights for that ID found `POST …/a2a` 200 (11.7 s) served by `--0000010`, with the `merlinops.mission.evaluate` span and the workflow spans under the same operation. Also covered by the unit test `A2A_03_…` |

- **No Copilot Studio change was needed.** The URL is unchanged.

## Deploying a new image, Foundry and telemetry

[`tools/deploy-merlinops-api.ps1`](../tools/deploy-merlinops-api.ps1) is **read-only by default**. It checks that Azure CLI is signed in to the expected tenant, then reports the current image, the app's managed identity, whether that identity holds an inference role on the Foundry account and whether App Insights is reachable, and prints the plan. Nothing changes without `-Apply`, which needs the owner's confirmation for that specific deployment.

```powershell
# Plan only (no changes)
./tools/deploy-merlinops-api.ps1 -TenantId <tenant-id> -SubscriptionId <subscription-id> `
  -ResourceGroup <rg> -ContainerApp <app> -Registry <acr> -FoundryAccount <account> -AppInsights <appi>
# After the owner confirms: build, assign identity, wire Foundry and telemetry, smoke test
./tools/deploy-merlinops-api.ps1 ... -Apply
# Same, plus the A2A adapter (card + JSON-RPC under /api/integrations/copilot/a2a)
./tools/deploy-merlinops-api.ps1 ... -EnableA2A -Apply
```

With `-EnableA2A` the script also sets `A2AEnabled=true` and `A2APublicBaseUrl=https://<app-fqdn>`, and the smoke test checks that the card answers 200 with this app's URL and that an anonymous A2A call gets 401, after waiting for the new revision to be healthy with all traffic. Leaving the switch off on a later run does not turn A2A off; set `MerlinOps__CopilotDelegation__A2AEnabled=false` for that.

### A2A client secret

The A2A wizard's OAuth 2.0 **Manual** mode needs a client secret; the REST connector does not, because it uses a managed identity. Each step below needs the owner's confirmation:

- **Where:** a secret on the existing connector client app, or on a separate client app used only for A2A, so that it can be deleted without touching the REST connector. The separate app is preferred.
- **Lifetime:** the shortest Entra allows that covers the talk (days, not the default months). Record its expiry date, never its value.
- **Custody:** the secret is pasted once into the Copilot Studio wizard, which stores it with the connector. It is not written to disk, this repository, a chat or a shell history, and it is not kept elsewhere. Key Vault adds nothing here because no code of ours reads it.
- **Rotation and removal:** to rotate, add a new secret, update the A2A agent's connection, then delete the old one. After the talk, delete the secret (or the whole A2A client app) and remove its redirect URI.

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
