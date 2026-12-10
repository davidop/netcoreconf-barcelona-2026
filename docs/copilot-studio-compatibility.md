# Copilot Studio ↔ MerlinOps compatibility matrix

[← Copilot Studio integration design](copilot-studio-integration-design.md) · [Connector runbook](../copilot-studio/live-connection.md) · [Live hosting](live-hosting.md) · [Threat model](threat-model.md) · issue #3

What this repository has **verified** against each way of connecting Copilot Studio and MerlinOps, and what Microsoft **documents** but nobody has tested here. Microsoft facts come from Microsoft Learn, retrieved on **2026-12-10**. Most pages carry no date, so preview and GA labels are as read that day. Evidence for verified rows is in this repository. A row is VERIFIED only when a call ran end to end in the owner's development environment and the result is recorded.

## Naming: "GitHub Copilot harness"

Issue #3 and [decision 50](decisions.md) talk about a "GitHub Copilot harness". Microsoft Learn now names Copilot Studio's runtimes the **standard harness**, the **Microsoft Copilot harness** and the **Customer Conversation harness** ([harnesses overview](https://learn.microsoft.com/microsoft-copilot-studio/harnesses-overview)). Learn still uses the old name in several places:

- the anchor `#comparison-of-features-standard-vs-github-copilot-harnesses` on the [feature comparison](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/overview);
- the cost-management article path `manage-usage-github-copilot-harness`;
- the "GH agents only" notes for Skills and Memory in that comparison.

So "GitHub Copilot harness" is read here as the **former name of the Microsoft Copilot harness**. That is an inference from those leftovers; Learn does not state the rename. It has nothing to do with GitHub Copilot, the coding assistant, which no row below uses.

## The demo agent runs on the Microsoft Copilot harness

Checked read-only on **2026-12-10** with the Copilot Studio MCP, signed in to the owner-designated tenant and the demo sandbox environment (IDs not recorded here). The MCP returns no explicit harness field, but four signals agree:

1. `manage_agents list` returns "MerlinOps Aprendiz (Upgraded)"; `list_classic`, which the MCP describes as "classic (standard harness) agents", returns none.
2. Its summary can be read, and the MCP states that classic-agent definition reads are unsupported. The same MCP still calls the new runtime the "GitHub Copilot harness".
3. The summary shows `topicCount: 0`; the Microsoft Copilot harness replaces topics with hooks.
4. The summary exposes the `agentMemory` setting (off). Memory exists only on the Microsoft Copilot harness ("GH agents only").

It also fits how the agent was made: an upgraded copy of the classic agent, which is what "Upgrade agents to the Microsoft Copilot harness (preview)" produces. Consequences for the rows below: **row 4 is not supported for this agent**, row 2 follows the new-experience page (`agent-card.json`), and manual authentication (row 8) is not available to it.

## Matrix

Status values: **VERIFIED** (end to end, evidence linked), **BUILT, NOT CONNECTED** (code exists, no Copilot Studio call), **DOCUMENTED, UNTESTED** (Microsoft says it works; nothing here), **NOT SUPPORTED** (Microsoft says no), **OUT OF SCOPE**.

| # | Path | Direction | Standard harness (Learn) | Microsoft Copilot harness (Learn) | MerlinOps status | Evidence / version | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | **Custom connector (REST tool), Entra OAuth, end-user credentials** | Copilot Studio → MerlinOps API | Supported (Tools → Connectors) | Supported (Tools → Connectors) | **VERIFIED** with David's connection from the test pane, Microsoft 365 Copilot and Teams; PASS and DENY | Connector Swagger 2.0, contract **0.3.1** (`copilot-studio/connector/`, `contracts/copilot-delegation.openapi.yaml`); `ConnectorDefinitionTests` (9 tests); [runbook](../copilot-studio/live-connection.md); [hosting](live-hosting.md) | The path the talk uses. Érika's own connection and the 403 check are still pending ([status](status.md)). The demo agent runs on the Microsoft Copilot harness; Learn supports connectors on both. |
| 2 | **A2A connected agent** (Copilot Studio calls a remote A2A agent) | Copilot Studio → MerlinOps | Supported. Classic page: enter the **endpoint URL**; card expected at `/.well-known/agent.json`; auth None, API key or OAuth 2.0 ([classic](https://learn.microsoft.com/microsoft-copilot-studio/add-agent-agent-to-agent)) | Supported. Enter the **agent card URL**, typically `/.well-known/agent-card.json`; auth None, API key or OAuth 2.0; a per-connector redirect URI must be registered first ([new experience](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/add-agent-to-agent)) | **DEPLOYED, NOT CONNECTED (2026-12-10).** `CopilotA2A.cs` serves the card and a JSON-RPC endpoint under `/api/integrations/copilot/a2a`; tested with a client double (`CopilotA2ATests`). On in the hosted app since revision `--0000008`: card 200, anonymous call 401 ([hosting](live-hosting.md#review-routes-and-a2a-enabled-in-the-hosted-app-2026-12-10)). No Copilot Studio client has called it | Preferred route in the [design](copilot-studio-integration-design.md) and `preferred: A2A_AUTHENTICATED_AND_VALIDATED` in `copilot-studio/agent.spec.yaml`. MAF A2A hosting packages are prerelease ([opportunities](feature-opportunities-2026-12.md)) | Serve both card paths. Learn says the payload carries the **full chat history**, not just the last message: review privacy and logging before enabling. Uses custom connector infrastructure, so DLP applies. |
| 3 | **M365 Agents SDK agent as a connected agent** | Copilot Studio → SDK agent | Supported | Supported | **OUT OF SCOPE.** MerlinOps is a MAF service, not an Agents SDK agent | [feature comparison](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/overview) | Would add a second agent host for no gain over rows 1–2. |
| 4 | **M365 Agents SDK Copilot Studio client** (`CopilotClient`, .NET/JS/Python) | App → Copilot Studio agent | Supported | **Not yet officially supported**: "you can only use the Copilot Studio client library with Copilot Studio agents created by using the standard harness" ([integrate with Copilot Studio](https://learn.microsoft.com/microsoft-365/agents-sdk/integrate-with-mcs)) | **NOT SUPPORTED for the demo agent**, which runs on the Microsoft Copilot harness (checked 2026-12-10). Not built | [harness check](#the-demo-agent-runs-on-the-microsoft-copilot-harness) | This is the compatibility question in issue #3: with today's documentation, the answer for "GitHub Copilot harness" agents is no. A test would only make sense against a standard-harness agent, which the demo no longer has. |
| 5 | **MCP server as a tool** | Copilot Studio → MCP server | Supported | Supported | **OUT OF SCOPE.** MerlinOps exposes no MCP server | [MCP in Copilot Studio](https://learn.microsoft.com/microsoft-copilot-studio/mcp-add-existing-server-to-agent) | Rows 1–2 already cover the boundary. |
| 6 | **Publish the agent as an A2A or MCP server** (channels) | Clients → Copilot Studio agent | — | **Preview**, early release cycle environments only; Entra on behalf of the signed-in user ([channels](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/publication-channels-mcp-agent-to-agent)) | **OUT OF SCOPE** | — | Exposes the agent outward; it does not let the agent call MerlinOps. Not to be confused with row 2. |
| 7 | **Channels: Microsoft 365 Copilot and Teams** | Users → agent | Supported | Supported | **VERIFIED** (David's account, PASS and DENY, with the `gpt-5-mini` explanation) | [status](status.md), [hosting](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09) | Teams search does not find the agent because it is shared only with the presenters; Microsoft 365 Copilot does not show the greeting. |
| 8 | **Agent authentication: manual / custom** | Users → agent | Supported | **Not supported** (Entra ID and none only) | Not used (the agent uses Entra) | [feature comparison](https://learn.microsoft.com/microsoft-copilot-studio/agents-experience/overview) | Relevant only if the agent is ever moved between harnesses. |

## What "compatibility" does and does not mean here

- Row 1 proves that a published Copilot Studio agent can delegate a mission to the MerlinOps API with each presenter's identity. It does **not** prove A2A, the Agents SDK client or any harness-specific feature.
- No row makes Copilot Studio an approver. The API decides with its deterministic policy. Since #77 a PASS asks for a verified human review (`humanApproval: REQUESTED`) that only the review route can record, with the operator role and no self-review; chat text, over REST or A2A, never approves ([threat model](threat-model.md), E1).
- Every change in Copilot Studio, Entra or Azure that a row needs (a new connection, an A2A connector, a client app registration, a redirect URI) needs the owner's confirmation for that action ([AGENTS.md](../AGENTS.md)).

## Open questions

1. ~~Which harness does "MerlinOps Aprendiz (Upgraded)" run on?~~ **Answered on 2026-12-10:** the Microsoft Copilot harness (see [above](#the-demo-agent-runs-on-the-microsoft-copilot-harness)).
2. Does the Copilot Studio custom connector accept OpenAPI 3.1, or must the contract stay on 3.0.3 / Swagger 2.0? Untested; the repo ships Swagger 2.0.
3. For row 2: which card path does the wizard in the demo environment actually request? Untested.

## A2A adapter built locally (2026-12-10)

[`src/MerlinOps.Api/CopilotA2A.cs`](../src/MerlinOps.Api/CopilotA2A.cs) maps the A2A JSON-RPC binding onto the same delegation core as the REST route. Deployed on 2026-12-10 and not connected yet ([hosting](live-hosting.md#review-routes-and-a2a-enabled-in-the-hosted-app-2026-12-10)).

- **Protocol.** Learn shows Copilot Studio sending `message/send` (A2A 0.3) on the [classic page](https://learn.microsoft.com/microsoft-copilot-studio/add-agent-agent-to-agent#step-5-inspect-the-a2a-payload-and-metadata) and does not say which version the Microsoft Copilot harness client uses. The adapter answers both `message/send` (0.3) and `SendMessage` (1.0), and the card carries the 0.3 fields (`url`, `preferredTransport`, `protocolVersion`) and the 1.0 `supportedInterfaces`. It is hand-written on ASP.NET Core rather than the prerelease Agent Framework hosting packages, which speak only 1.0 and return only messages.
- **Paths.** Everything sits under `/api/integrations/copilot/a2a`, so the `DelegationOnly` public surface needs no new exception. The new-experience wizard takes the card URL (`…/a2a/.well-known/agent-card.json`); the classic page appends `/.well-known/agent.json` to the endpoint, which is also served.
- **Same gates as REST.** Entra bearer token, scope `incident.evaluate` and the `oid` allow-list (`CopilotDelegationCaller`); one mission at a time; per-mission timeout; idempotency keyed on the A2A `messageId`. Only the card is anonymous, and it carries no tenant, audience or app ID.
- **Privacy.** Copilot Studio forwards the full chat history in the message metadata. The adapter reads the text parts only to find `INC-2042` and exactly one allow-listed scenario identifier; the message, its parts and the metadata are never logged, stored or echoed, and an unsafe `contextId` is dropped. A test sends a canary in the chat history and checks it appears neither in the reply nor in the mission view.
- **Reply.** An A2A message (no tasks, no streaming) in Spanish built only from the mission view: decision, reason, outcome, tool calls v1 → v2, model status and the `humanApproval` state (`REQUESTED` after a PASS, `NOT_REQUESTED` after a DENY), plus "a technical PASS is not an approval: only a verified review by someone with the operator role counts" on a PASS. The wording is role-based, not the talk's casting. The A2A route cannot review a mission. If the mission takes longer than `A2AResultWaitSeconds` (20 s), the reply is the acknowledgement and the result stays in the console. Without `INC-2042`, without exactly one scenario identifier or while another mission runs, it answers in text and starts nothing.
- **Scenario: explicit, never a default (2026-12-10, after review).** The first version fell back to `incident-improvement` when no identifier matched, so a paraphrase such as «la propuesta de los ocho reintentos» ran a PASS instead of the expected DENY. Now the text must name exactly one identifier (case-insensitive, whole token). Otherwise the reply lists the four identifiers with what each one means and starts nothing. The card and its skill carry the same list, so the Copilot Studio orchestrator can map a request to an identifier, as the REST tool's scenario description does.
- **To check in the first real run.** Learn shows the chat history in the metadata, not in the parts. If Copilot Studio also puts earlier turns in the parts, a second request in the same conversation that names another scenario would be refused as "two scenarios". The first test-pane run must check this, and the result goes in this section.
- **Configuration.** `MerlinOps__CopilotDelegation__A2AEnabled=true` and `MerlinOps__CopilotDelegation__A2APublicBaseUrl=https://<container-app-fqdn>` (HTTPS only; plain HTTP only on loopback). Startup fails without delegation or with a bad URL.
- **OAuth in the wizard.** Entra has no dynamic client registration, so the choice is **Manual**: client ID, **client secret**, the tenant's v2 authorize and token URLs, scopes `api://<merlinops-api-app-id>/incident.evaluate offline_access`. The REST connector's client authenticates with a managed identity and has no secret; the A2A connection needs one. That, the redirect URI and the connection are owner-confirmed changes. Secret handling: [live hosting](live-hosting.md#a2a-client-secret).

## How to move a row forward

| Row | Next step | Needs owner confirmation |
| --- | --- | --- |
| 1 | Érika creates her connection; run the 403 check with an account outside the allow-list | Yes (connection) |
| 2 | ✅ Endpoint and card built and tested locally ([A2A adapter](#a2a-adapter-built-locally-2026-12-10)). ✅ Deployed with `-EnableA2A` (revision `--0000008`). Next: add the A2A agent in the wizard (OAuth 2.0 **Manual**, which needs a client secret), register its redirect URI, and run one mission from the test pane | Code: no. Deploy, client secret, redirect URI, connection and publish: yes, each one |
| 4 | Nothing for the demo agent: unsupported on its harness. Revisit if Learn adds Microsoft Copilot harness support to the client library, or test against a separate standard-harness agent | Yes (new agent, client app registration, live call) |
