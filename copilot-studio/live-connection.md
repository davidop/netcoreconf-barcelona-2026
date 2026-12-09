# Copilot Studio → MerlinOps: OAuth REST connection runbook (prepared, not executed)

[← Copilot Studio](README.md) · [Integration design](../docs/copilot-studio-integration-design.md) · [Live hosting](../docs/live-hosting.md) · [Foundry adapter](../docs/foundry-adapter.md)

**Status (2026-12-09): steps 1–3 and David's connection (step 5) done, with the owner's confirmation for each step; Érika's access, her connection and the agent tools are not done yet.** Each step marked **🔒** is a cloud change that needs the owner's explicit confirmation for that specific action, in the designated development tenant and Copilot Studio environment only.

This is design step 3, using the **REST fallback**: it is already verified against the hosted API with a real Entra token. A2A stays the preferred long-term option and reuses the same delegation core.

## What is in the repo

| File | Purpose |
| --- | --- |
| [`connector/apiDefinition.swagger.json`](connector/apiDefinition.swagger.json) | Swagger 2.0, the format Power Platform connectors require. Derived from the [contract 0.3.0](../contracts/copilot-delegation.openapi.yaml). Operations `SubmitMission` and `GetMission`. Placeholder host. |
| [`connector/apiProperties.json`](connector/apiProperties.json) | Entra OAuth settings with placeholders (`<connector-client-app-id>`, `<merlinops-api-app-id>`, `<designated-tenant-id>`). |
| `tests/MerlinOps.Tests/ConnectorDefinitionTests.cs` | Fails if the connector drifts from the API records, routes, enums or status codes, or if it contains a GUID, a Container Apps host or a secret. |

Real values go only into the Power Platform UI or a local, uncommitted copy of these files.

## Identity model

There are two Entra app registrations, in the same tenant, as [Microsoft recommends for custom connectors](https://learn.microsoft.com/connectors/custom-connectors/create-web-api-connector#set-up-microsoft-entra-id-authentication):

1. **MerlinOps API** (exists): exposes the delegated scope `incident.evaluate` and the app role `MerlinOps.Operator`, and issues v2 tokens.
2. **MerlinOps Copilot connector** (to create 🔒): a single-tenant client with a delegated permission to `incident.evaluate`. It authenticates with the connector's **managed identity through a federated credential**, so there is no client secret to store or rotate ([docs](https://learn.microsoft.com/connectors/custom-connectors/azure-active-directory-authentication#managed-identity-authentication)).

Each presenter signs in to the connection as themselves; the action must use **end-user credentials**, never the maker's. The API then sees that user's `oid` and `scp=incident.evaluate`, and only allow-listed object IDs (`MerlinOps__CopilotDelegation__AllowedUsers__N`) may delegate. The tenant is pinned in the connector (`tenantId`), never `common`.

## Steps

1. **🔒 Create the connector client app.** Single tenant. Add the delegated permission `api://<merlinops-api-app-id>/incident.evaluate` and grant consent for the presenters.
2. **🔒 Import the connector** in the designated environment with `pac connector create --api-definition-file … --api-properties-file …` (Power Platform CLI, profile pointed at the demo environment) from a local copy that holds the real values, or with Power Apps → Custom connectors → *Import an OpenAPI file*.
   - **General:** set *Host* to the Container App FQDN.
   - **Security:** OAuth 2.0, Microsoft Entra ID, the client app ID, tenant ID = designated tenant, resource URL `api://<merlinops-api-app-id>`, authentication = **managed identity**.
   - After importing, open *Security* and check that *Use managed identity* is selected and *Tenant ID* is the GUID, not `common`; then *Update connector*. On 2026-12-09 the first import needed this by hand: the template then had camelCase `customParameters` keys, which Power Platform ignores, and a 39-character title, which `pac` rejects (limit 30). Both are fixed and covered by `ConnectorDefinitionTests`.
   - `pac connector download --connector-id <id>` returns the saved settings, including the federated credential issuer and subject for step 3.
3. **🔒 Register the connector redirect.** Copy the redirect URL and the managed-identity issuer and subject from the connector's security page. Add the redirect URI and a **federated credential** to the client app.
4. **🔒 Allow Érika.** Add her object ID to the Container App as `MerlinOps__CopilotDelegation__AllowedUsers__1`. David is `__0`.
5. **🔒 Create one connection per presenter.** Each presenter signs in with their own account. Test `SubmitMission` in the connector test tab: the expected result is `202 PENDING_EVALUATION`.
   - **Done for David (2026-12-09):** `SubmitMission` returned 202 `PENDING_EVALUATION` with `cloudWritesEnabled: false`, and schema validation passed. `GetMission` returned 200 `COMPLETED`, PASS → `AWAITING_HUMAN_REVIEW`, `humanApproval: NOT_REQUESTED`, `modelStatus: NOT_CONNECTED`. The test tab warned about type mismatches: nulls in `modelInputTokens`, `modelOutputTokens` and `modelAttempts` (despite `x-nullable`), and the seven-digit timestamps against `date-time`. Contract 0.3.1 omits properties without a value and declares the timestamps as plain strings. Applied on 2026-12-09, with the owner's confirmation: the API was redeployed with 0.3.1 ([evidence](../docs/live-hosting.md#redeployed-with-contract-031-2026-12-09)) and the connector was updated with `pac connector update`.
   - **Updating the connector safely:** pass the connector's *current* settings as `--api-properties-file`, taken from `pac connector download`, together with the new definition. The repo template does not contain the federated credential that Power Platform generated, so updating with the bare template could drop it. After the update, a fresh download showed the same federated credential, redirect URL, tenant and grant type, version 0.3.1, and no `date-time` format on the timestamps. The test tab was not re-run after the update.
6. **🔒 Add the tools to the agent.** Use the classic Mode B agent, which is unpublished but ready, unless the migrated agent's three blocking gates are resolved first. Add both operations as tools, with *Authentication: end-user credentials*. Inputs:
   - `incidentId`: fixed `INC-2042`;
   - `scenario`: from the topic choice (`incident-improvement` or `incident-policy-block` on stage);
   - `correlationId`: Power Fx `"cs-" & GUID()`, which is 39 characters. Do not use the conversation ID: channel conversation IDs can exceed the 80-character limit.
7. **Stage flow, matching [docs/demo-runbook.md](../docs/demo-runbook.md).**
   - **Érika** asks the agent to evaluate the improvement. The agent calls `SubmitMission` and answers with the mission ID and "pendiente de evaluación; no es una aprobación".
   - **Érika** then asks for the result. The agent calls `GetMission` and shows `technicalDecision`, `outcome` and `humanApproval` (always `NOT_REQUESTED`). If `modelStatus` is `LIVE_MODEL_RESPONSE`, it shows `modelExplanation` labelled «explicación generada por el modelo».
   - **David (Merlín)** reads the same mission by ID on his console, with the operator role, and reveals the DENY case.
8. **Verify and record** in `docs/status.md`:
   - a PASS mission and a DENY mission from Copilot Studio;
   - the same `traceId` in Application Insights;
   - a 403 for a non-allow-listed account;
   - no maker credentials in use.

## Rollback

Remove the tools from the agent, delete the connections and the custom connector, then delete the connector client app and its federated credential. The API needs no change: without a valid token for an allow-listed user, delegation answers 401 or 403.

## What this does not do

It does not publish the agent, create A2A, approve anything or enable cloud writes. A `PASS` stays a technical result awaiting human review.
