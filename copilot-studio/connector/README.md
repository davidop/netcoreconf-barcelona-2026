# MerlinOps Delegation custom connector

Power Platform custom connector for the MerlinOps delegation API. `apiDefinition.swagger.json` is derived from `contracts/copilot-delegation.openapi.yaml` (contract 0.4.0; connector 0.4.1 changes descriptions only). The host is a placeholder: set the real host at import time and never commit it, together with tenant IDs, subscription IDs, environment names or connection references.

## Operations

| Operation | Route | Notes |
| --- | --- | --- |
| `SubmitMission` | `POST /api/integrations/copilot/mission` | Delegates the synthetic evaluation of INC-2042. |
| `GetMission` | `GET /api/integrations/copilot/mission/{missionId}` | Status, decision, outcome and human approval state. |
| `ListPendingReviews` | `GET /api/integrations/copilot/missions/pending-review` | Missions awaiting human review. Needs the `incident.evaluate` scope and the `MerlinOps.Operator` role. Added in 0.4.0. |
| `ReviewMission` | `POST /api/integrations/copilot/mission/{missionId}/review` | Body `{ "decision": "APPROVE" \| "REJECT", "reviewId": "<8-80 chars>" }`. Same scope and role; the reviewer cannot be the submitter. Added in 0.4.0. |

## Review rules

- An approval deploys nothing: it is recorded as `APPROVED_NO_DEPLOYMENT`. A technical PASS is not an approval.
- Only the API decides whether a review counts (role, four-eyes, review window, mission state). Errors: `SELF_REVIEW_FORBIDDEN` (403), `NOT_AWAITING_REVIEW`, `REVIEW_EXPIRED` and `ALREADY_REVIEWED` (409).
- The demo agent's harness has no *ask the user to confirm* setting for custom connector tools. The agent's instructions make it repeat the mission and the decision and ask «¿Lo confirmas?» before `ReviewMission`. That is model behavior, not a control: the API enforces the rules above ([runbook](../live-connection.md#human-review-tools)).

## Rollout

- **0.4.0** (2026-12-10, owner-confirmed): the API was redeployed first, then the connector updated, so the new operations never called missing routes.
- **0.4.1** (prepared, not applied): description text only, no route or schema change. Updating the connector needs explicit owner confirmation; tools already added to an agent may keep the description they were added with, so check the tool's description in the agent after the update.
