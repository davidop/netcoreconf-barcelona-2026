<p align="center"><img src="assets/banners/social-preview.png" alt="MerlinOps — El aprendiz de agente. Magia, telemetría y gobernanza bajo control. .NET 10, Agent Framework, Copilot Studio y Foundry. NetCoreConf Barcelona 2026, Érika Cepeda y David Oliva Paredes" width="100%"/></p>
<p align="center">
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml"><img alt="Browser E2E" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml"><img alt="Pages" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml/badge.svg"/></a>
<img alt="MIT original code" src="https://img.shields.io/badge/code-MIT-2563eb?style=flat-square"/>
<img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square"/>
<img alt="SIMULATED and REPLAY" src="https://img.shields.io/badge/demo-SIMULATED%20%2B%20REPLAY-0891b2?style=flat-square"/>
</p>

# MerlinOps · El aprendiz de agente

**English** | [Español](docs/README.es.md)

Welcome to **MerlinOps**, the demo behind *El aprendiz de agente*, a 45-minute talk by **Érika Cepeda** and **David Oliva Paredes** at **NetCoreConf Barcelona 2026**. It shows how to improve, measure and govern an AI agent workflow with **Microsoft Agent Framework (.NET 10)**, **Copilot Studio** and **Microsoft Foundry**.

When teams hand work to AI agents, the first answer is rarely the hard part. The hard part is proving that a new version is really better, stopping a change that breaks policy before anyone approves it, and getting back to a known good state when quality drops late. **An AI recommendation is not permission to change anything.**

MerlinOps coordinates four Guardians (Telemetry, FinOps, Quality and Governance) over one synthetic incident. Érika, the apprentice, proposes and runs an improvement to MerlinOps' own incident workflow; David, as Merlín, demands the evidence, reveals the policy **DENY** and checks the rollback. Every result carries its provenance: **LIVE**, **REPLAY** or **SIMULATED**.

<br/>

<div align="center">

[**SOLUTION OVERVIEW**](#solution-overview) \| [**QUICK START**](#quick-start) \| [**TALK SCENARIO**](#talk-scenario) \| [**SUPPORTING DOCUMENTATION**](#supporting-documentation)

<a href="https://davidop.github.io/netcoreconf-barcelona-2026/"><strong>▶ ABRIR PRESENTACIÓN INTERACTIVA</strong></a>

</div>
<br/>

> [!IMPORTANT]
> **Community sample — not an official Microsoft repository.** Out of the box, this project does **not** deploy to Azure, call Foundry models or connect to Copilot Studio; the owner's partial LIVE setup in a development tenant is described below and in [docs/status.md](docs/status.md). A human review approves or rejects a mission but never deploys anything, and no real rollback is ever performed. Public demo data is explicitly **SIMULATED** or **REPLAY**. Azure creation and modification remain prohibited without separate explicit authorization.

> [!NOTE]
> **Responsible AI:** if you build on this sample, you are responsible for assessing its risks for your use and for complying with the laws and standards that apply to you. Read the [transparency FAQ](docs/transparency-faq.md) and Microsoft's transparency documentation for [Azure OpenAI in Foundry Models](https://learn.microsoft.com/azure/foundry/responsible-ai/openai/transparency-note), [Copilot Studio](https://learn.microsoft.com/microsoft-copilot-studio/responsible-ai-overview) and [Agent Framework](https://github.com/microsoft/agent-framework/blob/main/TRANSPARENCY_FAQ.md).

<br/>

## Solution overview

The current working slice is a local **.NET 10 API** that runs a real **Microsoft Agent Framework (MAF)** workflow graph: parallel delegation to four deterministic Guardians, a fail-closed YAML policy, a SQLite snapshot and SSE events (or a synthetic Replay) shown in **Slidev Mission Control**. In the owner's development tenant, the same decision core also runs on **Azure Container Apps** behind **Microsoft Entra ID**: a published **Copilot Studio** agent sends missions to it through a custom connector, and a **Foundry** model (`gpt-5-mini`) explains each decision without making it. The data is always **synthetic**. The verified state lives in [docs/status.md](docs/status.md); where this README and `status.md` disagree, `status.md` wins.

### Solution architecture

|![MerlinOps stack on 2026-12-10: Slidev and the API run locally; the shared .NET 10 decision core turns DENY into BLOCKED and PASS into AWAITING_HUMAN_REVIEW; Azure Container Apps hosts the API behind Microsoft Entra ID, with telemetry in Application Insights; the published Copilot Studio agent calls the API through the custom connector from Teams and Microsoft 365 Copilot; a Foundry model explains each decision but does not make it; a dashed line leads from AWAITING_HUMAN_REVIEW to the human review, with four eyes and no deployment, verified only from the Copilot Studio test pane, with Teams pending](assets/diagrams/merlinops-stack.png)|
|---|

State on 2026-12-10: solid lines work today; the dashed line (human review) works but is verified only from the Copilot Studio test pane, with Teams pending. Labels are in Spanish; the [HTML version](assets/diagrams/merlinops-stack.html) carries a full text description.

### Agentic architecture

A mission enters from Mission Control (local) or from the Copilot Studio agent (hosted API). MAF fans out to the four Guardians; the policy gate turns their results into a decision. **DENY becomes `BLOCKED`. PASS becomes `AWAITING_HUMAN_REVIEW`, never an approval.** On the hosted API, a Foundry model explains the decision afterwards. A delegated PASS then waits up to 30 minutes for a **human review**: someone with the `MerlinOps.Operator` role, other than whoever submitted it, approves or rejects it through the Copilot Studio agent, and an approval deploys nothing. This review is verified from the agent's test pane; verification in Teams is pending.

~~~mermaid
flowchart TB
  CS["Copilot Studio agent<br/>Teams · Microsoft 365 Copilot"] -->|custom connector · Entra ID| API["MerlinOps API<br/>.NET 10"]
  UI["Slidev Mission Control"] -->|REST / SSE| API
  API --> MAF["MAF workflow graph"]
  MAF --> T["Telemetry Guardian"] & F["FinOps Guardian"] & Q["Quality Guardian"] & G["Governance Guardian"]
  T & F & Q & G --> Gate{"Fail-closed<br/>YAML policy"}
  Gate -->|DENY| B["BLOCKED"]
  Gate -->|PASS| A["AWAITING_HUMAN_REVIEW"]
  B & A -.->|explains, never decides| FM["Foundry model<br/>hosted API only"]
  A -->|REQUESTED · 30 min| H{"Human review · four eyes<br/>Copilot Studio agent"}
  H -->|APPROVE| AP["APPROVED_NO_DEPLOYMENT<br/>nothing is deployed"]
  H -->|REJECT| RJ["REJECTED"]
~~~

More views (C4 context, execution modes, approval sequence, trust boundaries) are in the [six architecture diagrams](docs/diagrams/README.md).

### Technology at a glance

<table><tr>
<td align="center"><img src="assets/brand/microsoft-mark.svg" alt="Microsoft ecosystem mark" height="42"/><br/><sub>Microsoft ecosystem</sub></td>
<td align="center"><img src="assets/brand/dotnet.svg" alt=".NET" height="42"/><br/><sub>.NET 10</sub></td>
<td align="center"><img src="assets/brand/azure.svg" alt="Azure" height="42"/><br/><sub>Azure (dev tenant)</sub></td>
<td align="center"><img src="assets/brand/github.svg" alt="GitHub" height="42"/><br/><sub>GitHub Actions</sub></td>
<td align="center"><img src="assets/brand/vue.svg" alt="Vue" height="42"/><br/><sub>Slidev / Vue</sub></td>
<td align="center"><img src="assets/brand/terraform.svg" alt="Terraform" height="42"/><br/><sub>Terraform (opt-in)</sub></td>
</tr></table>

### Additional resources

- [Microsoft Agent Framework documentation](https://learn.microsoft.com/en-us/agent-framework/)
- [Microsoft Copilot Studio documentation](https://learn.microsoft.com/en-us/microsoft-copilot-studio/)
- [Microsoft Foundry documentation](https://learn.microsoft.com/en-us/azure/ai-foundry/)
- [Azure Container Apps documentation](https://learn.microsoft.com/azure/container-apps/)
- [OpenTelemetry with Azure Monitor Application Insights](https://learn.microsoft.com/azure/azure-monitor/app/opentelemetry-enable)
- [Slidev](https://sli.dev/)

### Key features

<details open>
  <summary>Click to learn more about the key features this demo shows</summary>

  - **Evidence before applause** <br/>
  v1 and v2 of the incident workflow run against the same versioned synthetic incident: **9 counted local tool calls vs 4**, with the measured local elapsed time and the full evidence trace. Counts are local tool operations, not Azure API calls.

  - **Policy as code that fails closed** <br/>
  A retry budget above policy gets a deterministic backend **DENY** before any human-approval or deployment event. A critical policy or a missing latency blocks approval.

  - **Verified local rollback** <br/>
  After a synthetic late regression, the on-disk **local** workflow manifest is restored to v1 and checked with SHA-256.

  - **The model explains, it never decides** <br/>
  On the hosted API, a Foundry model explains the deterministic decision. A hostile model answer cannot turn a DENY into an approval (covered by tests).

  - **Human review with four eyes** <br/>
  A delegated PASS waits for a person with the reviewer role, never the one who submitted it, to approve or reject it from the Copilot Studio agent. An approval is `APPROVED_NO_DEPLOYMENT`: it records a decision and deploys nothing. Verified from the agent's test pane; Teams pending.

  - **Provenance on every result** <br/>
  Mission Control labels each result **LIVE**, **REPLAY** or **SIMULATED**. Model explanations report only the token counts in the model response; cost is never estimated or measured.

  - **Observable by design** <br/>
  MAF workflows and the Foundry explainer emit OpenTelemetry spans; each mission's `traceId` finds it in Application Insights when a connection string is set. Spans never carry users, prompts or model text.

  - **Accessible presentation** <br/>
  An accessible static fallback for the 3D scenes; keyboard access, text equivalents for 3D and telemetry and reduced motion are audit priorities. WCAG 2.2 AA is a target, [not a conformance claim](ACCESSIBILITY.md).

</details>

<br/>

## Quick start

### Open a ready-made dev environment

The repository ships a [dev container](.devcontainer/devcontainer.json) with the same Linux toolchain as CI: .NET 10 SDK, Node.js 22 with Playwright Chromium, Python 3.12 with the pinned APM CLI, PowerShell 7, Terraform 1.10.5, Azure CLI and GitHub CLI. It behaves the same on Windows, macOS (Intel and Apple Silicon) and in the cloud, so nobody has to install six toolchains by hand.

| [![Open in GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/davidop/netcoreconf-barcelona-2026?quickstart=1) | [![Open in Dev Containers](https://img.shields.io/static/v1?style=for-the-badge&label=Dev%20Containers&message=Open&color=blue&logo=visualstudiocode)](https://vscode.dev/redirect?url=vscode://ms-vscode-remote.remote-containers/cloneInVolume?url=https://github.com/davidop/netcoreconf-barcelona-2026) |
|---|---|
| Runs in the cloud; nothing to install. | Needs Docker (Docker Desktop, Rancher Desktop or OrbStack) and VS Code with the Dev Containers extension. Clones into a container volume, which is faster than a Windows or macOS folder. |

> [!NOTE]
> The dev container is for development and tests. Present the talk from the rehearsed local setup in the [presenter runbook](docs/demo-runbook.md).
>
> It never signs in to Azure and does not mount your host credentials. For LIVE work, run `az login --tenant <your-dev-tenant> --use-device-code` inside the container.
>
> The API accepts browser calls only from `http://localhost:3030`. In Codespaces, open the codespace in VS Code desktop to run the live slides against the local API; the browser editor still shows the synthetic Replay. Keep forwarded ports **private**.

### Run it locally — no Azure subscription needed

**Prerequisites:** .NET 10 SDK, Node.js 22+, npm. No Azure credentials, Foundry API keys or Copilot Studio tenant are required for local execution.

~~~bash
git clone https://github.com/davidop/netcoreconf-barcelona-2026.git
cd netcoreconf-barcelona-2026

# Terminal 1 — .NET 10 local API
dotnet run --project src/MerlinOps.Api
~~~

~~~bash
# Terminal 2 — interactive slides
cd slides
npm install
npm run dev
~~~

Or start both with one command through the local Aspire AppHost, after `npm ci` in `slides/` once: `dotnet run --project src/MerlinOps.AppHost`. It also starts the Aspire dashboard (open the login URL printed in the console) with the API's traces and a `preflight` resource you start with ▶ ([Aspire dashboard](docs/aspire-dashboard.md)). Do not combine it with the two terminals above: they use the same ports.

Open **Mission Control (slide 11)** for synthetic Replay. Open **the incident self-improvement scene (slide 12)**, where Érika runs the improvement and Merlín (David) checks it, for the real local MAF v1/v2 comparison. The local API is required for executable tests; public Pages is read-only Replay.

~~~bash
curl -X POST http://localhost:5080/api/incident/compare \
  -H 'Content-Type: application/json' \
  -d '{"caseId":"incident-improvement"}'

dotnet test tests/MerlinOps.Tests/MerlinOps.Tests.csproj
~~~

[Detailed quickstart](docs/quickstart.md) · [Presenter runbook](docs/demo-runbook.md) · [Conference preflight](tools/conference-preflight.ps1): `./tools/conference-preflight.ps1` (no API) or `-ExerciseLocal` (with API).

### LIVE setup in a development tenant

The partial LIVE path runs only in the owner's development tenant and is **not** needed to run the demo. Every Azure resource creation, model deployment, Copilot Studio publish, connection change or `terraform apply` needs explicit owner confirmation for that specific action.

- **Infrastructure as code:** the [`infra/` Terraform template](infra/README.md) supports **none / existing / create** modes and is completely disabled by default. GitHub CI only runs `fmt`, `init -backend=false` and `validate`, **never `apply`**.
- **Hosting:** [MerlinOps API on Azure Container Apps](docs/live-hosting.md), deployed with [`tools/deploy-merlinops-api.ps1`](tools/deploy-merlinops-api.ps1) (read-only plan by default).
- **Copilot Studio:** [custom connector and agent runbook](copilot-studio/live-connection.md) and [agent ALM](copilot-studio/README.md); the [integration design](docs/copilot-studio-integration-design.md) and the [delegation contract](contracts/copilot-delegation.openapi.yaml).
- **Foundry:** [adapter that explains decisions](docs/foundry-adapter.md), Entra only (no keys), off by default.

> [!NOTE]
> No real Azure data has been read through this implementation. The opt-in [read-only diagnostic](docs/azure-readonly-evidence.md) never uses Azure write operations and does not claim p95 latency or per-app billing without authoritative data.

### Prerequisites and costs

Running locally costs nothing. A LIVE setup needs an Azure subscription and a Copilot Studio environment where you can create resources. Pricing varies by region and usage, so this repository does **not** estimate costs and does **not** measure model cost; use the [Azure pricing calculator](https://azure.microsoft.com/pricing/calculator/) for your own setup.

Before a LIVE setup, check that `gpt-5-mini` and `gpt-5-nano` are [available in your region](https://learn.microsoft.com/azure/foundry/foundry-models/concepts/models-sold-directly-by-azure-region-availability) and that your subscription has [quota](https://learn.microsoft.com/azure/foundry/openai/quotas-limits) for them: at the lowest quota tier, `gpt-5-mini` Global Standard has none.

| Product | Description | Cost |
|---|---|---|
| [Microsoft Copilot Studio](https://learn.microsoft.com/en-us/microsoft-copilot-studio/) | Agent published to Teams and Microsoft 365 Copilot; calls the API through a custom connector | [Pricing](https://www.microsoft.com/microsoft-copilot/microsoft-copilot-studio#Pricing) |
| [Microsoft Foundry](https://learn.microsoft.com/en-us/azure/ai-foundry/) | Model that explains each decision (`gpt-5-mini`, `gpt-5-nano` fallback) | [Pricing](https://azure.microsoft.com/pricing/details/microsoft-foundry/) |
| [Azure Container Apps](https://learn.microsoft.com/azure/container-apps/) | Hosts the MerlinOps API behind Entra ID | [Pricing](https://azure.microsoft.com/pricing/details/container-apps/) |
| [Azure Container Registry](https://learn.microsoft.com/azure/container-registry/) | Stores the API image (Basic tier) | [Pricing](https://azure.microsoft.com/pricing/details/container-registry/) |
| [Application Insights](https://learn.microsoft.com/azure/azure-monitor/app/app-insights-overview) | Traces and metrics for missions and model explanations | [Pricing](https://azure.microsoft.com/pricing/details/monitor/) |

> [!WARNING]
> Azure Container Registry has a fixed daily cost. To avoid unnecessary costs, [tear down](docs/live-hosting.md#tear-down) the LIVE resources when you no longer need them (`terraform destroy` in `infra/`).

<br/>

## Talk scenario

**Conference protagonist:** MerlinOps improves **its own** incident-resolution workflow. A concrete synthetic Container Apps diagnostic is used *only as sample data*; no Container App creation is required. This is **supervised improvement inspired by self-learning**, not a claim of Microsoft's native self-learning feature.

Teams that let agents change their own workflows run into the same problems:

- A new version "feels" faster, but nobody compared it with the old one on the same input
- A proposal that breaks policy is easy to approve by accident when it looks like a win
- A regression shows up late, and nobody can prove which version is running now
- A technical PASS gets read as permission, without a human ever approving it

### Three missions — same synthetic incident

| Mission | Question from Érika | What the current local engine proves |
|---|---|---|
| **Acto 1 · Menos vueltas** (01 · Aprende) | Did v2 really improve the workflow without losing quality? | v1 makes 9 counted local tool calls; v2 makes 4 against the same incident fixture; measured local elapsed time and full evidence trace |
| **Acto 2 · Hasta aquí** (02 · El escudo) | What if the proposed retry budget exceeds policy? | Deterministic backend **DENY** before any human-approval or deployment events |
| **Acto 3 · Vuelta a terreno seguro** (03 · La reversión) | Can we prove recovery after a late regression? | Synthetic quality regression; actual on-disk **local** workflow manifest restored to v1, SHA-256 verified |

**Source provenance:** fixture values are synthetic, and local duration is observed in .NET using a Stopwatch (not real cloud latency). Since 2026-12-09 a Copilot Studio agent also sends the same synthetic incident to the hosted API, where a Foundry model explains the deterministic decision without changing it; Érika's own connection is still pending and workflow self-generation is not built ([status](docs/status.md)).

### See the experience

| MerlinOps | Mission Control |
|---|---|
| <img src="assets/mascot/merlinops.svg" alt="MerlinOps original wizard mascot illustration" width="260" /> | [![Mission Control illustration (not screenshot)](assets/previews/mission-control-illustration.svg)](https://davidop.github.io/netcoreconf-barcelona-2026/11) |
| Original reusable wizard mascot | **UI illustration, not a captured screenshot.** [Open actual slide 11](https://davidop.github.io/netcoreconf-barcelona-2026/11). |

![Three scenario cards: optimization, policy block and rollback](assets/scenarios/three-scenarios.svg)

**Real captures (2026-12-09, synthetic data):**

| Copilot Studio agent reads a mission | Application Insights shows a DENY |
|---|---|
| <img src="slides/public/captures/mission-pass-review.png" alt="Copilot Studio test pane: the MerlinOps agent reads a mission for incident INC-2042 with synthetic data. Technical decision PASS, reason POLICY_PASSED_APPROVAL_REQUIRED, outcome AWAITING_HUMAN_REVIEW, human approval NOT_REQUESTED and the traceId; it adds that a PASS is not an approval, followed by the explanation generated by gpt-5-mini" width="420" /> | <img src="slides/public/captures/appinsights-deny.png" alt="Application Insights: custom properties of the merlinops.mission.evaluate span for one mission: scenario incident-policy-block, data provenance LOCAL_SYNTHETIC, status COMPLETED, decision DENY, reason INCIDENT_RETRY_LIMIT and outcome BLOCKED" width="280" /> |
| The agent relays the API's decision and Foundry's explanation. Captured before 2026-12-10; since then a PASS returns `humanApproval: REQUESTED` and waits for a human review. | The same decision, found in telemetry by its `traceId`. The span carries no users, prompts or model text. |

**Authentic screenshots of the slides:** download the test artifacts from the passing [Slidev Browser E2E workflow](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml). Illustrations are never presented as actual captures.

### Conference Mode: Érika propone y ejecuta, David (Merlín) comprueba

<details>
  <summary>Click to learn more about the roles on stage</summary>

  **Diez decisiones escénicas confirmadas (7 de diciembre de 2026).** Érika es Microsoft MVP especialista en M365 Copilot y Copilot Studio: describe el problema de negocio, delegación, experiencia de agente, criterios de calidad, privacidad y adopción. Su papel de **aprendiz** se refiere a descubrir la ingeniería de MerlinOps, **no** a desconocer Copilot Studio. En escena, Érika ejecuta cada acto y nunca aprueba su propia propuesta. David es **Merlín**: prepara el entorno .NET/MAF, explica los cuatro Guardianes, Policy-as-Code, pruebas de seguridad y reversión, y revela el DENY.

  La charla demuestra tres actos sobre **una incidencia sintética**: v1 9→v2 4 llamadas **locales**, **DENY** y rollback **local** verificado. El objetivo elegido de autogeneración del workflow y FULL LIVE Copilot Studio→MAF→Foundry permanece **pendiente de implementación y verificación**. Desde el 9/12/2026 hay un tramo LIVE parcial en el tenant de desarrollo: el agente de Copilot Studio envía la incidencia sintética a la API desplegada y un modelo de Foundry explica la decisión, sin tomarla. Nada de ello autoriza inferencia de pago ni cambios cloud.

  - [**Conference Mode**: perfil, las diez decisiones, reparto, 45 min y criterios GO/NO-GO](docs/conference-mode.md)
  - [**Runbook**: frases y clics de Érika, comprobaciones de David, 3 actos y fallbacks A/B/C/D](docs/demo-runbook.md)

</details>

### Conference details

<details>
  <summary>Click to learn more about the event and the official slides</summary>

  - **When and where:** Saturday 12 December 2026, Centre Urquinaona, Barcelona. Speaker dinner on Friday 11 December. Check the conference agenda for the time slot.
  - **Official slides:** the first slide uses the official 16:9 brand artwork with **editable text, speaker portraits, two Microsoft MVP badges and an offline-capable GitHub QR**. The second is the **unmodified original sponsor slide**; the closing slide reuses the official thank-you artwork. The conference assets are **not the original organiser PowerPoint**; see [asset packaging and provenance](docs/conference-branding.md).
  - **Speaker deck:** a local, privacy-safe PDF packager combines the official PowerPoint slides with MerlinOps Slidev content ([assembler](tools/assemble_speaker_deck.py) · [packaging checks](tests/test_speaker_deck.py)). No private speaker registration links or original PPTX are committed.
  - [Speaker briefing, deadlines and private/public boundaries](docs/speaker-briefing-barcelona-2026.md)

</details>

### Value for your team

<details>
  <summary>Click to learn more about what you can take home</summary>

  - **Compare before you celebrate** <br/>
  Run the old and the new version on the same input and keep the evidence trace, not just a feeling of speed.

  - **Let policy say no first** <br/>
  Put the hard limits in versioned, fail-closed policy that runs before any approval step.

  - **Make rollback boring** <br/>
  Version the workflow definition and verify what is running after a rollback.

  - **Keep humans in the decision** <br/>
  Treat a technical PASS as "awaiting review", and let a different person with an explicit role approve it. Here the review runs through the Copilot Studio agent, checked by the API, and an approval deploys nothing.

  - **Label what is real** <br/>
  Show whether every number is LIVE, REPLAY or SIMULATED, so nobody mistakes synthetic data for savings.

</details>

### Use cases

<details>
  <summary>Click to learn more about the use cases this demo covers</summary>

| Use case | Persona | Challenge | What the demo shows |
|---|---|---|---|
| Improve an agent workflow | Copilot Studio maker | A new workflow version looks better, but there is no fair comparison with the old one. | v1 and v2 run on the same synthetic incident with counted tool calls, measured local time and a full evidence trace. |
| Block a change that breaks policy | Platform or governance owner | A proposal that exceeds a limit (here, eight retries) can slip through when it looks like an improvement. | A deterministic backend DENY marks the mission `BLOCKED` before any approval or deployment event. |
| Recover from a late regression | Operations / SRE | Quality drops after the change, and nobody can prove which version is running. | The local workflow manifest is restored to v1 and verified with SHA-256. |
| Explain a decision to a business user | Agent owner | People ask the agent "why?", and a model answer must not become the decision. | On the hosted API, a Foundry model explains the deterministic decision; the policy decides. |

</details>

<br/>

## Supporting documentation

### Security guidelines

- The hosted API exposes only `/health`, the A2A agent card and the Copilot routes (delegation, human review and A2A), behind **Microsoft Entra ID** with the `incident.evaluate` permission and an allow list; the review routes also require the `MerlinOps.Operator` app role. Every other endpoint returns 404. The Foundry adapter uses Entra only (no API keys) and a managed identity on the hosted app.
- Policies are versioned YAML that **fail closed**; the default policy denies cloud writes. A simulated approval is not permission, and a technical PASS is not approval.
- The repository never commits tenant IDs, subscription IDs, environment names, connection references, endpoints, credentials, private prompts, real user data or raw telemetry.
- Never expose the local API publicly without authentication and a security review.

> [!CAUTION]
> A fictional approval never authorizes a deployment. GitHub Actions does **not** run Terraform apply.

If you build on this sample, enable [GitHub secret scanning](https://docs.github.com/code-security/secret-scanning/about-secret-scanning) and consider [Microsoft Defender for Cloud](https://learn.microsoft.com/azure/defender-for-cloud/). The hosted API is reachable from the internet and protected by Entra ID; for anything beyond a demo, also restrict its ingress with [IP restrictions](https://learn.microsoft.com/azure/container-apps/ip-restrictions) or a [virtual network and private endpoint](https://learn.microsoft.com/azure/container-apps/secure-deployment#network-security). Read the [security boundaries](docs/security.md), the [threat model](docs/threat-model.md) and how to [report a vulnerability](SECURITY.md).

### Documentation and navigation

| Resource | Use it for |
|---|---|
| [Getting started](docs/quickstart.md) | Prerequisites, commands and local checks |
| [Architecture](docs/architecture.md) and [six diagrams](docs/diagrams/README.md) | C4, modes, sequence, Guardian orchestration and trust boundaries |
| [Three-product architecture](docs/demo-core-architecture.md) | How Copilot Studio, MAF and Foundry fit together |
| [Scenario playbook](docs/scenarios.md) | FinOps, critical-risk denial, and rollback |
| [Érika-first slice](docs/erika-first-slice.md) and [Slidev orchestration](docs/live-orchestration.md) | Code and tests behind the three missions |
| [Security](docs/security.md) | Threat boundaries, known gaps and governance |
| [Implementation status](docs/status.md) | Verified, simulated, scaffold and unverified features |
| [Transparency FAQ](docs/transparency-faq.md) | Where AI is used, intended uses, evaluation and limitations |
| [Ten final decisions](docs/ten-decisions-implementation.md) and [design decision register](docs/decisions.md) | Scope baseline and all **78 approved decisions** |
| [Coding assistants (APM)](docs/agent-tooling.md) | Shared instructions, skills and MCP servers for Copilot, Claude Code and Codex |
| [Presenter runbook](docs/demo-runbook.md) | Frases de Érika, acciones de David y ensayo escénico de 45 minutos |
| [Conference Mode](docs/conference-mode.md) | Diez decisiones, perfil de Érika, gates LIVE y contingencias |
| [Roadmap](docs/roadmap.md) | Backlog and graduation gates |
| [Media kit](docs/media-kit.md) and [brand guide](docs/brand-guidelines.md) | Original reusable visual assets and trademark conditions |
| [Agent engineering](docs/engineering.md) | GitHub Copilot, Claude Code and Codex specialization |
| [Accessibility](ACCESSIBILITY.md) and [audit](docs/accessibility-audit.md) | Target, known limitations and how to report a barrier |
| [Contributing](CONTRIBUTING.md) · [Support](SUPPORT.md) | PR workflow and reporting channels |

### Repository map

~~~text
assets/                 Hero, social cards, wizard, illustrations and attributed logos
contracts/              Copilot Studio delegation contract (OpenAPI)
copilot-studio/         Agent spec, ALM notes and the LIVE connector runbook
docs/diagrams/          C4 context, event sequence, execution modes and security
slides/                 Slidev, Mission Control and procedural MerlinOps 3D
src/MerlinOps.Api/      .NET 10 MAF API, YAML policy, SQLite, SSE, Entra delegation
src/MerlinOps.AppHost/  Local .NET Aspire orchestration
src/MerlinOps.AgentFrameworkAdapter/   SDK smoke test
tests/                  xUnit behavior and guardrail tests, speaker deck checks
policies/               Versioned fail-closed YAML rules
tools/                  Preflight, deploy plan, replay sanitization and doc checks
infra/                  Opt-in Terraform template, never automatically applied
.apm/                   Agent instructions and skills (APM source for Copilot, Claude Code, Codex)
.github/workflows/      CI, E2E screenshot evidence, manual Pages publication
~~~

### Cross references

Related Microsoft samples and guidance:

| Resource | Description |
|---|---|
| [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) | The framework MerlinOps uses for its workflow graph, with official .NET and Python samples |
| [Copilot Studio samples](https://github.com/microsoft/CopilotStudioSamples) | Official samples for extending and integrating Copilot Studio agents |
| [Multi-Agent Custom Automation Engine](https://github.com/microsoft/Multi-Agent-Custom-Automation-Engine-Solution-Accelerator) | Microsoft solution accelerator for multi-agent task automation on Azure |
| [AI playbook](https://learn.microsoft.com/en-us/ai/playbook/) | Engineering guidance for building real-world AI solutions |

<br/>

## Provenance and responsible AI

Provenance is a feature, not a footnote. Every result in the demo says where it comes from.

| Mode | Source | Available | Claim |
|---|---|---|---|
| **REPLAY** | Synthetic, version-controlled JSON | ✅ Public web | Reproducible narrative; **not real Azure evidence** |
| **SIMULATED** | Local .NET/MAF workflow + SSE | ✅ Localhost | Real workflow mechanics; **fictional data and approval** |
| **LIVE (partial)** | Copilot Studio agent → hosted API behind Entra → deterministic decision on synthetic data, explained by a Foundry model | ⚠️ Owner's development tenant only (2026-12-09; human review 2026-12-10) | Real identity, delegation and model explanation; human review verified from the Copilot Studio test pane only, Teams pending; **no** live event stream or cost metrics |

The public site on GitHub Pages serves static Slidev and synthetic Replay fixtures; it does **not** access a privileged API. Synthetic data is always labelled, and no savings, tokens, latency or cost are presented as real unless verified.

Where MerlinOps uses AI, how it was evaluated and what it must not be used for: [Responsible AI transparency FAQ](docs/transparency-faq.md).

<br/>

## Provide feedback

Have a question, found a bug or want to suggest an improvement? [Open an issue](https://github.com/davidop/netcoreconf-barcelona-2026/issues) or read [Support](SUPPORT.md). Accessibility barriers can be [reported here](ACCESSIBILITY.md#reporting-a-barrier).

This repository documents **78 approved decisions**, not 78 completed features. Follow the [roadmap](docs/roadmap.md) and [contribution guide](CONTRIBUTING.md); changes must preserve truthful labels, pass quality gates, and never create or modify Azure resources without separate user authorization.

<br/>

## Disclaimers

This project is a community conference sample by **Érika Cepeda and David Oliva Paredes**. It is **not a Microsoft product or official Microsoft sample**, and it is not production software.

All incident data is **synthetic**. Model explanations may be wrong or incomplete, and they never make or change a decision. Local durations and call counts describe this demo only; they are not measured savings, cloud latency or cost.

**License:** [MIT for original code and original artwork](LICENSE). The exported conference artwork, speaker portraits and MVP badge are [not covered by the MIT licence](assets/brand/README.md#conference-artwork-speaker-portraits-and-mvp-badge). Third-party logos and trademarks remain subject to [their owners' conditions](assets/brand/README.md). [Social preview PNG](assets/banners/social-preview.png) · [Repository presentation setup](docs/repository-setup.md) · [Changelog](CHANGELOG.md) · [Code of Conduct](CODE_OF_CONDUCT.md) · [Security reporting](SECURITY.md).

<p align="center"><strong>Magia sí. Observabilidad siempre. Cambios sin autorización, nunca. 🪄</strong></p>
