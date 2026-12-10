# MerlinOps Delegation custom connector

Power Platform custom connector for the MerlinOps delegation API. `apiDefinition.swagger.json` is derived from `contracts/copilot-delegation.openapi.yaml` (contract 0.4.0). The host is a placeholder: set the real host at import time and never commit it, together with tenant IDs, subscription IDs, environment names or connection references.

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
- In Copilot Studio, add `ReviewMission` as a tool configured to **ask the user to confirm** before it runs. Do not let the agent call it without that confirmation.

## Rollout order for 0.4.0

0.4.0 is implemented locally and not deployed. The API must be redeployed before the connector is updated, otherwise the new operations call routes that do not exist. Both steps need explicit owner confirmation for that specific action.
