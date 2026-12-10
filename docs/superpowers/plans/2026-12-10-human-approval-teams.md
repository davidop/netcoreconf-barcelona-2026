# Human approval from Teams — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A delegated PASS mission waits in a MAF `RequestPort` with a checkpoint until David, from Teams, approves or rejects it through new connector tools, and the hosted API counts the review only after verifying his Entra token, role, scope, four-eyes and the review window.

**Architecture:** `CopilotDelegationService` keeps missions in memory. When an evaluation ends in `AWAITING_HUMAN_REVIEW`, it starts a small review workflow (`ReviewRequest` → `RequestPort "HumanReview"` → `ReviewRecorder`) that stops at the port and keeps its in-memory checkpoint. Two new routes (list pending, review) run every check in the service first and only then resume the workflow with the already-verified decision. Contract and connector move to 0.4.0 together. Cloud steps and slide changes come after the local work and each cloud step needs the owner's explicit confirmation.

**Tech Stack:** .NET 10, ASP.NET Core minimal APIs, Microsoft Agent Framework `Microsoft.Agents.AI.Workflows` 1.28.0 (pinned), xUnit with `WebApplicationFactory`, OpenTelemetry `ActivitySource`/`Meter`, Swagger 2.0 custom connector, Python 3.12 for the evaluation sanitizer, Slidev + Playwright.

**Spec:** [docs/superpowers/specs/2026-12-09-human-approval-teams-design.md](../specs/2026-12-09-human-approval-teams-design.md)

## Global Constraints

- Work in worktree `.claude/worktrees/human-approval`, branch `feat/human-approval-teams` (based on PR #62). Never touch the shared working copy.
- MAF stays pinned at 1.28.0. No new NuGet or npm dependency. Every MAF API used in the API is first compiled and run in `src/MerlinOps.AgentFrameworkAdapter/Program.cs` (CI runs it).
- Never copy the Learn human-in-the-loop sample's auto-approval. Nothing is sent to the port until the service has verified the review.
- A PASS is not approval; an approval deploys nothing: `cloudWritesEnabled` stays `false` everywhere.
- The reviewer's or submitter's object ID, `reviewId`, `correlationId` and tokens never appear in a mission view, list item, span tag, metric tag or log.
- Responses use `DelegationContract.ResponseJson` (camelCase, nulls omitted).
- Status values exactly: `humanApproval` ∈ `NOT_REQUESTED`, `REQUESTED`, `APPROVED`, `REJECTED`, `EXPIRED`; review outcomes `APPROVED_NO_DEPLOYMENT`, `REJECTED`, `REVIEW_EXPIRED`; errors `SELF_REVIEW_FORBIDDEN` (403), `NOT_AWAITING_REVIEW`, `REVIEW_EXPIRED`, `ALREADY_REVIEWED` (409).
- Review body: `{ "decision": "APPROVE" | "REJECT", "reviewId": "<8–80 chars>" }`, no other fields. `reviewerRole` in the view is always `MerlinOps.Operator`.
- `MerlinOps:CopilotDelegation:ReviewWindowMinutes`, default `30`. List returns at most `10` items, newest first.
- Contract version `0.4.0` in both `contracts/copilot-delegation.openapi.yaml` and `copilot-studio/connector/apiDefinition.swagger.json`. Connector operation IDs `ListPendingReviews`, `ReviewMission`; OpenAPI operation IDs `listPendingReviews`, `reviewMission`.
- Code comments and developer docs in English; slide copy, runbook and `docs/status.md` entries in Spanish. New lines for Érika marked **(borrador)**.
- Never commit tenant IDs, subscription IDs, environment names, connection references, endpoints, real user names or emails.
- Every cloud action (Tasks 9–13) needs the owner's explicit confirmation for that specific action, in the designated development tenant only. Verify the tenant before any `az`/MCP call. Read-only inspection needs no confirmation.
- Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **Lowercase or unknown decision** (`"approve"`, `"Approve"`, `"OK"`), which an agent may send: expect `400 INVALID_DECISION`, never a review. Test in Task 4.
2. **Review while the evaluation is still running** (David is fast, Érika's mission is `RUNNING`): expect `409 NOT_AWAITING_REVIEW`, and a later review after completion still works. Test in Task 3.
3. **Exactly at the expiry instant** (`now == reviewExpiresAt`): view, list and review must agree that it is expired (`REVIEW_EXPIRED`/`EXPIRED`, absent from the list, `409 REVIEW_EXPIRED`). Test in Task 3.
4. **The review workflow fails to start** after a PASS: fail closed. The mission keeps `outcome AWAITING_HUMAN_REVIEW` but `humanApproval NOT_REQUESTED`, is not listed and a review gets `409 NOT_AWAITING_REVIEW`. Test in Task 3.
5. **Connector retry after the window closed** (same `reviewId` and decision, reviewed before expiry, retried after): expect `200` with the same view, not `REVIEW_EXPIRED`. Test in Task 3.

---

## Part A — Local implementation (one PR, no cloud)

### Task 1: Prove the review-port pattern in the MAF adapter

**Files:**
- Modify: `src/MerlinOps.AgentFrameworkAdapter/Program.cs` (append after the fan-out smoke)

**Interfaces:**
- Produces: the verified MAF 1.28 call sequence Task 2 copies: `RequestPort.Create<TRequest, TResponse>("HumanReview")`, `InProcessExecution.RunStreamingAsync(workflow, input, CheckpointManager.CreateInMemory(), runId)`, `RequestInfoEvent.Request` (an `ExternalRequest`), the checkpoint from `SuperStepCompletedEvent.CompletionInfo.Checkpoint`, `InProcessExecution.ResumeStreamingAsync(workflow, checkpoint, checkpointManager)`, `StreamingRun.SendResponseAsync(request.CreateResponse(response))`, `WorkflowOutputEvent`.

- [ ] **Step 1: Add the review smoke**

Build `ReviewRequest` executor (string mission ID → request record) → `RequestPort "HumanReview"` (request `string`, response `string`) → `ReviewRecorder` executor that yields `"APPROVED_NO_DEPLOYMENT"` for `"APPROVE"` and `"REJECTED"` for `"REJECT"` via `context.YieldOutputAsync`. Run 1: stream until `RequestInfoEvent`; keep the request and the last checkpoint; dispose the run. Run 2: resume from that checkpoint and send `"APPROVE"`; read the `WorkflowOutputEvent`. Throw `InvalidOperationException` if no request appears, no checkpoint was captured, or the output is not `"APPROVED_NO_DEPLOYMENT"`. Print `MAF_REVIEW_PORT_SMOKE_COMPLETE: paused at HumanReview, resumed from checkpoint, no auto-approval.` Comment that the response is sent by this smoke only to prove resumption; the API sends one only after its own checks.

- [ ] **Step 2: Run it**

Run: `dotnet run --project src/MerlinOps.AgentFrameworkAdapter/MerlinOps.AgentFrameworkAdapter.csproj -c Release`
Expected: both `MAF_FANOUT_SMOKE_COMPLETE` and `MAF_REVIEW_PORT_SMOKE_COMPLETE` lines, exit 0. If an API name differs in 1.28.0, fix it here against the package XML docs (`~/.nuget/packages/microsoft.agents.ai.workflows/1.28.0/lib/netstandard2.0/Microsoft.Agents.AI.Workflows.xml`) and record the real names in this task's Interfaces block before Task 2.

- [ ] **Step 3: Commit**

```bash
git add src/MerlinOps.AgentFrameworkAdapter/Program.cs
git commit -m "test(maf): prove RequestPort pause and checkpoint resume in the adapter smoke"
```

### Task 2: Review workflow in the API

**Files:**
- Create: `src/MerlinOps.Api/MissionReview.cs`
- Test: `tests/MerlinOps.Tests/MissionReviewWorkflowTests.cs`

**Interfaces:**
- Consumes: Task 1 call sequence; `MerlinOpsTelemetry.WorkflowSource`.
- Produces:
  - `public enum ReviewDecision { Approve, Reject }`
  - `public sealed record ReviewPortRequest(string MissionId, string Scenario, string TechnicalDecision)`
  - `public sealed record ReviewPortResponse(ReviewDecision Decision, string ReviewerRole)` — role only, never an ID.
  - `public interface IMissionReviewWorkflow { Task<IPendingReview> StartAsync(string missionId, string scenario, CancellationToken ct); }`
  - `public interface IPendingReview : IAsyncDisposable { Task<string> CompleteAsync(ReviewPortResponse verified, CancellationToken ct); }` — returns `"APPROVED_NO_DEPLOYMENT"` or `"REJECTED"`; a second call throws `InvalidOperationException`.
  - `public sealed class MafMissionReviewWorkflow : IMissionReviewWorkflow` — builds the workflow `WithName("mission-review")` and `.WithOpenTelemetry(activitySource: MerlinOpsTelemetry.WorkflowSource)`, one in-memory `CheckpointManager` per pending review, run ID = mission ID.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] Start_pauses_at_the_human_review_port_with_a_checkpoint()
// StartAsync returns; no output yet; disposing without CompleteAsync does not throw.
[Theory, InlineData(ReviewDecision.Approve, "APPROVED_NO_DEPLOYMENT"), InlineData(ReviewDecision.Reject, "REJECTED")]
Complete_resumes_from_the_checkpoint_and_yields_the_outcome(ReviewDecision d, string expected)
// Assert.Equal(expected, await pending.CompleteAsync(new(d, "MerlinOps.Operator"), ct));
[Fact] Complete_twice_throws()
[Fact] Review_workflow_spans_carry_no_identity_or_payload()
// ActivityListener on MerlinOpsTelemetry.WorkflowSourceName: at least one span named for the workflow; no tag key contains "input", "output" or "message" (MAF 1.28 emits no payload attributes; this pins it).
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/MerlinOps.Tests --filter MissionReviewWorkflowTests`
Expected: compile failure, `MafMissionReviewWorkflow` not defined.

- [ ] **Step 3: Implement `MissionReview.cs`**

`StartAsync` streams until the `RequestInfoEvent` for port `HumanReview`, keeps the `ExternalRequest` and the latest checkpoint, disposes the run, and throws `InvalidOperationException` if the workflow ends, fails (`ExecutorFailedEvent`/`WorkflowErrorEvent`) or yields no checkpoint. `CompleteAsync` resumes from the checkpoint, sends `request.CreateResponse(verified)`, and returns the recorder's output; any failure event throws. Class comment: the port receives only a decision the service has already verified.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/MerlinOps.Tests --filter MissionReviewWorkflowTests`
Expected: 5 passed.

- [ ] **Step 5: Commit**

```bash
git add src/MerlinOps.Api/MissionReview.cs tests/MerlinOps.Tests/MissionReviewWorkflowTests.cs
git commit -m "feat(api): MAF review workflow paused at a RequestPort with an in-memory checkpoint"
```

### Task 3: Review state, rules and pending list in the delegation service

**Files:**
- Modify: `src/MerlinOps.Api/CopilotDelegation.cs` (options, `MissionView`, service, `Mission`)
- Modify: `src/MerlinOps.Api/Program.cs:51` (register `IMissionReviewWorkflow` → `MafMissionReviewWorkflow` and `TimeProvider.System` as singletons)
- Test: `tests/MerlinOps.Tests/MissionReviewServiceTests.cs`; update `tests/MerlinOps.Tests/CopilotDelegationTests.cs` (`Mission_runs_the_local_maf_workflow_and_never_approves`: PASS row now expects `humanApproval` `REQUESTED`, DENY row `NOT_REQUESTED`; rename to `Mission_runs_the_local_maf_workflow_and_only_requests_review`)

**Interfaces:**
- Consumes: Task 2 `IMissionReviewWorkflow`, `IPendingReview`, `ReviewDecision`, `ReviewPortResponse`.
- Produces:
  - `CopilotDelegationOptions.ReviewWindowMinutes { get; set; } = 30`
  - `MissionView` gains, at the end, `string? ReviewerRole, DateTimeOffset? ReviewedAt, DateTimeOffset? ReviewExpiresAt`. `Outcome` and `HumanApproval` now come from the mission (the report's values until a review state exists).
  - `public sealed record PendingReviewView(string MissionId, string Scenario, string TechnicalDecision, string? DecisionReason, DateTimeOffset AcceptedAt, DateTimeOffset ReviewExpiresAt, bool SelfSubmitted)`
  - `public sealed record PendingReviewList(IReadOnlyList<PendingReviewView> Missions)`
  - `public enum ReviewResultKind { Reviewed, Replayed, NotFound, SelfReview, NotAwaiting, Expired, AlreadyReviewed }`
  - `public sealed record ReviewResult(ReviewResultKind Kind, MissionView? View)`
  - `CopilotDelegationService(IIncidentEvaluator evaluator, IOptions<CopilotDelegationOptions> options, IMissionReviewWorkflow? reviews = null, TimeProvider? time = null)` — defaults keep `TelemetryTests` compiling (`reviews` default: `new MafMissionReviewWorkflow()`; `time` default `TimeProvider.System`).
  - `Task<ReviewResult> ReviewAsync(string missionId, string reviewer, ReviewDecision decision, string reviewId, CancellationToken ct)`
  - `PendingReviewList ListPendingReviews(string caller)`

- [ ] **Step 1: Write the failing tests**

Build the service directly (no HTTP) with a test `ManualTime : TimeProvider` (override `GetUtcNow`, `Advance(TimeSpan)`) and the real `LocalIncidentEvaluator`; `Erika` submits, `David` reviews. Tests:

```csharp
Pass_mission_requests_review_with_a_window()            // humanApproval REQUESTED, reviewExpiresAt == acceptedAt-ish now + 30 min, outcome AWAITING_HUMAN_REVIEW
Approve_by_another_operator_records_APPROVED_NO_DEPLOYMENT() // Reviewed; view: outcome APPROVED_NO_DEPLOYMENT, humanApproval APPROVED, reviewerRole "MerlinOps.Operator", reviewedAt set, cloudWritesEnabled false
Reject_records_REJECTED()
Unknown_mission_is_NotFound()
Submitter_cannot_review_their_own_mission()             // SelfReview, state unchanged
[Theory] Deny_regression_missing_evidence_failed_and_timed_out_missions_are_NotAwaiting(string scenarioOrFault)
                                                        // incident-policy-block, incident-regression (PASS → ROLLED_BACK_LOCAL), incident-missing-evidence, evaluator throws, evaluator times out
Review_while_running_is_NotAwaiting_then_works_after_completion()   // Review Focus 2 (gate evaluator)
Expired_window_is_consistent_across_view_list_and_review()          // Review Focus 3: Advance(30 min) exactly; view humanApproval EXPIRED + outcome REVIEW_EXPIRED; not listed; ReviewAsync → Expired
Same_reviewId_and_decision_replays_the_same_view()
Same_reviewId_replays_even_after_the_window_closed()                // Review Focus 5
Different_decision_or_reviewId_after_review_is_AlreadyReviewed()
Concurrent_reviews_produce_exactly_one_decision()       // 10 parallel ReviewAsync, mixed decisions and reviewIds: exactly one Reviewed, rest Replayed or AlreadyReviewed, final view matches the Reviewed one
Review_workflow_start_failure_fails_closed()            // Review Focus 4: throwing IMissionReviewWorkflow; humanApproval NOT_REQUESTED, not listed, ReviewAsync → NotAwaiting
Slot_is_released_while_waiting_for_review()             // MaxConcurrentMissions 1: a second Submit after the PASS completes is Accepted
List_has_only_awaiting_unexpired_newest_first_max_10()  // 12 PASS + 1 DENY + 1 reviewed + 1 expired → 10 items, descending AcceptedAt
List_marks_selfSubmitted_and_carries_no_identity()      // David's own mission → SelfSubmitted true; serialized JSON with ResponseJson contains neither oid
View_and_list_never_contain_reviewer_or_submitter_ids_or_reviewId()
```

Set `MaxConcurrentMissions` high where a test submits many missions.

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/MerlinOps.Tests --filter "MissionReviewServiceTests|CopilotDelegationTests"`
Expected: compile failure on `ReviewAsync`, `ListPendingReviews`, `ReviewWindowMinutes`.

- [ ] **Step 3: Implement**

`Mission` gains `Outcome`, `HumanApproval`, `ReviewExpiresAt`, `ReviewedAt`, `ReviewerRole`, `ReviewDecision?`, `ReviewId` (kept private, never in a view), `IPendingReview? Pending`, and `SemaphoreSlim ReviewLock`. In `RunAsync`, after `COMPLETED`: copy the report's outcome and approval; if the outcome is `AWAITING_HUMAN_REVIEW`, call `StartAsync`; on success set `HumanApproval = "REQUESTED"` and `ReviewExpiresAt = now + window`; on any exception leave `NOT_REQUESTED` (fail closed). Do this before the `finally` that releases the slot.

Expiry is lazy: a private `ExpireIfDue(mission)` under the mission lock sets `EXPIRED`/`REVIEW_EXPIRED` when `HumanApproval == "REQUESTED"` and `now >= ReviewExpiresAt`, then disposes `Pending`. Call it from `Find`, `ListPendingReviews` and `ReviewAsync`.

`ReviewAsync` under `ReviewLock`, in this order (the order is the contract):
1. not found → `NotFound`
2. `reviewer == mission.Actor` (ordinal-ignore-case) → `SelfReview`
3. already `APPROVED`/`REJECTED`: same `reviewId` and decision → `Replayed` with the view; otherwise `AlreadyReviewed`
4. `ExpireIfDue`; `EXPIRED` → `Expired`
5. `HumanApproval != "REQUESTED"` → `NotAwaiting`
6. `CompleteAsync(new(decision, options.OperatorRole))`; set outcome from its result, `HumanApproval` `APPROVED`/`REJECTED`, `ReviewedAt = now`, `ReviewerRole = options.OperatorRole`; dispose `Pending` → `Reviewed`. If `CompleteAsync` throws, leave the mission `REQUESTED` and rethrow (the route maps it to 500 without detail).

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/MerlinOps.Tests`
Expected: all pass, including the renamed delegation test and `TelemetryTests`.

- [ ] **Step 5: Commit**

```bash
git add src/MerlinOps.Api/CopilotDelegation.cs src/MerlinOps.Api/Program.cs tests/MerlinOps.Tests/MissionReviewServiceTests.cs tests/MerlinOps.Tests/CopilotDelegationTests.cs
git commit -m "feat(api): verified human review state, four-eyes and pending list for delegated missions"
```

### Task 4: Review and pending-list routes with the reviewer policy

**Files:**
- Modify: `src/MerlinOps.Api/CopilotDelegation.cs` (add `ReviewContract`, `DelegationReviewerRequirement`, `DelegationReviewerHandler`)
- Modify: `src/MerlinOps.Api/Program.cs` (policy, handler registration, two routes, extract the bounded body reader used by `POST /mission`)
- Test: `tests/MerlinOps.Tests/MissionReviewHttpTests.cs` (reuse `DelegationFactory`/`TestAuth`/`As(...)`: make `DelegationFactory` and `GateEvaluator` `internal` in `CopilotDelegationTests.cs` instead of copying them)

**Interfaces:**
- Consumes: Task 3 `ReviewAsync`, `ListPendingReviews`, `ReviewResultKind`.
- Produces:
  - `public static class ReviewContract { public static bool TryParse(JsonElement body, out (ReviewDecision Decision, string ReviewId) review, out string? error); }` — errors `BODY_NOT_OBJECT`, `UNKNOWN_FIELD`, `FIELD_NOT_STRING`, `INVALID_DECISION` (only exact `APPROVE`/`REJECT`), `INVALID_REVIEW_ID` (missing or length outside 8–80).
  - Policy `"CopilotDelegationReviewer"` = `RequireAuthenticatedUser()` + `DelegationReviewerRequirement` (actor present, `RequiredScope`, `OperatorRole`). No allow-list check.
  - `GET /api/integrations/copilot/missions/pending-review` → `200 PendingReviewList`.
  - `POST /api/integrations/copilot/mission/{missionId}/review` → `200 MissionView` (Reviewed, Replayed), `400 {error}`, `404`, `403 {error:"SELF_REVIEW_FORBIDDEN"}`, `409 {error:"NOT_AWAITING_REVIEW"|"REVIEW_EXPIRED"|"ALREADY_REVIEWED"}`. Body cap `DelegationContract.MaxBodyBytes`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory] Anonymous_is_401_on_both_routes(string method, string path)
[Theory] Missing_role_or_scope_is_403(string scopes, string roles)    // ("incident.evaluate",""), ("","MerlinOps.Operator")
[Theory] Body_is_strict(string json, string error)
// {"decision":"approve","reviewId":"rv-0000001"} → INVALID_DECISION   (Review Focus 1)
// {"decision":"Approve",...} → INVALID_DECISION; {"decision":"OK",...} → INVALID_DECISION
// {"decision":"APPROVE"} → INVALID_REVIEW_ID; {"decision":"APPROVE","reviewId":"short"} → INVALID_REVIEW_ID
// {"decision":"APPROVE","reviewId":"rv-0000001","extra":"x"} → UNKNOWN_FIELD; [] → BODY_NOT_OBJECT
Oversized_review_body_is_rejected()
Erika_submits_David_lists_and_approves_end_to_end()   // Erika: allow-listed, scope only; David: scope + MerlinOps.Operator. List has the mission with selfSubmitted false; review 200 APPROVED_NO_DEPLOYMENT; list now empty; Erika's GET shows APPROVED
Self_review_is_403_with_SELF_REVIEW_FORBIDDEN()      // David submits and reviews his own
Deny_mission_review_is_409_NOT_AWAITING_REVIEW()
Unknown_mission_review_is_404()
Second_different_review_is_409_ALREADY_REVIEWED_and_same_review_is_200()
Delegation_only_surface_serves_both_routes()        // publicSurface "DelegationOnly": anonymous 401 (not 404) on both
```

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test tests/MerlinOps.Tests --filter MissionReviewHttpTests`
Expected: 404s where 200/401/403 are expected.

- [ ] **Step 3: Implement the routes, contract and policy**

Map `ReviewResultKind` → status as in Interfaces. Reviewer ID = `DelegationClaims.Actor(user)!`. Responses with `DelegationContract.ResponseJson`. Route comment: a review is counted only here, after the token checks; chat text never approves.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test tests/MerlinOps.Tests`
Expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add src/MerlinOps.Api tests/MerlinOps.Tests
git commit -m "feat(api): review and pending-review routes behind operator role and scope"
```

### Task 5: Review telemetry

**Files:**
- Modify: `src/MerlinOps.Api/Telemetry.cs` (counter), `src/MerlinOps.Api/CopilotDelegation.cs` (`ReviewAsync`, `Record`)
- Test: `tests/MerlinOps.Tests/TelemetryTests.cs`

**Interfaces:**
- Produces: span `merlinops.mission.review` (parent = caller's `Activity.Current`), tags `merlinops.mission.id`, `merlinops.review.decision` (`APPROVE`/`REJECT`), `merlinops.review.result` (the `ReviewResultKind` in SCREAMING_SNAKE: `REVIEWED`, `REPLAYED`, `SELF_REVIEW`, `NOT_AWAITING`, `EXPIRED`, `ALREADY_REVIEWED`, `NOT_FOUND`), `merlinops.outcome`, `merlinops.human_approval`, `merlinops.cloud_writes_enabled=false`. Counter `MerlinOpsTelemetry.Reviews` named `merlinops.mission.reviews`, tags decision and result only. `merlinops.mission.evaluate` keeps its tags; `human_approval` is the mission's value (`REQUESTED` for PASS).

- [ ] **Step 1: Write the failing tests**

```csharp
Review_span_joins_the_caller_trace_and_carries_no_identity()   // tags exactly the allow-list above; no tag value equals either oid or the reviewId
Self_review_is_recorded_without_identity()                     // result SELF_REVIEW
Pass_evaluation_span_tags_human_approval_REQUESTED()
Review_counter_is_tagged_by_decision_and_result_only()
```

- [ ] **Step 2: Run to verify they fail** — `dotnet test tests/MerlinOps.Tests --filter TelemetryTests`; expected: no `merlinops.mission.review` span.

- [ ] **Step 3: Implement** — wrap `ReviewAsync` in the span; set tags once the result is known; record the counter.

- [ ] **Step 4: Run** — `dotnet test tests/MerlinOps.Tests`; expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add src/MerlinOps.Api tests/MerlinOps.Tests/TelemetryTests.cs
git commit -m "feat(api): review span and counter without identities"
```

### Task 6: Contract and connector 0.4.0

**Files:**
- Modify: `contracts/copilot-delegation.openapi.yaml`, `copilot-studio/connector/apiDefinition.swagger.json`, `copilot-studio/connector/README.md`
- Test: `tests/MerlinOps.Tests/ConnectorDefinitionTests.cs`

**Interfaces:**
- Consumes: Tasks 3–4 records and routes.
- Produces: `info.version` `0.4.0` in both files. Swagger definitions `ReviewRequest` (`decision` enum `APPROVE`,`REJECT`; `reviewId` 8–80; `required` both; `additionalProperties: false`), `PendingReviewView`, `PendingReviewList`, `MissionView` with the three new properties (`x-nullable`, timestamps plain strings like the others) and `humanApproval` description listing the five values. `ReviewMission` responses `200, 400, 401, 403, 404, 409`; `ListPendingReviews` responses `200, 401, 403`. Both with `x-ms-summary`/descriptions in English saying an approval deploys nothing and only the API decides whether a review counts. OpenAPI: same paths with `security: MerlinOpsOAuth: [incident.evaluate]` and a description of the operator-role and four-eyes rules; drop "NOT DEPLOYED" wording only where it is no longer true.

- [ ] **Step 1: Write the failing tests**

```csharp
Operations_match_the_delegation_routes_and_status_codes()   // extend: ListPendingReviews ["200","401","403"], ReviewMission ["200","400","401","403","404","409"]
Review_request_schema_mirrors_the_strict_contract()        // properties [decision, reviewId], enum [APPROVE, REJECT], 8/80
Response_schemas_match_the_api_records()                   // extend: PendingReviewView, PendingReviewList, MissionView
Contract_and_connector_share_version_0_4_0()               // reads both files; yaml via regex "version: 0.4.0"
Timestamps_are_plain_strings()                             // extend to reviewedAt, reviewExpiresAt, PendingReviewView timestamps
```

- [ ] **Step 2: Run to verify they fail** — `dotnet test tests/MerlinOps.Tests --filter ConnectorDefinitionTests`.

- [ ] **Step 3: Edit both definitions and the connector README** (README: new operations, that `ReviewMission` must be added with "ask the user to confirm", and that 0.4.0 needs a redeploy before the connector update).

- [ ] **Step 4: Run** — `dotnet test tests/MerlinOps.Tests`; expected: all pass, including `No_real_identifiers_hosts_or_secrets_are_committed`.

- [ ] **Step 5: Commit**

```bash
git add contracts copilot-studio/connector tests/MerlinOps.Tests/ConnectorDefinitionTests.cs
git commit -m "feat(contract): 0.4.0 with ListPendingReviews and ReviewMission"
```

### Task 7: Developer docs and agent spec

**Files:**
- Modify: `docs/security.md` (new "Human review" section), `copilot-studio/agent.spec.yaml`, `copilot-studio/live-connection.md` (new section "Human review tools — prepared, not applied"), `docs/architecture.md` (review row), `docs/feature-opportunities-2026-12.md` (implemented-locally note for rec 4), `docs/status.md` (Spanish entry at the top)

- [ ] **Step 1: Write the docs**

`security.md`: the review is counted only by the API after token, scope, role, four-eyes and window checks; four-eyes compares object IDs per account and relies on only David holding `MerlinOps.Operator`; **granting that role to any presenter account, including either of Érika's two accounts, breaks per-person four-eyes**; pending reviews are in memory and a restart loses them; an approval deploys nothing; update "Known gaps" (verified human approval: implemented locally, not deployed). `agent.spec.yaml`: the two tools, `ReviewMission` with confirmation, `reviewId` as `rv-<8 hex>`, and the instruction rules from spec step 4. `status.md`: local only, test counts from Task 8's run, nothing redeployed, pending cloud steps listed.

- [ ] **Step 2: Run the docs check**

Run: `python tools/check_docs.py`
Expected: exit 0.

- [ ] **Step 3: Commit**

```bash
git add docs copilot-studio
git commit -m "docs: human review from Teams, four-eyes scope and local status"
```

### Task 8: Evaluation evidence (recommendation 3)

**Files:**
- Create: `tools/sanitize_evaluation.py`, `tools/tests/test_sanitize_evaluation.py`, `copilot-studio/evaluation/README.md`
- Create after the owner's export: `copilot-studio/evaluation/test-set.csv`, `copilot-studio/evaluation/run-v1-published.csv`, `copilot-studio/evaluation/run-v2-draft.csv`

**Interfaces:**
- Produces: `python tools/sanitize_evaluation.py <input.csv> <output.csv> [--keep COLUMN ...]` — keeps an allow-list of columns (default: question, expected response, actual response, test method, result, score), replaces emails, GUIDs, URLs and bearer/JWT-like strings with `[REDACTED_*]`, and exits non-zero without writing when a critical pattern (private key, `client_secret=`, `access_token=`) remains. Header names are matched case-insensitively.

- [ ] **Step 1: Write the failing tests** (same style as `tools/tests/test_sanitize_replay.py`)

```python
def test_drops_unknown_columns(): ...
def test_redacts_email_guid_url_and_jwt(): ...
def test_fails_closed_on_critical_secret_and_writes_nothing(): ...
def test_header_match_is_case_insensitive(): ...
```

- [ ] **Step 2: Run** — `python -m pytest tools/tests/test_sanitize_evaluation.py -q`; expected: fails, module missing.

- [ ] **Step 3: Implement the sanitizer and the README** (date 2026-12-09, v1 published vs v2 draft, 4/5 each with "Comparar significado" threshold 70, what that method measures, that v1 sends unrequested missions, that a pass rate is evidence and not approval, that results come from Copilot Studio which deletes them after 89 days, and that the export was sanitized with this tool and reviewed by a person).

- [ ] **Step 4: Run** — `python -m pytest tools/tests -q`; expected: all pass.

- [ ] **Step 5: Stop and ask the owner** to export the test set and both run results as CSV from Copilot Studio (read-only) to a local path outside the repo. Sanitize each into `copilot-studio/evaluation/`, read every output row, and confirm no names, emails, tenant or environment identifiers remain. If the owner has not exported yet, commit the tool and README now and leave the CSVs as a listed pending item.

- [ ] **Step 6: Run the full local gate and commit**

Run: `dotnet test tests/MerlinOps.Tests -c Release`, `dotnet run --project src/MerlinOps.AgentFrameworkAdapter/MerlinOps.AgentFrameworkAdapter.csproj -c Release`, `python -m pytest tools/tests -q`, `python tools/check_docs.py`
Expected: all green. Put the counts in the `status.md` entry from Task 7.

```bash
git add tools copilot-studio/evaluation docs/status.md
git commit -m "feat(eval): sanitized Copilot Studio evaluation evidence"
```

Then push and open the PR (base `feat/maf-telemetry-streaming` until #62 merges), with the local evidence and "nothing deployed" in the description.

---

## Part B — Cloud steps (each one: ask, wait for "sí", do, record evidence)

Before each task: confirm the tenant is the designated development tenant (`az account show`, read-only) and ask the owner for that specific action. Record evidence in `docs/live-hosting.md` or `copilot-studio/live-connection.md` without identifiers. If anything fails, stop and report; do not improvise a workaround.

### Task 9: Redeploy the API with contract 0.4.0

- [ ] Run `tools/deploy-merlinops-api.ps1` in plan mode (read-only) and show the plan.
- [ ] After confirmation: `tools/deploy-merlinops-api.ps1 -Apply` from the PR head commit.
- [ ] Expected: smoke test passes; `GET /api/integrations/copilot/missions/pending-review` anonymous → 401 (not 404).

### Task 10: Update the custom connector to 0.4.0

- [ ] After confirmation: update as done for 0.3.1 (`pac connector update`), keeping the federated credential and the redirect.
- [ ] Expected: the connector test tab shows `ListPendingReviews` and `ReviewMission`; David's connection still works for `GetMission`.

### Task 11: Add the two tools to "MerlinOps Aprendiz (Upgraded)"

- [ ] After confirmation: add `ListPendingReviews` and `ReviewMission` with end-user credentials; `ReviewMission` with "ask the user to confirm before running".
- [ ] **Stop condition:** if that confirmation option does not exist for custom connector tools on this agent, stop before publishing and report to the owner. Never claim a confirmation that does not exist.

### Task 12: Update the agent instructions and publish

- [ ] After confirmation: apply the instruction rules from `copilot-studio/agent.spec.yaml` (Task 7).
- [ ] Test in the test pane with David's connection: list, approve, the confirmation prompt appears.
- [ ] After a separate confirmation: publish to Teams + Microsoft 365 Copilot.

### Task 13: Verify in Teams

- [ ] Érika submits PASS → David lists it → approves → `APPROVED_NO_DEPLOYMENT`.
- [ ] Érika lists or approves → 403. David approves a mission he submitted → 403 `SELF_REVIEW_FORBIDDEN`, and the list marks it `selfSubmitted`. Approving a DENY → 409.
- [ ] Check that David's connector token carries the `roles` claim (Application Insights or API logs, without logging the token). **Stop condition:** if missing, stop and report; fixing it is an Entra change needing confirmation.
- [ ] Application Insights shows `merlinops.mission.review` without identities.
- [ ] Record the evidence, then add a Spanish entry to `docs/status.md`.

---

## Part C — Slides and runbook (only after Task 13 passes)

### Task 14: Tell the approval on stage

**Files:**
- Modify: `slides/slides.md` (#11 `.approval-note` and notes, #5 footnote and notes), `docs/demo-runbook.md` (Act 2 beat, #11), `slides/tests/conference-narrative.test.mjs`, `slides/e2e/mission.spec.ts`, `docs/status.md`

If Task 13 did not pass, skip this task: the slides keep "No incluida en esta demo".

- [ ] **Step 1: Update the tests first** — narrative test and E2E expect the new #11 note (real approval by David from Teams, `APPROVED_NO_DEPLOYMENT`, "PASS no es aprobación" kept) and #5 footnote without "aprobación humana". A capture of the approval appears only as "CAPTURA PENDIENTE" until it exists.
- [ ] **Step 2: Run** — in `slides/`: `npm test`; expected: the new assertions fail.
- [ ] **Step 3: Edit slides and runbook** — Act 2: after the DENY, Érika asks for the PASS mission (`incident-improvement`) **(borrador)**; David, in his own Teams chat on the projector, asks «¿qué tengo pendiente de aprobar?», says «apruébala», confirms; the agent reads `APPROVED_NO_DEPLOYMENT` and that nothing is deployed. Fallback: if a tool fails, David reads the PASS and says it waits for him; no simulated approval. Add the 403/409 rows to the fallback table.
- [ ] **Step 4: Run** — in `slides/`: `npm test`, `npm run build`, `npx playwright test`; expected: all pass.
- [ ] **Step 5: Commit**

```bash
git add slides docs/demo-runbook.md docs/status.md
git commit -m "feat(slides): real human approval from Teams in act 2 and #11"
```
