# Human approval from Teams — design

**Date:** 2026-12-09 · **Status:** draft for owner approval (owner answers from the builder check included) · **Source:** recommendations 3 and 4 of [feature opportunities](../../feature-opportunities-2026-12.md)

## Intent and why

The published synopsis promises a demo where the audience sees a proposal being **approved** (and rolled back). Today a PASS ends in `AWAITING_HUMAN_REVIEW` with `humanApproval: NOT_REQUESTED`, and slide #11 says approval is not built. The owner wants a real, verifiable human approval on stage: **David (Merlín) approves from Teams, against the hosted API.** Érika proposes and runs the mission; she never approves her own proposal.

"Real" means: the API, not the model or a chat message, decides whether a review counts, based on David's Entra token. A PASS still is not an approval; an approval still deploys nothing (`cloudWritesEnabled: false`).

Recommendation 3 (Copilot Studio evaluation) was largely done earlier today: the same test set ran against the published agent (v1) and a draft (v2), both 4/5, captured on #6 (commit `515484d`). What is left is keeping the test set and a sanitized result export in the repo, because Copilot Studio deletes evaluation results after 89 days.

## Goals

1. A delegated PASS mission pauses in a Microsoft Agent Framework workflow at a `RequestPort`, with a checkpoint, waiting for a human review.
2. David, in Teams, asks the published agent what is waiting for his review, then tells it to approve or reject that mission; the agent calls new connector tools with **David's own connection**, and Copilot Studio asks him to confirm before the review call runs.
3. The API accepts the review only if: the token has the `MerlinOps.Operator` role and the `incident.evaluate` scope; the reviewer is not the person who submitted the mission (four-eyes); the mission is awaiting review and the review window has not expired.
4. The verified review resumes the workflow from its checkpoint, which records the outcome; the mission view shows it.
5. Evidence in App Insights (span tags) and in tests; docs and slides tell the truth.
6. The evaluation test set and a sanitized export are versioned in the repo.

## Non-goals

- No deployment, publication or cloud write after approval. The approved change stays a synthetic, local proposal.
- No Power Automate approval card, Teams Adaptive Card, agent-flow HITL or A2A (approaches B and C were rejected; A2A remains separate work).
- No persistent mission or checkpoint store: missions are in memory today and stay so. A Container App restart loses pending reviews; this is stated, not fixed.
- No approval on the local Slidev API (it has no authentication, so an approval there could not be verified).

## Anti-goals (failure even if it "works")

- The model, the agent's instructions, a chat message or a relayed flow result can make a review count.
- Érika (or whoever submitted) can approve her own mission.
- A DENY / BLOCKED mission can reach a review or an approval event.
- An approval is described anywhere as a deployment, or a synthetic approval as a real one.
- The reviewer's object ID, correlation IDs or tokens appear in the mission view, telemetry or logs.
- Any cloud step (redeploy, connector update, agent tool, publish, Entra change) happens without the owner's explicit confirmation for that step.

## Constraints

- AGENTS.md: owner confirmation per cloud action, designated dev tenant only, no tenant/environment identifiers in the repo, a technical PASS is not approval, simulated approval is not permission, Spanish slide copy, English code and docs.
- MAF pinned at 1.28.0. The Learn API reference shows v1.13, so every MAF API used here (`RequestPort`, `ExternalRequest/Response`, `CheckpointManager`, `ResumeStreamingAsync`) must first compile in `src/MerlinOps.AgentFrameworkAdapter/Program.cs`. The Learn human-in-the-loop sample auto-approves (`approved: true`); never copy that.
- Contract and connector change together: `contracts/copilot-delegation.openapi.yaml` and `copilot-studio/connector/apiDefinition.swagger.json` (Swagger 2.0; omit nulls, see `DelegationContract.ResponseJson`).
- Built on branch `feat/human-approval-teams`, which is based on `feat/maf-telemetry-streaming` (PR #62), so the instrumented workflows are included.

## Approaches (owner picked A)

| | Approach | Trade-off |
|---|---|---|
| **A (picked)** | New connector tool `ReviewMission` in the existing agent. David writes in Teams; Copilot Studio asks him to confirm; the agent calls the API with David's end-user connection. | Reuses the working connector, OAuth with end-user credentials and the published agent. Identity is proven by David's token. The request passes through chat, so mitigated by tool confirmation, explicit-intent instructions and server-side checks. |
| B | Power Automate approval card in the Teams Approvals app; the flow calls the API. | Best on-screen look, but the API would receive the flow owner's identity: a claim that David approved, not proof. |
| C | Human-in-the-loop inside a Copilot Studio agent flow. | Preview, depends on the agent harness (unknown), same relay problem as B. |

## Design

### On stage (owner decision)

Act 2, right after the live DENY: Érika asks the agent for a second mission, the PASS case (`incident-improvement`). It ends in `AWAITING_HUMAN_REVIEW`. David, in **his own** Teams chat with the agent, asks "¿qué tengo pendiente de aprobar?"; the agent lists Érika's mission; David says "apruébala"; Copilot Studio asks him to confirm; the API answers `APPROVED_NO_DEPLOYMENT`. The full cycle is visible in one act: DENY blocked, PASS approved by another person. #11 then refers back to it. This needs David's Teams chat on the projector for that beat (runbook). The 30-minute review window comfortably covers the act.

### Mission lifecycle

```
Submit (Érika) → RUNNING → evaluation
   DENY  → COMPLETED, outcome BLOCKED, humanApproval NOT_REQUESTED          (unchanged; never reviewable)
   regression / rollback → unchanged
   PASS  → COMPLETED, outcome AWAITING_HUMAN_REVIEW, humanApproval REQUESTED
            review workflow paused at RequestPort, checkpoint stored
   Review APPROVE (David, verified) → outcome APPROVED_NO_DEPLOYMENT, humanApproval APPROVED
   Review REJECT  (David, verified) → outcome REJECTED,               humanApproval REJECTED
   No review within window          → outcome REVIEW_EXPIRED,         humanApproval EXPIRED
```

`status` keeps meaning "the evaluation run" (COMPLETED / FAILED / TIMED_OUT); the review lives in `outcome` and `humanApproval`. The evaluation concurrency slot is released when evaluation finishes, so a mission waiting for review does not block new submissions.

### Review workflow (MAF)

A small dedicated workflow per PASS mission, separate from the v1/v2 Guardian graphs: `ReviewRequest` executor → `RequestPort` "HumanReview" (request: mission ID, scenario, decision PASS; response: `APPROVE` | `REJECT` plus the reviewer **role**, never the object ID) → `ReviewRecorder` executor that yields the outcome. Run streaming with an in-memory `CheckpointManager`; when the `RequestInfoEvent` appears, keep the checkpoint and the pending request, and dispose the run. On a verified review, `ResumeStreamingAsync` from that checkpoint and send the `ExternalResponse`; read the recorder's output as the outcome. Spans come from the existing `MerlinOps.Workflows` source.

The API's checks happen **before** anything is sent to the port. The port response is only the already-verified decision.

### Endpoints and contract (0.4.0)

**List missions awaiting review (owner decision: David must find the mission without typing a 32-hex ID).**
`GET /api/integrations/copilot/missions/pending-review` · operationId `listPendingReviews` · connector operation `ListPendingReviews`. Same `CopilotDelegationReviewer` policy as below (operator role + scope). Returns up to 10 missions whose outcome is `AWAITING_HUMAN_REVIEW` and whose window has not expired, newest first: `missionId`, `scenario`, `technicalDecision`, `decisionReason`, `acceptedAt`, `reviewExpiresAt`, and `selfSubmitted` (true when the caller submitted it, so the agent can say it cannot be approved by them). Never the submitter's object ID or name. An empty list is a valid answer.

**Review a mission.**
`POST /api/integrations/copilot/mission/{missionId}/review` · operationId `reviewMission` · connector operation `ReviewMission`.

Body (strict, no extra fields): `{ "decision": "APPROVE" | "REJECT", "reviewId": "<8–80 chars>" }`. `reviewId` gives idempotency like `correlationId`.

Authorization: new policy `CopilotDelegationReviewer` = authenticated + `incident.evaluate` scope + `MerlinOps.Operator` role. Then, in the service:

| Case | Response |
|---|---|
| Unknown mission (or not visible) | 404 |
| Reviewer is the submitter | 403 `SELF_REVIEW_FORBIDDEN` |
| Mission not awaiting review (DENY, running, rollback, failed). Checked on the **outcome**, not on the PASS: the regression case is a PASS that ends in `ROLLED_BACK_LOCAL` | 409 `NOT_AWAITING_REVIEW` |
| Window expired | 409 `REVIEW_EXPIRED` |
| Same `reviewId` + same decision again | 200, same view (idempotent) |
| Already reviewed with a different decision or `reviewId` | 409 `ALREADY_REVIEWED` |
| Valid | 200 with the mission view |

Mission view additions (omitted when null): `reviewedAt`, `reviewerRole` (always `MerlinOps.Operator`, never an ID), `reviewExpiresAt`. `humanApproval` values: `NOT_REQUESTED`, `REQUESTED`, `APPROVED`, `REJECTED`, `EXPIRED`. Review window: `MerlinOps:CopilotDelegation:ReviewWindowMinutes`, default 30.

Telemetry: a `merlinops.mission.review` span joined to the caller's trace with mission ID, decision, outcome and `human_approval` tags, plus a counter by decision and outcome. No object IDs, `reviewId` or tokens. The existing `merlinops.mission.evaluate` span tags `human_approval = REQUESTED` for PASS.

### Copilot Studio (cloud steps, each needs owner confirmation)

1. Redeploy the API with `tools/deploy-merlinops-api.ps1 -Apply` (contract 0.4.0).
2. Update the custom connector to 0.4.0 without losing the federated credential or redirect (as done for 0.3.1).
3. Add the `ListPendingReviews` and `ReviewMission` tools to "MerlinOps Aprendiz (Upgraded)": end-user credentials; `ReviewMission` with **ask the user to confirm before running**, inputs `missionId`, `decision`, `reviewId` (filled by the agent as `rv-<8 hex>`). *Builder's call, flagged to the owner:* if that confirmation option is not available for custom connector tools on this agent's harness, or does not show in Teams, **stop before publishing and report**. Do not continue on instructions alone, and never claim a confirmation that does not exist.
4. Update agent instructions: call `ReviewMission` only when the user explicitly says to approve or reject a given mission; never on its own initiative; report the API's answer, including 403/409, without reinterpreting it; repeat that an approval deploys nothing.
5. Publish to Teams + Microsoft 365 Copilot.
6. Verify in Teams: Érika submits PASS → David lists it → approves → APPROVED_NO_DEPLOYMENT; Érika tries to list or approve → 403 (no role); David approves a mission he submitted → 403 `SELF_REVIEW_FORBIDDEN` (and the list marks it `selfSubmitted`); approve a DENY → 409. Check the `roles` claim in David's connector token (pending item in status.md); if it is missing, stop and report: fixing it is an Entra change needing confirmation.

### Slides and runbook (Spanish)

- #11 "Vuelta al ciclo": replace "No incluida en esta demo" with the real approval beat; keep "PASS no es aprobación". A capture of the approval in Teams replaces nothing until it exists ("CAPTURA PENDIENTE").
- #5 footnote: drop "aprobación humana" from pending only after step 6 passes.
- `docs/demo-runbook.md`: Act 2 gains Érika's PASS submission and David's approval beat in his own Teams chat (projector switch), with fallback: if a tool fails, David reads the PASS and says it waits for him; no simulated approval.
- New lines for Érika stay marked **(borrador)** pending her review.

### Evaluation evidence (recommendation 3)

`copilot-studio/evaluation/`: the test set as CSV (questions and expected answers, synthetic), a sanitized export of the v1 and v2 runs (no tenant/environment IDs, user names or emails), and a README with date, versions, the 4/5 result, what "Comparar significado" measures, and that a pass rate is evidence, not approval. The owner exports the CSVs from Copilot Studio (read-only); the builder sanitizes and commits.

### Four-eyes scope (builder's call, flagged to the owner)

The API compares the reviewer's object ID with the submitter's **and** requires the `MerlinOps.Operator` role, which today only David holds. Érika has two accounts (member and guest), so an object-ID comparison is per account, not per person. That is acceptable while she has no operator role; `docs/security.md` must say that granting the role to any presenter account breaks per-person four-eyes. Tests cover the per-account rule.

## Tests (must exist before claiming it works)

- MAF: the review workflow pauses at the port with a checkpoint; resumes with APPROVE / REJECT and yields the matching outcome; a compile test in the adapter project.
- Service: every row of the response table; expiry; idempotency; DENY/rollback missions not reviewable; slot released while waiting; reviewer ID absent from view and telemetry; concurrent reviews of one mission produce exactly one decision.
- HTTP: policy rejects missing role or scope (403), anonymous (401) on both new routes; routes reachable on the `DelegationOnly` surface; strict body parsing.
- List: only `AWAITING_HUMAN_REVIEW` and unexpired; newest first, max 10; `selfSubmitted` correct; no submitter identity in the payload.
- Contract: OpenAPI and connector Swagger declare the operation and fields; connector definition tests extended.
- Existing tests stay green; Slidev tests, build and Playwright pass after slide edits.

## Left to the builder

- Internal class layout, the exact MAF executor shapes and how the checkpoint is held, as long as the API compiles in the adapter first and the behaviour above holds.
- Counter name and span attribute names beyond those listed.
- Exact Spanish wording on slides, kept consistent with the current deck tone and marked for Érika's review where it is her line.

## Settled by the builder check

- MAF 1.28.0 ships `RequestPort`, `ExternalRequest`/`ExternalResponse`, `CheckpointManager.CreateInMemory`, `InProcessExecution.ResumeStreamingAsync` and `StreamingRun.SendResponseAsync`.
- The Container App runs exactly one replica (min 1 / max 1), so a review always reaches the instance holding the mission.
- The local `/api/incident/compare` keeps `NOT_REQUESTED` (non-goal).

## Open

- Whether the `roles` claim appears in the connector token is unknown until step 6.
