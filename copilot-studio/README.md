# Copilot Studio agent lifecycle — source-controlled, no cloud changes

**Goal:** MerlinOps in the owner's existing development Copilot Studio environment delegates a task to the protected .NET 10 Microsoft Agent Framework service over **A2A** if the environment supports the required authentication. Otherwise use a review-approved OAuth2-protected REST tool based on [the OpenAPI design contract](../contracts/copilot-delegation.openapi.yaml).

El [hosting de la demo real](../docs/live-hosting.md) describe la API desplegada para esa conexión. El [diseño del primer corte](../docs/copilot-studio-integration-design.md) documenta la decisión A2A/REST, el contrato de evaluación y las pruebas necesarias antes de conectar el entorno.

This directory describes **app-level declarative configuration**. It is NOT an Azure Terraform provider resource: Power Platform Copilot Studio agent topics, instructions, knowledge, actions, channel bindings and solution components are not created by the AzureRM/AzAPI control-plane resources in `../infra/`.

## Deployment ownership — no drift

- `../infra/`: Terraform for infrastructure: Foundry accounts/projects/model deployments, optional monitoring and optional infrastructure host. Existing `ai-omniroute-dev` is reused in read-only reference mode unless owner authorizes new resources or ownership transfer.
- `agent.spec.yaml`: reviewed **design contract**, not an importable Copilot Studio agent definition. Do not describe this as a runnable agent.
- **Native source of truth after environment capability validation:** export a Copilot Studio solution with Power Platform CLI (`pac`) or use the preview `msagent` CLI to obtain actual supported agent definition files. Commit exported definitions after sanitization; deploy only after explicit approval.
- Never commit tenant IDs, environment names, connection references, tokens or user/organization-specific endpoints to the public repository. Keep secrets in an approved vault or secure deployment variables.

## Controlled deployment process

1. Verify the selected environment's capabilities, licensing, connector support, and applicable A2A/REST authentication model without modifying it.
2. Confirm the MAF HTTPS hosting endpoint and authenticated service-to-service trust. **Localhost is not a production A2A endpoint**, and no public unauthenticated staging URL is acceptable.
3. Author the native Copilot Studio agent/solution definition in the existing dev environment as a separately approved change.
4. Export the supported agent/solution representation, review the Git diff, test a safe synthetic incident, validate correlation, and record actual usage with cost boundaries.
5. Promote through managed solutions or approved CLI deployment. Some Copilot Studio settings require specific post-deployment configuration and are not solution-aware.
6. Keep the projector UI read-only; Érika's approval is a distinct authenticated backend operation, never a Copilot text instruction.

## References
- [Copilot Studio ALM with solutions, GitHub Actions and Power Platform pipelines](https://learn.microsoft.com/en-us/microsoft-copilot-studio/guidance/alm)
- [Copilot Studio CLI preview, source-controlled agent definitions](https://learn.microsoft.com/en-us/microsoft-365/copilot-managed-runtime/developer/agents/cli/)
- [Compatibility matrix: REST connector, A2A, Agents SDK client and harnesses](../docs/copilot-studio-compatibility.md)
- [Official A2A external agents in Copilot Studio](https://learn.microsoft.com/en-us/microsoft-copilot-studio/agents-experience/add-agent-to-agent)

**Status (2026-12-09): the migrated agent "MerlinOps Aprendiz (Upgraded)" calls the hosted MerlinOps API through the REST fallback and is published to Teams + Microsoft 365 Copilot. Since 2026-12-09 Érika can also edit it and organisation-wide use access is on.** PASS and DENY missions were verified with one presenter's connection from the test pane, Microsoft 365 Copilot and Teams; Érika's connection is pending ([runbook](live-connection.md)). The decision is made by the deterministic policy on synthetic data; since 2026-12-09 the hosted API also asks a Foundry model to explain it, and the agent shows that explanation labelled as model-generated. The classic Mode B agent "MerlinOps · Aprendiz" was deleted on 2026-12-09 ([record](mode-b-agent.md)). No A2A delegation exists.

**Custom connector (imported 2026-12-09):** a Power Platform [custom connector](connector/) for the REST fallback (`SubmitMission`, `GetMission`; OAuth with Entra, end-user credentials, no client secret) and the [live connection runbook](live-connection.md). Every step that changes Entra or Copilot Studio is marked 🔒 and needs the owner's confirmation. The connector definition is checked against the API contract by `ConnectorDefinitionTests`.
