# Security and privacy boundaries

Threats, mitigations and the tests behind them: [threat model](threat-model.md).

- **Cloud:** Azure changes are made only in the owner-designated development tenant and subscription, with the owner's explicit confirmation for each action ([status](status.md#safety-commitment)). Terraform is inert by default, and CI does not run apply.
- **LIVE:** partial and limited to the development tenant: the hosted API exposes only `/health` and the Entra-protected delegation route (scope plus user allow-list), its missions cannot write to the cloud, and its Foundry model only explains decisions ([hosting](live-hosting.md)). Do not add publicly callable model/Foundry/Teams/Azure mutation endpoints without Entra authentication, audience/issuer validation, backend RBAC, policy and human approval.
- **Public data:** versioned synthetic fixtures. Authentic events require automatic minimization, secret/PII scanning, integrity review and human approval before GitHub publication.
- **Policy:** fail closed on missing guardrails; critical-risk proposals must not continue to an approval or deployment event.
- **Human approval:** approval.simulated is solely a presentational marker and never an authorization token.
- **Human review (implemented locally, not deployed):** a delegated PASS mission waits in a review workflow and is counted as reviewed only by the API, after token, `incident.evaluate` scope, `MerlinOps.Operator` role, four-eyes and a 30-minute window (`MerlinOps:CopilotDelegation:ReviewWindowMinutes`). A DENY mission never reaches a review. The model, the agent's instructions, a chat message or a relayed flow result cannot make a review count. An approval is `APPROVED_NO_DEPLOYMENT`: it deploys nothing. The mission view, telemetry and logs carry no reviewer identity, review ID or token.
  - **Four-eyes scope:** the API compares the reviewer's Entra object ID with the submitter's, per account, and requires the `MerlinOps.Operator` role, which is assigned only to David ([presenter access](live-hosting.md#presenter-access-2026-12-09)); the `roles` claim has not yet been verified in a connector token. Érika has two accounts (member and guest), so the comparison is per account, not per person. **Granting `MerlinOps.Operator` to any presenter account, including either of Érika's two accounts, breaks per-person four-eyes.** Do not grant it.
  - **Fail closed:** if the review workflow cannot start or complete (15 s server-side budget), the mission keeps `AWAITING_HUMAN_REVIEW` with `humanApproval: NOT_REQUESTED`, is not listed and cannot be reviewed; a new mission is needed.
  - **In memory:** pending reviews and the workflow checkpoint live in the API process, so a restart loses them.
  - **Not on the local Slidev API:** it has no authentication, so an approval there could not be verified.
- **Secrets:** no access keys, bearer tokens, client data, private prompts or raw telemetry in this public repository.
- **Model risks:** prompt-injection mitigations, least-privilege tools, allowlists and output validation must be added before external tool use.
- **Known gaps:** general backend RBAC (the review route is already role-gated), OPA/Rego production controls, Azure Policy, production-grade telemetry redaction remain planned. Verified human approval is implemented locally and not deployed; see above. In place since 2026-12-09: Entra token validation on the hosted API (negative tests run the real JwtBearer handler with locally minted tokens: `JwtValidationTests`), a managed identity for Foundry and an OpenTelemetry export to Application Insights without user or correlation data in its tags.

The local simulation API is not a hardened public service. Do not internet-expose it with expanded capabilities.
