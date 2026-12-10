# Threat model: MerlinOps LIVE path (Copilot Studio → hosted API → Foundry)

[← Security](security.md) · [Live hosting](live-hosting.md) · [Copilot Studio design](copilot-studio-integration-design.md) · [Foundry adapter](foundry-adapter.md) · issue #2

Scope: the partial LIVE path running in the owner's development tenant since 2026-12-09, plus the local Slidev and API surfaces used on stage. STRIDE per trust boundary. Each mitigation names the code or test that backs it. Gaps are open work, not hidden risk. This is a demo with synthetic data, not a production threat model.

## Assets

- **Mission decision** (PASS/DENY and `AWAITING_HUMAN_REVIEW`/`BLOCKED`). It must come from the deterministic policy, never from a model or a caller.
- **Presenter identities** and their delegated tokens (scope `incident.evaluate`).
- **Development cloud resources:** Container App, Foundry account, Application Insights, ACR.
- **Public repository and Pages site.** They must never hold tenant IDs, tokens, prompts or raw telemetry.

## Trust boundaries

1. Copilot Studio agent (presenter's connection) → custom connector → hosted API, over HTTPS with an Entra bearer token.
2. Hosted API → Foundry, using the managed identity with **Foundry User** on one account.
3. Hosted API → Application Insights (OpenTelemetry export).
4. Slidev in the presenter's browser → local API on `localhost` (developer endpoints, no authentication).
5. GitHub Pages (static replay) → audience browsers.

## STRIDE

| # | Threat | Boundary | Mitigation in place | Evidence | Gap |
| --- | --- | --- | --- | --- | --- |
| S1 | Forged, expired or foreign-tenant token calls the API | 1 | JwtBearer validates signature, lifetime, issuer (tenant authority) and audience | `JwtValidationTests.Invalid_tokens_are_401` (wrong audience, other-tenant issuer, expired, not yet valid, untrusted key, unsigned, garbage) with a positive control; live 401 with a forged token ([hosting](live-hosting.md#verified-from-outside-2026-12-08)) | — |
| S2 | Valid tenant user who is not a presenter submits missions | 1 | Delegated scope `incident.evaluate` plus a backend `oid` allow-list | `JwtValidationTests.Valid_tokens_without_permission_are_403`, `CopilotDelegationTests.Valid_token_without_permission_is_403` | The allow-list lives in Container App settings, not in an Entra group |
| S3 | App-only token (client credentials) acts as a presenter | 1 | Submitting needs `scp`, which app-only tokens do not carry | `JwtValidationTests.App_only_token_with_the_operator_role_cannot_submit_a_mission` | — |
| S4 | A header, chat message or correlation ID is treated as identity | 1 | Identity comes only from the validated token; correlation is scoped per user | `Same_correlation_from_another_user_is_a_different_mission` | — |
| T1 | Payload tampering or prompt smuggling through the mission body | 1 | Strict contract: known fields only, a fixed incident, an allow-listed scenario, a bounded body | `Contract_is_strict`, `Oversized_body_is_rejected_even_without_content_length` | — |
| T2 | Model output changes the decision (prompt injection, hostile text) | 2 | The model only explains a decision already made; the output is bounded and stored apart from the decision fields | `Hostile_model_text_cannot_turn_a_DENY_into_an_approval`, `Long_or_control_character_output_is_bounded`, `Prompt_carries_only_synthetic_engine_facts_and_fixed_instructions` | — |
| T4 | A2A message text steers the mission (prompt smuggling through chat) | 1 | The A2A adapter only looks for `INC-2042` and one exact allow-listed scenario identifier; everything else in the message is ignored. JSON-RPC envelope, method, `messageId` and body size are checked | `CopilotA2ATests.No_mission_starts_without_the_incident_or_with_two_scenarios`, `Malformed_requests_get_json_rpc_errors`, `Oversized_bodies_are_rejected_before_parsing` | Not connected to Copilot Studio yet |
| T3 | A replayed request with a changed payload overwrites a mission | 1 | Idempotency per user and correlation; a different payload gets 409 | `Retry_with_same_payload_replays_the_mission_and_a_changed_payload_is_409` | Idempotency is in memory and lost on restart (issue #5) |
| R1 | A presenter denies having started a mission | 1, 3 | Mission span with `traceId`, decision and provenance in Application Insights | `Mission_span_joins_the_caller_trace_and_carries_the_decision_but_no_identity` | No immutable audit log; the span deliberately carries no user identity (issue #5) |
| I1 | Tokens, prompts, model text or user IDs leak into telemetry | 3 | Spans and metrics carry no user, correlation, prompt or model text | `Explanation_span_records_model_evidence_but_never_the_model_text`, `Mission_counter_is_tagged_by_scenario_status_and_decision_only` | No generic redaction processor for future spans (issue #5) |
| I5 | The full chat history that Copilot Studio sends over A2A leaks into replies, missions or logs | 1, 3 | Message parts and metadata are never logged, stored or echoed; replies are built only from the mission view; an unsafe `contextId` is dropped | `CopilotA2ATests.Chat_history_and_message_text_are_never_echoed_or_stored`, `An_unsafe_context_id_is_dropped_not_reflected` | Platform-side logging of the connector is outside this repo |
| I2 | Developer endpoints with synthetic internals become public | 1 | `PublicSurface=DelegationOnly` returns 404 except for `/health` and the delegation routes; startup fails if set without delegation | `Public_surface_hides_every_unauthenticated_developer_endpoint`, `Public_surface_without_delegation_fails_fast`; live 404s | — |
| I3 | Tenant, subscription, host or app IDs are committed | repo | Placeholders only, plus a test that scans connector definitions | `No_real_identifiers_hosts_or_secrets_are_committed` | The scan covers the connector folder, not the whole repository |
| I4 | One presenter reads another presenter's mission | 1 | Missions are readable by their owner or the `MerlinOps.Operator` role | `Mission_view_is_limited_to_owner_and_operator` | — |
| D1 | A flood of missions or slow evaluations exhausts the API or Foundry quota | 1, 2 | One mission at a time (429), a per-mission timeout, one replica, model timeout with a fallback | `Only_one_mission_runs_at_a_time`, `A_mission_that_exceeds_its_time_budget_times_out_and_frees_the_slot`, `Slow_primary_times_out_and_falls_back` | No per-user rate limit or budget alert (issues #4, #8) |
| E1 | A PASS or a simulated approval is used as permission to change infrastructure | 1 | Missions never approve; `cloudWritesEnabled: false`; the policy refuses cloud writes | `Mission_runs_the_local_maf_workflow_and_never_approves` | Real human approval is not built (issue #22) |
| E2 | Managed identity misused beyond Foundry | 2 | **Foundry User** is scoped to the Foundry account only | [hosting](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09) | ACR pull uses a repository-scoped token stored as an app secret, not the identity |
| E3 | Audience or another site drives the local API from the projector machine | 4 | The local API runs on `http://localhost:5080` (launch profile) with `AllowedHosts: localhost`, and CORS in Development allows only the Slidev origin | `launchSettings.json`, `appsettings.json`, `Program.cs` CORS policy `LocalSlidev` | Developer endpoints have no authentication; presenter controls in Slidev are not authenticated (issue #22) |
| E4 | Public Pages used to trigger actions | 5 | The static build replays synthetic fixtures only; the deploy is a manual dispatch | `slides/tests/replay.test.mjs`, `pages.yml` | — |

## Not designed yet

- **OIDC with PKCE for the Slidev presenter console.** Today Slidev talks only to the local API. A presenter console against the hosted API would need a public-client SPA registration (PKCE, no secret) and a separate read-only role for the projector (issue #22).
- **Multi-step activation of LIVE** beyond the configuration gates (delegation off by default, Foundry requires delegation, `PublicSurface`, `-Apply` in the deploy script). There is no runtime LIVE switch with its own approval.
