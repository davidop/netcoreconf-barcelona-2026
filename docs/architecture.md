# Architecture — MerlinOps and the Azure Guardians

~~~mermaid
flowchart TD
    A[Slidev Mission Control] -->|synthetic fixture| R[Replay JSON]
    A -->|SIMULATED SSE/REST| API[.NET 10 API]
    API --> DB[SQLite run snapshots]
    API --> P[YAML guardrails]
    P --> G{Policy passes?}
    G -->|No| DENY[Stop and audit]
    G -->|Yes| HITL[Human approval needed]
    HITL -. future .-> TEAMS[Entra + Teams / Power Automate]
    API -->|local graph, 4 deterministic Guardians| MAF[Microsoft Agent Framework]
    MAF -. explains only, live locally, hosted app lacks role .-> FOUND[Microsoft Foundry]
    AG[Copilot Studio agent] -->|connector tools, test pane only| CS[Copilot Studio custom connector]
    CS -->|Entra OAuth, delegation route| API
    HITL -. Azure writes not authorized .-> TF[Terraform deployment]
~~~

## Stack diagram — state on 2026-12-09

![MerlinOps stack on 2026-12-09: Slidev and the API run locally; the shared .NET 10 decision core turns DENY into BLOCKED and PASS into AWAITING_HUMAN_REVIEW; Azure Container Apps hosts the API behind Microsoft Entra ID, with telemetry in Application Insights; the published Copilot Studio agent calls the API through the custom connector, verified only from its test pane; Foundry answers only locally because the hosted app lacks the role; human approval is not implemented](../assets/diagrams/merlinops-stack.png)

Solid lines work today; the dashed line is labelled SOLO EN LOCAL · ALOJADA SIN ROL; the dotted line is NO IMPLEMENTADO. Diagram labels are in Spanish. The [HTML source](../assets/diagrams/merlinops-stack.html) includes a full text description; there is also a [dark version](../assets/diagrams/merlinops-stack-dark.png). Icon provenance and terms: [brand README](../assets/brand/README.md#icons-embedded-in-the-architecture-diagram). The diagram follows [`status.md`](status.md) as of 2026-12-09; where the table below disagrees, `status.md` wins.

## Implementation truth

| Capability | Current state |
|---|---|
| .NET 10 deterministic three-scenario API | Implemented and CI-validated |
| Local YAML fail-closed policy checks | Implemented |
| SQLite stored run snapshots | Implemented |
| Read-only SSE event stream | Implemented for SIMULATED (post-run playback), not LIVE |
| Slidev Mission Control + MerlinOps procedural 3D | Implemented; Slidev tests, build and browser E2E pass ([status](status.md)) |
| Replay files | Synthetic fixtures only, not authentic captured Azure traces |
| Microsoft Agent Framework | Real local graph execution with four deterministic Guardian executors; no model takes the decision |
| Foundry explanation adapter | Live `gpt-5-mini` answers locally with a presenter's role; disabled in the hosted app until its identity gets the role (needs Owner). The model explains, never decides ([adapter](foundry-adapter.md)) |
| Specialist AI agents, model routing | Not wired; only a primary and a fallback deployment for explanations |
| Foundry consumption and billing | Not wired; token counts come only from model responses and cost is never estimated |
| Copilot Studio → MerlinOps delegation | The published agent calls the hosted API (contract 0.3.1) with the connector's `SubmitMission` and `GetMission` tools and David's connection, verified only from its test pane (one PASS, one DENY). Érika's connection, a call from Teams or Microsoft 365 Copilot and the 403 check are pending ([runbook](../copilot-studio/live-connection.md)) |
| Entra authentication on the hosted API | Token validation, `incident.evaluate` scope and user allow-list; verified with a real presenter token ([hosting](live-hosting.md)) |
| Backend RBAC beyond the allow-list, Teams/Power Automate human approval | Not implemented |
| OpenTelemetry Azure integration | Deployed: hosted missions appear in Application Insights by `traceId`, without user or correlation data; SIMULATED event trace IDs remain illustrative |
| Azure Table/Blob persistence | Future adapter |
| Terraform | Applied on 2026-12-08 in the owner's development subscription; the Container App itself is created and updated with Azure CLI ([hosting](live-hosting.md)) |
| Real automatic rollback | Not implemented; scenario is SIMULATED |
| Azure infrastructure | Development resources only; the hosted API exposes `/health` and the delegation route. Every further cloud change needs the owner's confirmation |

## Trust model

The public slides consume versioned fixtures or local synthetic SSE. The only hosted endpoints are `/health` and the delegation route, which requires an Entra token with the `incident.evaluate` scope from an allow-listed user. Delegated missions evaluate synthetic data (`LOCAL_SYNTHETIC`) and cannot write to the cloud; a technical PASS waits for human review and is never an approval. Data from any real trace must be reviewed and sanitized before publication. Critical policy failures must prevent approval and deployment; demo approvals never authorize real action.

## Replay contract

Every event carries sequence, kind, agent, message, gate and traceId; metric is optional. Each run has id, scenario, mode, status and createdAt. The synthetic source remains distinguishable in the UI. Future Event Sourcing/OpenTelemetry integrations must preserve correlation, sequence, provenance and retention rules.

## Official references

- Microsoft Agent Framework workflows: https://learn.microsoft.com/agent-framework/get-started/workflows
- Copilot Studio SDK integration and harness support caveat: https://learn.microsoft.com/microsoft-365/agents-sdk/integrate-with-mcs
- Slidev static hosting: https://sli.dev/guide/hosting

## Local Replay privacy preparation

`tools/sanitize_replay.py` generates an unpublished `REVIEW_REQUIRED` candidate, checked against tests in CI. It does not publish authentic events, guarantee full anonymization or replace mandatory manual approval.
