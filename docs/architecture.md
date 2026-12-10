# Architecture — MerlinOps and the Azure Guardians

~~~mermaid
flowchart TD
    A[Slidev Mission Control] -->|synthetic fixture| R[Replay JSON]
    A -->|SIMULATED SSE/REST| API[.NET 10 API]
    API --> DB[SQLite run snapshots]
    API --> P[YAML guardrails]
    P --> G{Policy passes?}
    G -->|No| DENY[Stop and audit]
    G -->|Yes| HITL[AWAITING_HUMAN_REVIEW]
    HITL -->|REQUESTED, 30 min| REV[Human review via the Copilot Studio agent<br/>four eyes, MerlinOps.Operator role<br/>test pane verified, Teams pending]
    REV -->|APPROVE| NODEP[APPROVED_NO_DEPLOYMENT]
    API -->|local graph, 4 deterministic Guardians| MAF[Microsoft Agent Framework]
    MAF -->|explains only, never decides| FOUND[Microsoft Foundry]
    AG[Copilot Studio agent in Teams / M365 Copilot] -->|connector tools| CS[Copilot Studio custom connector]
    CS -->|Entra OAuth, delegation route| API
    HITL -. Azure writes not authorized .-> TF[Terraform deployment]
~~~

## Stack diagram — state on 2026-12-10

![MerlinOps stack on 2026-12-10: Slidev and the API run locally; the shared .NET 10 decision core turns DENY into BLOCKED and PASS into AWAITING_HUMAN_REVIEW; Azure Container Apps hosts the API behind Microsoft Entra ID, with telemetry in Application Insights; the published Copilot Studio agent calls the API through the custom connector from Teams and Microsoft 365 Copilot; a Foundry model explains each decision but does not make it; a dashed line leads from AWAITING_HUMAN_REVIEW to the human review, with four eyes and no deployment, verified only from the Copilot Studio test pane, with Teams pending](../assets/diagrams/merlinops-stack.png)

Solid lines work today; the dashed line (human review) is verified only from the Copilot Studio test pane, with Teams pending. Diagram labels are in Spanish. The [HTML source](../assets/diagrams/merlinops-stack.html) includes a full text description; there is also a [dark version](../assets/diagrams/merlinops-stack-dark.png). Icon provenance and terms: [brand README](../assets/brand/README.md#icons-embedded-in-the-architecture-diagram). The diagram follows [`status.md`](status.md) as of 2026-12-10; where the table below disagrees, `status.md` wins.

## Implementation truth

| Capability | Current state |
|---|---|
| .NET 10 deterministic three-scenario API | Implemented and CI-validated |
| Local YAML fail-closed policy checks | Implemented |
| SQLite stored run snapshots | Implemented |
| Read-only SSE event stream | Implemented for SIMULATED: events published as the MAF streaming run raises them (`/api/runs/maf-stream`), SSE `id` = sequence with `Last-Event-ID` resume. Not LIVE: deterministic Guardians, presentational pacing |
| Slidev Mission Control + MerlinOps procedural 3D | Implemented; Slidev tests, build and browser E2E pass ([status](status.md)) |
| Replay files | Synthetic fixtures only, not authentic captured Azure traces |
| Microsoft Agent Framework | Real local graph execution with four deterministic Guardian executors; no model takes the decision |
| Foundry explanation adapter | Live `gpt-5-mini` answers locally and, since 2026-12-09, in the hosted app with its managed identity (Foundry User). The model explains, never decides ([adapter](foundry-adapter.md), [evidence](live-hosting.md#foundry-enabled-in-the-hosted-app-2026-12-09)) |
| Specialist AI agents, model routing | Not wired; only a primary and a fallback deployment for explanations |
| Foundry consumption and billing | Not wired; token counts come only from model responses and cost is never estimated |
| Copilot Studio → MerlinOps delegation | The published agent calls the hosted API (contract 0.4.0) with the connector's `SubmitMission` and `GetMission` tools and David's connection, verified from its test pane, Microsoft 365 Copilot and Teams (PASS and DENY). Érika's connection and the 403 check are pending ([runbook](../copilot-studio/live-connection.md)) |
| Entra authentication on the hosted API | Token validation, `incident.evaluate` scope and user allow-list; verified with a real presenter token ([hosting](live-hosting.md)) |
| Verified human review of a delegated PASS | Deployed and published 2026-12-10, verified from the test pane; Teams verification pending: `GET /api/integrations/copilot/missions/pending-review` and `POST /api/integrations/copilot/mission/{missionId}/review` (policy `CopilotDelegationReviewer`: scope `incident.evaluate` plus role `MerlinOps.Operator`), a MAF review workflow with a `RequestPort` and an in-memory checkpoint, a 30-minute window, no self-review. An approval is `APPROVED_NO_DEPLOYMENT` and deploys nothing. Connector 0.4.0 and the agent's `ListPendingReviews` and `ReviewMission` tools are applied; the confirmation before a review is asked by the agent's instructions, not by the platform ([security](security.md), [runbook](../copilot-studio/live-connection.md#human-review-tools)) |
| Backend RBAC beyond the allow-list and the reviewer role; a Teams or Power Automate approval card | Not implemented. A Power Automate approval was rejected in the [review design](superpowers/specs/2026-12-09-human-approval-teams-design.md): the API would receive the flow owner's identity, not the reviewer's |
| OpenTelemetry Azure integration | Deployed: hosted missions appear in Application Insights by `traceId`, without user or correlation data; SIMULATED event trace IDs remain illustrative. Since 2026-12-09 the code also emits MAF workflow spans (`invoke_workflow`, `executor.process`, source `MerlinOps.Workflows`) and an `invoke_agent MerlinExplainer` span, without payloads or model text; not yet redeployed to the hosted app. Locally, the Aspire AppHost shows the same spans in its dashboard over loopback-only OTLP ([Aspire dashboard](aspire-dashboard.md)) |
| Azure Table/Blob persistence | Future adapter |
| Terraform | Applied on 2026-12-08 in the owner's development subscription; the Container App itself is created and updated with Azure CLI ([hosting](live-hosting.md)) |
| Real automatic rollback | Not implemented; scenario is SIMULATED |
| Azure infrastructure | Development resources only; the hosted API exposes `/health`, the A2A agent card and the Entra-protected Copilot routes (delegation, human review, A2A). Every further cloud change needs the owner's confirmation |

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
