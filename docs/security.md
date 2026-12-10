# Security and privacy boundaries

Threats, mitigations and the tests behind them: [threat model](threat-model.md).

- **Cloud:** Azure changes are made only in the owner-designated development tenant and subscription, with the owner's explicit confirmation for each action ([status](status.md#safety-commitment)). Terraform is inert by default, and CI does not run apply.
- **LIVE:** partial and limited to the development tenant: the hosted API exposes only `/health` and the Entra-protected delegation route (scope plus user allow-list), its missions cannot write to the cloud, and its Foundry model only explains decisions ([hosting](live-hosting.md)). Do not add publicly callable model/Foundry/Teams/Azure mutation endpoints without Entra authentication, audience/issuer validation, backend RBAC, policy and human approval.
- **Public data:** versioned synthetic fixtures. Authentic events require automatic minimization, secret/PII scanning, integrity review and human approval before GitHub publication.
- **Policy:** fail closed on missing guardrails; critical-risk proposals must not continue to an approval or deployment event.
- **Human approval:** approval.simulated is solely a presentational marker and never an authorization token.
- **Secrets:** no access keys, bearer tokens, client data, private prompts or raw telemetry in this public repository.
- **Model risks:** prompt-injection mitigations, least-privilege tools, allowlists and output validation must be added before external tool use.
- **Known gaps:** backend RBAC beyond the allow-list, OPA/Rego production controls, Azure Policy, verified human approval and production-grade telemetry redaction remain planned. In place since 2026-12-09: Entra token validation on the hosted API (negative tests run the real JwtBearer handler with locally minted tokens: `JwtValidationTests`), a managed identity for Foundry and an OpenTelemetry export to Application Insights without user or correlation data in its tags.

The local simulation API is not a hardened public service. Do not internet-expose it with expanded capabilities.
