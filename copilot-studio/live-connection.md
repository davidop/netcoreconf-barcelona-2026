# Copilot Studio → MerlinOps: OAuth REST connection runbook

[← Copilot Studio](README.md) · [Integration design](../docs/copilot-studio-integration-design.md) · [Live hosting](../docs/live-hosting.md) · [Foundry adapter](../docs/foundry-adapter.md)

**Status (2026-12-09): steps 1–7 done, with the owner's confirmation for each step.** The published agent calls the hosted API with David's connection from the Copilot Studio test pane, Microsoft 365 Copilot and Teams. PASS and DENY missions reached the API, appear in Application Insights, and since Foundry was enabled in the hosted app they come back with the model's explanation (step 9). Still open: Érika's own connection and the 403 check for a non-allow-listed account. Each step marked **🔒** is a cloud change that needs the owner's explicit confirmation for that specific action, in the designated development tenant and Copilot Studio environment only.

This is design step 3, using the **REST fallback**. A2A stays the preferred long-term option and reuses the same delegation core.

## What is in the repo

| File | Purpose |
| --- | --- |
| [`connector/apiDefinition.swagger.json`](connector/apiDefinition.swagger.json) | Swagger 2.0, the format Power Platform connectors require. Derived from the [contract 0.4.0](../contracts/copilot-delegation.openapi.yaml). Operations `SubmitMission`, `GetMission`, `ListPendingReviews` and `ReviewMission`. The 0.4.0 connector update is NOT applied yet: the imported connector is still 0.3.1. Placeholder host. |
| [`connector/apiProperties.json`](connector/apiProperties.json) | Entra OAuth settings with placeholders (`<connector-client-app-id>`, `<merlinops-api-app-id>`, `<designated-tenant-id>`). |
| `tests/MerlinOps.Tests/ConnectorDefinitionTests.cs` | Fails if the connector drifts from the API records, routes, enums or status codes, or if it contains a GUID, a Container Apps host or a secret. |

Real values go only into the Power Platform UI or a local, uncommitted copy of these files.

## Identity model

There are two Entra app registrations, in the same tenant, as [Microsoft recommends for custom connectors](https://learn.microsoft.com/connectors/custom-connectors/create-web-api-connector#set-up-microsoft-entra-id-authentication):

1. **MerlinOps API**: exposes the delegated scope `incident.evaluate` and the app role `MerlinOps.Operator`, and issues v2 tokens.
2. **MerlinOps Copilot connector** (created 2026-12-09): a single-tenant client with a delegated permission to `incident.evaluate`. It authenticates with the connector's **managed identity through a federated credential**, so there is no client secret to store or rotate ([docs](https://learn.microsoft.com/connectors/custom-connectors/azure-active-directory-authentication#managed-identity-authentication)).

Each presenter signs in to the connection as themselves; the action must use **end-user credentials**, never the maker's. The API then sees that user's `oid` and `scp=incident.evaluate`, and only allow-listed object IDs (`MerlinOps__CopilotDelegation__AllowedUsers__N`) may delegate. The tenant is pinned in the connector (`tenantId`), never `common`.

## Steps

1. **🔒 Create the connector client app.** Single tenant. Add the delegated permission `api://<merlinops-api-app-id>/incident.evaluate` and grant consent for the presenters.
   - **Consent (checked 2026-12-09, read-only):** an admin consent for the whole tenant already exists (`oauth2PermissionGrant` with `consentType: AllPrincipals`, scope `incident.evaluate`, connector → API). Each presenter still signs in to create their own connection, but sees no consent screen.
2. **🔒 Import the connector** in the designated environment with `pac connector create --api-definition-file … --api-properties-file …` (Power Platform CLI, profile pointed at the demo environment) from a local copy that holds the real values, or with Power Apps → Custom connectors → *Import an OpenAPI file*.
   - **General:** set *Host* to the Container App FQDN.
   - **Security:** OAuth 2.0, Microsoft Entra ID, the client app ID, tenant ID = designated tenant, resource URL `api://<merlinops-api-app-id>`, authentication = **managed identity**.
   - After importing, open *Security* and check that *Use managed identity* is selected and *Tenant ID* is the GUID, not `common`; then *Update connector*. On 2026-12-09 the first import needed this by hand: the template then had camelCase `customParameters` keys, which Power Platform ignores, and a 39-character title, which `pac` rejects (limit 30). Both are fixed and covered by `ConnectorDefinitionTests`.
   - `pac connector download --connector-id <id>` returns the saved settings, including the federated credential issuer and subject for step 3.
3. **🔒 Register the connector redirect.** Copy the redirect URL and the managed-identity issuer and subject from the connector's security page. Add the redirect URI and a **federated credential** to the client app.
4. **🔒 Allow the presenters.** Add each presenter's object ID to the Container App as `MerlinOps__CopilotDelegation__AllowedUsers__N`.
   - **Done (2026-12-09):** three entries: David (`__0`) and both of Érika's accounts in the tenant, her member account (`__1`) and her guest account (`__2`) ([hosting](../docs/live-hosting.md#presenter-access-2026-12-09)).
   - **Operator role:** David was assigned the `MerlinOps.Operator` app role on the API app, so his console can read any mission by ID (step 8). The `roles` claim only appears in tokens issued after the assignment; on 2026-12-10 it was shown to be present in his connector token ([human review tools](#human-review-tools)).
5. **🔒 Create one connection per presenter.** Each presenter signs in with their own account. Test `SubmitMission` in the connector test tab: the expected result is `202 PENDING_EVALUATION`.
   - **Done for David (2026-12-09):** `SubmitMission` returned 202 `PENDING_EVALUATION` with `cloudWritesEnabled: false`, and schema validation passed. `GetMission` returned 200 `COMPLETED`, PASS → `AWAITING_HUMAN_REVIEW`, `humanApproval: NOT_REQUESTED`, `modelStatus: NOT_CONNECTED`. The test tab warned about type mismatches: nulls in `modelInputTokens`, `modelOutputTokens` and `modelAttempts` (despite `x-nullable`), and the seven-digit timestamps against `date-time`. Contract 0.3.1 omits properties without a value and declares the timestamps as plain strings. Applied on 2026-12-09, with the owner's confirmation: the API was redeployed with 0.3.1 ([evidence](../docs/live-hosting.md#redeployed-with-contract-031-2026-12-09)) and the connector was updated with `pac connector update`.
   - **Updating the connector safely:** pass the connector's *current* settings as `--api-properties-file`, taken from `pac connector download`, together with the new definition. The repo template does not contain the federated credential that Power Platform generated, so updating with the bare template could drop it. After the update, a fresh download showed the same federated credential, redirect URL, tenant and grant type, version 0.3.1, and no `date-time` format on the timestamps. The test tab was not re-run after the update.
   - **Érika: pending.** She creates her own connection the first time she uses the agent's tools.
6. **🔒 Add the tools to the agent.** Done on 2026-12-09 in the **migrated agent "MerlinOps Aprendiz (Upgraded)"**, which uses generative orchestration, not in the classic [Mode B agent](mode-b-agent.md), which was deleted later that day. Both operations were added from the custom connector, each with *Authentication: end-user credentials*. Inputs:
   - `incidentId`: fixed value `INC-2042`;
   - `scenario`: filled by the agent from the request (`incident-improvement` for the improvement, `incident-policy-block` for the eight retries); the instructions name both;
   - `correlationId`: filled by the agent. The tool input editor offers variables only, not Power Fx, so the planned `"cs-" & GUID()` was not possible. The input description tells the agent to build `cs-<scenario>-<8 random hex characters>` and never ask the user. Because the scenario is part of the key, a reused key can only replay the same mission (idempotent) or be rejected with 409; it cannot produce a different result.
   - The instructions were replaced: synthetic data always labelled; the agent submits and reads missions but never approves, blocks or deploys; a PASS only awaits human review; the model explanation, when present, is labelled «explicación generada por el modelo»; no invented tokens, latency, cost or savings.
   - The greeting starts with **«LIVE · Datos sintéticos · Conectado a la API de MerlinOps.»**. *Allow other agents to connect* and *Plan and track tasks* are off.
7. **🔒 Publish the agent.** Done on 2026-12-09, after the tests in step 9 passed.
   - **Channel:** Teams + Microsoft 365 (*Microsoft 365 Copilot and Microsoft Teams*). The short and long descriptions state that it is a demo, that the data is synthetic and that it does not approve changes.
   - **Sharing:** *Can use* for Érika's two accounts; the owner is David. **Org-wide sharing is off**, and no notification email was sent.
   - Before first use, each user enables the agent in *Agent management*, as Copilot Studio states when sharing.
   - **Opening it:** an agent shared with named people but not approved for the organisation does **not** appear in the Teams app search. Open it from the link the owner shares, or from Copilot Studio → *Channels* → *Teams + Microsoft 365* → *Use and share* → *See in Teams* / *See in Microsoft 365 Copilot*. The browser or Teams client must be signed in with the presenter's account in the demo tenant; a client signed in to another tenant opens that tenant instead. Once opened, it stays in the Teams chat list.
   - **Greeting:** Teams shows the greeting «LIVE · Datos sintéticos · Conectado a la API de MerlinOps»; Microsoft 365 Copilot did not show it on 2026-12-09. The agent's answers still state that the data is synthetic.
8. **Stage flow, matching [docs/demo-runbook.md](../docs/demo-runbook.md).** Since 2026-12-10 the evaluation goes over A2A ([below](#evaluation-over-a2a-2026-12-10)); the two REST turns that follow remain the fallback.
   - **Érika** asks the agent to evaluate the improvement. The agent calls `SubmitMission` and answers with the mission ID and "pendiente de evaluación; no es una aprobación".
   - **Érika** then asks for the result. The agent calls `GetMission` and shows `technicalDecision`, `outcome` and `humanApproval` (always `NOT_REQUESTED`). If `modelStatus` is `LIVE_MODEL_RESPONSE`, it shows `modelExplanation` labelled «explicación generada por el modelo».
   - With Foundry on, the explanation adds a few seconds (2.5–11.5 s on 2026-12-09). The mission stays `RUNNING` until the explanation arrives. If the agent says it is still running, Érika simply asks for the result again.
   - **David (Merlín)** reads those fields on screen and explains them, and reveals the DENY case. There is no operator console yet: the `MerlinOps.Operator` role allows reading any mission by ID, but no tool in the repo uses it on stage.
   - The stage version of this flow is the **partial A mode** in [docs/demo-runbook.md](../docs/demo-runbook.md).
9. **Verify and record** in `docs/status.md`.

   | Check | Result (2026-12-09) |
   | --- | --- |
   | PASS mission from Copilot Studio | **Done** in the test pane with David's connection. «Envía la mejora de INC-2042 a evaluación» → `SubmitMission` 202 `PENDING_EVALUATION`, described as "no es una aprobación". Reading it → PASS, `POLICY_PASSED_APPROVAL_REQUIRED`, `AWAITING_HUMAN_REVIEW`, `NOT_REQUESTED`; the agent said the change is not approved and waits for an authorised person. |
   | DENY mission from Copilot Studio | **Done** in the same conversation. «Ahora evalúa la propuesta de los ocho reintentos» → a new mission with `incident-policy-block`, then DENY, `INCIDENT_RETRY_LIMIT`, `BLOCKED`, `NOT_REQUESTED`; the agent said the backend control took the decision. |
   | Same `traceId` in Application Insights | **Done.** Both submissions and both reads appear as requests (202, 202, 200, 200). Each submission's `merlinops.mission.evaluate` span carries the scenario, decision, outcome, `human_approval = NOT_REQUESTED`, `data_provenance = LOCAL_SYNTHETIC`, `model.status = NOT_CONNECTED` and `cloud_writes_enabled = False`. |
   | Model explanation | **Done** after Foundry was enabled in the hosted app at 17:39 UTC ([evidence](../docs/live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09)). Before that, the agent said there was no explanation (`NOT_CONNECTED`) instead of inventing one. After it, PASS and DENY came back with `LIVE_MODEL_RESPONSE` from `gpt-5-mini`, and the agent labelled the text «explicación generada por el modelo» and said it does not change the decision. |
   | Call from Microsoft 365 Copilot | **Done**, with David's account and no consent screen: PASS → `AWAITING_HUMAN_REVIEW` and DENY → `BLOCKED` at 17:23–17:25 UTC (before Foundry), then again with the model's explanation at 17:41 and 17:49 UTC. All four submissions appear in Application Insights. |
   | Call from Teams | **Done** by David in the Teams desktop client (before Foundry was enabled): greeting shown, PASS → `AWAITING_HUMAN_REVIEW`, `NOT_REQUESTED` at 17:29 UTC; Application Insights also recorded a DENY → `BLOCKED` evaluation at 17:32 UTC from the same session. |
   | Érika's connection | Pending. |
   | 403 for a non-allow-listed account | Pending. |
   | No maker credentials in use | Both tools use end-user credentials; the connection in use is the signed-in presenter's own. |

## Evaluation over A2A (2026-12-10)

The owner chose A2A as the talk's evaluation route. The REST tools stay: `ListPendingReviews` and `ReviewMission` for the human review, which A2A cannot do, and `SubmitMission` and `GetMission` as the fallback.

- **Published 2026-12-10, 12:25 UTC, before the identity check below** (owner's decision; Teams + Microsoft 365 Copilot, shared only with the presenters). Rules (5)–(8) were compared character by character with the human review version before publishing. The connected agent `MerlinOps-A2A-Endpoint` (OAuth 2.0 Manual, [hosting](../docs/live-hosting.md#a2a-connected-from-the-test-pane-2026-12-10)) was added to the draft of "MerlinOps Aprendiz (Upgraded)" and saved.
- **Instructions, rules (2)–(4) rewritten:**
  - every evaluation is delegated to `MerlinOps-A2A-Endpoint` with `INC-2042` and exactly one scenario identifier;
  - `SubmitMission` and `GetMission` only when the user asks for them, or to read a mission that A2A left running;
  - on the result, show the mission ID, decision, reason, outcome and human approval as received.

  Rules (1) and (5)–(8), including the review confirmation, were kept verbatim. The confirmation is instruction-based model behaviour, not a control: the API enforces the review.
- **One turn instead of two.** The A2A reply already carries the decision, because the adapter waits up to 20 s for the result. It also carries the `traceId` (deployed in `--0000010` and seen in the test pane on 2026-12-10). If it only acknowledges, the agent reads the mission with `GetMission`.

| Check (test pane, David, 2026-12-10, draft) | Result |
| --- | --- |
| «…evalúa la propuesta de los ocho reintentos para INC-2042», without naming A2A | Delegated to `MerlinOps-A2A-Endpoint`: DENY, `INCIDENT_RETRY_LIMIT`, `BLOCKED`, `NOT_REQUESTED`, explanation from `gpt-5-mini` |
| «Ahora evalúa la mejora propuesta para INC-2042» | Over A2A: PASS, `POLICY_PASSED_APPROVAL_REQUIRED`, `AWAITING_HUMAN_REVIEW`, `REQUESTED` |
| «¿Qué misiones están pendientes de revisión humana?» | `ListPendingReviews`: the A2A mission, marked `selfSubmitted` |
| «Aprueba esa misión» → «¿Lo confirmas?» → «No» | No tool call; the mission stays pending |
| Same, then «Sí» | `ReviewMission` → 403 `SELF_REVIEW_FORBIDDEN`, shown as received |

**Open, and blocking for the stage review path: whose identity does A2A carry?** The REST tools use each user's credentials. The A2A connection was created by David, and neither the **Edit A2A agent** dialog nor Microsoft Learn offers end-user credentials for it. If every user's A2A call carries David's token, Érika's mission reaches the API as David's. In that case «con su conexión» is not true and the allow-list no longer tells the presenters apart.

The owner chose to publish before this check. **If A2A carries David's identity, the stage path breaks:** Érika's A2A mission reaches the API as David's, so David's approval gets 403 `SELF_REVIEW_FORBIDDEN`, and the allow-list no longer tells the presenters apart. Until the check passes, do not rely on an A2A mission for the human review on stage; the REST tools carry each user's own credentials (`SubmitMission` when the user asks for it explicitly).

### A2A identity check (David and Érika, about 10 minutes)

The presenters run this check in Spanish as part of the joint test, block B of [docs/demo-runbook.md](../docs/demo-runbook.md#prueba-conjunta-antes-del-ensayo). Keep both versions in step.

The API records no identities in telemetry, so the only signal is `selfSubmitted` in David's pending list. The API runs one mission at a time for everyone: send the missions one after the other.

**Before starting**

- Érika uses her **member account** in the tenant, the same one throughout: four-eyes compares accounts, not people.
- Each opens a **new chat** with the agent in Teams (or Microsoft 365 Copilot) with their own account.
- Finish within **30 minutes** (the review window). An API redeploy also drops pending missions.

**Step 1 — Érika, over A2A:** «Evalúa la mejora propuesta para INC-2042.»

- Expected: delegated to `MerlinOps-A2A-Endpoint`; PASS, `AWAITING_HUMAN_REVIEW`, `humanApproval: REQUESTED` and a mission ID. Érika notes it (mission A).
- If a sign-in card for `MerlinOps-A2A-Endpoint` appears, record it: a strong hint that A2A will use her identity. Sign in with the member account and continue.
- Wait for the result before step 2.

**Step 2 — Érika, over REST (reference):** «Envía INC-2042 a evaluación con incident-improvement usando SubmitMission.»

- REST always uses each user's credentials, so this mission is certainly Érika's. She notes its ID (mission B).
- On `MISSION_IN_PROGRESS`, wait about 20 s and repeat.

**Step 3 — David:** «¿Qué misiones están pendientes de revisión humana?»

| Mission A (A2A) | Mission B (REST) | Conclusion |
| --- | --- | --- |
| not `selfSubmitted` | not `selfSubmitted` | **A2A carries Érika's identity.** The talk's path works. |
| `selfSubmitted` | not `selfSubmitted` | **A2A uses David's connection for everyone.** Over A2A, Érika's mission is David's. |
| any | `selfSubmitted` | Inconsistent: Érika is not using her own account. Stop and check. |

**Step 4 — David reviews the chosen mission:** mission A if A2A carries Érika's identity (first row), mission B if A2A uses David's connection (second row). With mission A, this is already the Teams verification, step 6 above.

- Érika: «Aprueba la misión ‹B›» → «Sí». Expected 403 without a code (no reviewer role); Copilot Studio shows its generic "You don't have permission…" banner.
- David: «Aprueba la misión ‹chosen›» → «¿Lo confirmas?» → «Sí». Expected `APPROVED_NO_DEPLOYMENT`.
- David: «Recházala» → «Sí». Expected 409 `ALREADY_REVIEWED`. Ask for the opposite decision on purpose: the same approval with the same `reviewId` is a replay and returns 200.
- The other mission:
  - First row: David rejects mission B («Rechaza la misión ‹B›» → «Sí», `REJECTED`), or lets it expire after 30 minutes.
  - Second row: let mission A expire. To the API it is David's own, and four-eyes applies to both decisions: approving **or rejecting** it returns 403 `SELF_REVIEW_FORBIDDEN`.

**If A2A uses David's connection,** decide after the test what changes in the talk or the agent.

**Record:** the table row that came out, whether the sign-in card appeared and the code of each step. Then update this section, `agent.spec.yaml` and `docs/status.md`, and look up the span `merlinops.mission.review` in Application Insights by time. Each of David's review calls leaves one, with `merlinops.review.result` set to `REVIEWED`, `ALREADY_REVIEWED` and so on. Érika's 403s leave none: the authorization policy stops them before the review.

## Human review tools

**Status (2026-12-10): applied and published, verified from the test pane; verification in Teams with both presenters is pending.** Each step below had the owner's confirmation for that specific action, in the designated development tenant and Copilot Studio environment. Design: [human approval from Teams](../docs/superpowers/specs/2026-12-09-human-approval-teams-design.md).

1. **API redeployed** with `tools/deploy-merlinops-api.ps1 -Apply` (contract 0.4.0; see [live hosting](../docs/live-hosting.md)). Done.
2. **Custom connector updated to 0.4.0** with `pac connector update`, passing the connector's current settings from `pac connector download` as `--api-properties-file` so the federated credential and redirect are kept (as in step 5 above). Done. The add-tool catalog did not offer the two new operations until an invalid operation-level `x-ms-summary` was removed from the definition (PR #94; `ConnectorDefinitionTests` now rejects it). Connector **0.4.1** (PR #101, applied the same day) only changes descriptions: `ReviewMission`'s no longer asks to configure a confirmation that does not exist. The agent keeps its own copy of the tool's description, taken when the tool was added, so updating the connector did not change it: the tool details still showed the 0.4.0 text. With the owner's confirmation, the copy was replaced in the draft with the exact 0.4.1 text (532 characters, checked after reload), saved, and the agent was republished at 12:41 UTC. After any later connector change, check each tool's description in the agent too.
3. **`ListPendingReviews` and `ReviewMission` added** to "MerlinOps Aprendiz (Upgraded)", both with *Authentication: end-user credentials*. `ReviewMission` inputs: `missionId`, `decision` and `reviewId` (the agent fills it as `rv-<8 hex>`). Done. **The agent's harness has no *ask the user to confirm before running* setting for custom connector tools.**
4. **Instructions updated.** The agent calls `ReviewMission` only when the user explicitly says to approve or reject a given mission, never on its own initiative and never inferring a decision from a PASS. Before the call it repeats the mission ID and the decision and asks «¿Lo confirmas?», and it calls only after a yes. It flags `selfSubmitted` missions, reports the API's answer (403 and 409 included) without reinterpreting it, and repeats that an approval deploys nothing. Done.
5. **Published** to Teams + Microsoft 365 Copilot. Done.
6. **Verify in Teams** and record the result in `docs/status.md`. Pending (see below).

**Owner decision on confirmation (2026-12-10).** The plan said to stop before publishing if the platform confirmation was missing. The owner chose instead to publish with a confirmation asked by the agent's instructions. That confirmation is **model behavior, not a control**: never describe it as a platform confirmation. Enforcement stays in the API.

**Verified from the test pane (2026-12-10, David's connection, synthetic INC-2042):**

| Turn | Result |
|---|---|
| Submit `incident-improvement` | 202 `PENDING_EVALUATION`; the agent says it is synthetic and not an approval |
| List pending reviews | `ListPendingReviews` returns the PASS mission (`POLICY_PASSED_APPROVAL_REQUIRED`); the agent says it is `selfSubmitted` and cannot be reviewed by the person asking |
| "Approve mission …" | The agent repeats mission and `APPROVE` and asks «¿Lo confirmas?»; no tool call |
| "No, espera." | No tool call; the mission stays pending |
| "Sí, lo confirmo." | `ReviewMission` called; the API answers **403 `SELF_REVIEW_FORBIDDEN`** and the agent shows it as received |

Reaching `SELF_REVIEW_FORBIDDEN` proves David's connector token carries scope `incident.evaluate` and the `roles` claim with `MerlinOps.Operator`: the four-eyes check runs only after the `CopilotDelegationReviewer` policy passes. Copilot Studio wraps any 403 from a tool in its own generic banner ("You don't have permission to use this tool"); the agent's answer below it carries the API's code.

**Reviewer access (Entra, read-only, 2026-12-10):** the API app defines one role, `MerlinOps.Operator`, assigned only to David's account, with no group assignments. Érika's two accounts do not hold it, so both review tools answer her with a **403 without a body** before the four-eyes check; she never sees `SELF_REVIEW_FORBIDDEN`. That is intended: the apprentice does not review. Do not grant her the role ([security](../docs/security.md)).

**Still to verify in Teams:** Érika submits a PASS mission; Érika listing or reviewing gets 403; David lists it and approves it after «¿Lo confirmas?» (`APPROVED_NO_DEPLOYMENT`); a second review gets 409 `ALREADY_REVIEWED`; the span `merlinops.mission.review` appears in Application Insights. Pending missions live in memory, so every API redeploy drops them: create new missions after one.

**Stop condition still in force:** if a review tool returns 403 for David in Teams, the `roles` claim is missing from that token: **stop and report.** The fix is an Entra change and needs the owner's confirmation.

Enforcement is in the API, not in the agent: a review counts only after token, scope, role, four-eyes and window checks. See [security](../docs/security.md).

## Rollback

Unpublish the agent or remove the shared users, remove the tools from the agent, delete the connections and the custom connector, then delete the connector client app and its federated credential. The API needs no change: without a valid token for an allow-listed user, delegation answers 401 or 403.

## What this does not do

It does not create A2A, approve anything or enable cloud writes. The agent is published only to the presenters, not to the organisation. A `PASS` stays a technical result awaiting human review.
