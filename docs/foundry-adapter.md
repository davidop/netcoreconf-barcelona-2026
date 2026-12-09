# Foundry adapter: the model explains, policy decides

[← Live hosting](live-hosting.md) · [Copilot Studio integration design](copilot-studio-integration-design.md) · [Security](security.md)

**Status (2026-12-09): implemented, exercised locally against the real Foundry resource, and enabled in the hosted app with its managed identity since 17:39 UTC. Missions sent from the published Copilot Studio agent return live explanations (`LIVE_MODEL_RESPONSE` from `gpt-5-mini`; [evidence](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09)).** The first attempts were rejected with `401 PermissionDenied` because the presenter account only held Contributor, which has no data actions. A subscription Owner must grant **Foundry User** (formerly *Azure AI User*) or **Azure AI Developer** on the Foundry account; both include the `Microsoft.CognitiveServices/accounts/OpenAI/*` data actions. Assign the role to the **user** (or, when hosted, to the Container App's identity); a grant to the Foundry account's own managed identity does not let anyone call the models. Without the role, every mission reports `modelStatus: MODEL_UNAVAILABLE` and its deterministic decision is unchanged.

## What it does

For each delegated mission (`POST /api/integrations/copilot/mission`):

1. The local MAF workflow evaluates the synthetic incident, and the deterministic gate decides PASS or DENY. This is exactly what happens without Foundry.
2. **Afterwards**, a MAF `ChatClientAgent` ("MerlinExplainer") asks Foundry to explain that decision in Spanish (at most 80 words). It tries the primary deployment first; the fallback runs if the primary errors, times out or returns empty text.
3. The evaluator adds the model evidence and one audit event (`model.explanation` or `model.unavailable`) to the report. It never touches `technicalDecision`, `decisionReason`, `outcome`, `humanApproval` or `cloudWritesEnabled`.

| Guarantee | How |
| --- | --- |
| The model cannot decide or approve | The decision is computed before the model is called; the evaluator only replaces `Foundry` and `Audit`. A test feeds "APPROVED … humanApproval=GRANTED" to a DENY mission and asserts that it stays DENY / BLOCKED / NOT_REQUESTED. |
| No user data reaches the model | The prompt is a fixed allow-list of engine-authored synthetic facts. Actor, correlation ID and tokens are never included, and the contract carries no free text. |
| No keys | Entra-only (`disableLocalAuth=true` on the account), through a bearer-token policy on the OpenAI v1 endpoint. |
| No wrong tenant | The `AzureCli` credential is pinned to the configured `TenantId`; a cached sign-in to another tenant is not used. |
| Bounded | Per-attempt timeout; the mission timeout cancels everything without triggering the fallback. Output is capped at 1000 characters with control characters removed. |
| Honest usage | Tokens come from the model response (`FOUNDRY_RESPONSE_USAGE`), or are null. `costUsd` is always null: cost is never estimated. |
| Fail closed at startup | Startup fails on a bad endpoint shape, a missing tenant for AzureCli, identical primary and fallback deployments, or Foundry enabled without delegation. |

Code: [`src/MerlinOps.Api/FoundryExplainer.cs`](../src/MerlinOps.Api/FoundryExplainer.cs). Tests: [`tests/MerlinOps.Tests/FoundryAdapterTests.cs`](../tests/MerlinOps.Tests/FoundryAdapterTests.cs), which use chat-client doubles with no network access. Packages are pinned: `Microsoft.Agents.AI.OpenAI` 1.28.0 (same version as MAF), `OpenAI` 2.14.0 and `Azure.Identity` 1.21.0.

## Configuration (off by default)

```text
MerlinOps__Foundry__Enabled=true
MerlinOps__Foundry__Endpoint=https://<resource>.openai.azure.com/openai/v1/
MerlinOps__Foundry__TenantId=<designated-tenant-id>      # required with AzureCli
MerlinOps__Foundry__Credential=AzureCli                   # or ManagedIdentity (hosted)
MerlinOps__Foundry__ManagedIdentityClientId=              # optional, user-assigned identity
MerlinOps__Foundry__PrimaryDeployment=gpt-5-mini
MerlinOps__Foundry__FallbackDeployment=gpt-5-nano
MerlinOps__Foundry__AttemptTimeoutSeconds=20
```

Foundry requires `MerlinOps:CopilotDelegation:Enabled`. Keep the real values in local environment variables or Container App settings, never in the repo. Leave `MissionTimeoutSeconds` larger than two attempts.

## Mission view fields (contract 0.3.0)

`modelStatus` (`NOT_CONNECTED` | `LIVE_MODEL_RESPONSE` | `MODEL_UNAVAILABLE`), `model`, `modelFallbackUsed`, `modelExplanation`, `modelInputTokens`, `modelOutputTokens`, `modelAttempts` (e.g. `["gpt-5-mini:HTTP_401", "gpt-5-nano:HTTP_401"]`). The developer endpoint `/api/incident/compare` and the Slidev views are unchanged and keep reporting `NOT_CONNECTED`.

## Local run (2026-12-09)

The API ran locally with delegation and Foundry enabled, using the AzureCli credential pinned to the designated tenant. Missions were posted with a real presenter token.

| Scenario | Decision | Model |
| --- | --- | --- |
| `incident-improvement` | PASS → `AWAITING_HUMAN_REVIEW`, `humanApproval: NOT_REQUESTED` | `MODEL_UNAVAILABLE`: `gpt-5-mini:HTTP_401`, `gpt-5-nano:HTTP_401` |
| `incident-policy-block` | DENY → `BLOCKED` | `MODEL_UNAVAILABLE`: same reasons |

A direct call confirmed the cause: `PermissionDenied — Principal does not have access to API/Operation`. The token was accepted, but the account has no data-plane role.

### With the role (2026-12-09)

The presenter account was granted **Azure AI Developer** on the Foundry account at 10:29 UTC; the first direct call succeeded at 10:53 (about 24 minutes of propagation). The same local setup then returned live answers:

| Scenario | Decision (unchanged) | Model | Tokens in / out | Mission time |
| --- | --- | --- | --- | --- |
| `incident-improvement` | PASS → `AWAITING_HUMAN_REVIEW`, `humanApproval: NOT_REQUESTED` | `LIVE_MODEL_RESPONSE`, `gpt-5-mini:OK`, no fallback | 249 / 223 | 5.4 s |
| `incident-policy-block` | DENY → `BLOCKED` | `LIVE_MODEL_RESPONSE`, `gpt-5-mini:OK`, no fallback | 232 / 161 | 3.9 s |

**Defect found and fixed.** In the PASS mission the model wrote that "the decision is final". That came from the explainer's own instructions ("the decision is final"), and it is wrong for a PASS: a technical PASS is not an approval and waits for human review. The instructions now say that a PASS is not final or approved and only waits for human review (`AWAITING_HUMAN_REVIEW`), and that a DENY blocks the change; a unit test pins those rules.

Re-run with the fixed instructions, three rounds of both scenarios (six missions): every PASS explanation said that PASS is not a final approval and that the change waits for human review; every DENY explanation cited `INCIDENT_RETRY_LIMIT` and `BLOCKED`. All six were `gpt-5-mini:OK` with no fallback. Tokens: 315 in / 221–254 out (PASS) and 298 in / 217–341 out (DENY). Mission time: 3.9–5.2 s, with one outlier of 14.3 s.

The model text is an explanation, not evidence: in one PASS answer the model misspelled the reason code. The authoritative fields are `technicalDecision`, `decisionReason` and `outcome`, which the model cannot change.

## Next

1. ~~An Owner grants **Foundry User** (formerly *Azure AI User*) or **Azure AI Developer** on the Foundry account to the presenters.~~ Done for one presenter on 2026-12-09 (see above); propagation took about 24 minutes.
2. ~~Hosted: give the Container App a managed identity, have an Owner grant that identity the same role, and set `Credential=ManagedIdentity`.~~ Done on 2026-12-09: **Foundry User** on the Foundry account for the app's identity, then a redeploy without `-SkipFoundry`; the role took effect in about 8 minutes ([evidence](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09)). [`tools/deploy-merlinops-api.ps1`](../tools/deploy-merlinops-api.ps1) plans this read-only and applies it only with `-Apply`, after the owner confirms.

## Telemetry

Each explanation runs inside a `merlinops.model.explain` span (source `MerlinOps.Delegation`) with the status, model, attempts, fallback flag, token counts and latency, and increments the `merlinops.model.explanations` counter. The chat client adds OpenTelemetry `gen_ai` spans (source `MerlinOps.Foundry`) with **sensitive data disabled**: prompts and model text are never recorded. Export to Application Insights happens only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set.
