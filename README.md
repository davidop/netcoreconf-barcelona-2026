<p align="center"><img src="assets/banners/merlinops-hero.svg" alt="MerlinOps — El aprendiz de agente, magia, telemetría y gobernanza bajo control" width="100%"/></p>
<p align="center">
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml"><img alt="Browser E2E" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml"><img alt="Pages" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml/badge.svg"/></a>
<img alt="MIT original code" src="https://img.shields.io/badge/code-MIT-2563eb?style=flat-square"/>
<img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square"/>
<img alt="SIMULATED and REPLAY" src="https://img.shields.io/badge/demo-SIMULATED%20%2B%20REPLAY-0891b2?style=flat-square"/>
</p>

<p align="center"><strong>NETCORECONF BARCELONA 2026 · 45 MIN · ÉRIKA CEPEDA × DAVID OLIVA PAREDES</strong></p>
<p align="center">
<a href="https://davidop.github.io/netcoreconf-barcelona-2026/"><strong>▶ ABRIR PRESENTACIÓN INTERACTIVA</strong></a> ·
<a href="docs/quickstart.md">⚡ Quickstart</a> ·
<a href="docs/diagrams/README.md">🧭 Arquitectura</a> ·
<a href="docs/scenarios.md">🧪 Escenarios</a> ·
<a href="docs/roadmap.md">🗺️ Roadmap</a>
</p>

---

## 🎨 Editable Slidev conference cover
The first slide uses the official 16:9 brand artwork with **editable text, speaker portraits, two Microsoft MVP badges and an offline-capable GitHub QR**. The second is the **unmodified original sponsor slide**; the closing slide reuses the official thank-you artwork. Roles: **Érika = the apprentice**; **David = Merlin**. The conference assets are **not the original organiser PowerPoint**; see [asset packaging and provenance](docs/conference-branding.md). The exported conference artwork, speaker portraits and MVP badge are committed for GitHub Pages and are [not covered by the MIT licence](assets/brand/README.md#conference-artwork-speaker-portraits-and-mvp-badge).

## 🎤 NetCoreConf Barcelona 2026 — speaker requirements (28 Nov)

The organiser requires the **original conference cover AND sponsor slide** in the talk. They are wired into Slidev and the conference image assets have been committed under `slides/public/conference/` on `main`; the original organiser PPTX remains outside Git. Verify artwork, projector readability and any organiser permission for redistribution before public promotion (see [conference branding](docs/conference-branding.md)). A local, privacy-safe PDF packager now combines the actual official PowerPoint slides with MerlinOps Slidev content, retaining the original brand artwork. No private speaker registration links or original PPTX are committed to this repository.

**Speaker deadlines: 6 December 2026** (exclusive Eventbrite registration and speaker-dinner RSVP). Dinner is **Friday 11 December**; conference is **Saturday 12 December** in Centre Urquinaona, Barcelona. Individual slot is still to be confirmed in the agenda.

[Speaker briefing, deadlines and private/public boundaries](docs/speaker-briefing-barcelona-2026.md) · [Exact-template PDF assembler](tools/assemble_speaker_deck.py) · [Official deck packaging checks](tests/test_speaker_deck.py)

## 🎭 Conference Mode: Érika propone y ejecuta, David (Merlín) comprueba

**Diez decisiones escénicas confirmadas (7 de diciembre de 2026).** Érika es Microsoft MVP especialista en M365 Copilot y Copilot Studio: describe el problema de negocio, delegación, experiencia de agente, criterios de calidad, privacidad y adopción. Su papel de **aprendiz** se refiere a descubrir la ingeniería de MerlinOps, **no** a desconocer Copilot Studio. En escena, Érika ejecuta cada acto en Slidev. David es **Merlín**: prepara el entorno .NET/MAF, explica los cuatro Guardianes, Policy-as-Code, pruebas de seguridad y reversión, y revela el DENY.

La charla demuestra tres actos sobre **una incidencia sintética**: v1 9→v2 4 llamadas **locales**, **DENY** y rollback **local** verificado. El objetivo elegido de autogeneración del workflow y FULL LIVE Copilot Studio→MAF→Foundry permanece **pendiente de implementación y verificación**. Desde el 9/12/2026 hay un tramo LIVE parcial en el tenant de desarrollo: el agente de Copilot Studio envía la incidencia sintética a la API desplegada y un modelo de Foundry explica la decisión, sin tomarla. Nada de ello autoriza inferencia de pago ni cambios cloud.

- [**Conference Mode**: perfil, las diez decisiones, reparto, 45 min y criterios GO/NO-GO](docs/conference-mode.md)
- [**Runbook**: frases y clics de Érika, comprobaciones de David, 3 actos y fallbacks A/B/C/D](docs/demo-runbook.md)
- [**Preflight PowerShell** de assets y ejecución local segura](tools/conference-preflight.ps1): `./tools/conference-preflight.ps1` (sin API) o `-ExerciseLocal` (con API).

## 🪄 What is MerlinOps?

**El aprendiz de agente** es una demo de ingeniería de agentes: **Érika** interpreta a la aprendiz y propone y ejecuta la optimización; **David** interpreta a Merlín y guía arquitectura, evidencias y gobernanza. **MerlinOps** coordina cuatro Guardianes —Telemetría, FinOps, Calidad y Gobernanza— y demuestra que **una recomendación de IA no equivale a autorización para ejecutar cambios**.

La implementación actual ejecuta un **grafo real de Microsoft Agent Framework (MAF)**: delegación paralela a cuatro ejecutores deterministas locales y evaluación de Quality Gates mediante código. Los datos son **sintéticos**. En el tenant de desarrollo, la API desplegada recibe misiones de un agente de Copilot Studio y usa un modelo de Microsoft Foundry solo para explicar cada decisión; la ejecución local no usa la nube. El estado verificado está en [docs/status.md](docs/status.md).

> [!IMPORTANT]
> **Community sample — not an official Microsoft repository.** Out of the box, this project does **not** deploy to Azure, call Foundry models or connect to Copilot Studio; the owner's partial LIVE setup in a development tenant is described below and in [docs/status.md](docs/status.md). It never authorizes real Teams approvals or performs real rollbacks. Public demo data is explicitly **SIMULATED** or **REPLAY**. Azure creation and modification remain prohibited without separate explicit authorization.

### Technology at a glance

<table><tr>
<td align="center"><img src="assets/brand/microsoft-mark.svg" alt="Microsoft ecosystem mark" height="42"/><br/><sub>Microsoft ecosystem</sub></td>
<td align="center"><img src="assets/brand/dotnet.svg" alt=".NET" height="42"/><br/><sub>.NET 10</sub></td>
<td align="center"><img src="assets/brand/azure.svg" alt="Azure" height="42"/><br/><sub>Azure (dev tenant)</sub></td>
<td align="center"><img src="assets/brand/github.svg" alt="GitHub" height="42"/><br/><sub>GitHub Actions</sub></td>
<td align="center"><img src="assets/brand/vue.svg" alt="Vue" height="42"/><br/><sub>Slidev / Vue</sub></td>
<td align="center"><img src="assets/brand/terraform.svg" alt="Terraform" height="42"/><br/><sub>Terraform (opt-in)</sub></td>
</tr></table>

**Microsoft Agent Framework** · **Copilot Studio** · **Microsoft Foundry** · **OpenTelemetry → Application Insights** (tenant de desarrollo)

## 🎯 Érika-first: MerlinOps improves its own incident workflow

**Priority for NetCoreConf:** connect **Copilot Studio + Microsoft Agent Framework (.NET 10) + Microsoft Foundry**; use a concrete synthetic Container Apps diagnostic *only as sample data*, optimize v1/v2 using comparable evidence, apply backend governance and demonstrate a verified **local** workflow rollback. No Container App creation is required. This is **supervised improvement inspired by self-learning**, not a claim of Microsoft's native self-learning feature.

The primary incident workflow now runs **real local MAF orchestration** with four Guardians and **9 local diagnostic calls in v1 vs 4 in v2** using the same **synthetic** incident evidence; its local execution duration is observed with Stopwatch (not real cloud latency). The earlier Container Apps comparator remains a secondary example with modeled durations. A critical policy or missing latency blocks approval; PASS means only **awaiting human review**.

[Ten final decisions and actual integration status](docs/ten-decisions-implementation.md) · [Three-product architecture](docs/demo-core-architecture.md) · [Run Érika's first slice](docs/erika-first-slice.md) · [Track Slidev orchestration](docs/live-orchestration.md) · [Optional read-only Azure evidence](docs/azure-readonly-evidence.md)

**No real Azure data has been read through this implementation yet.** The opt-in diagnostic script never uses Azure write operations; it does not claim p95 latency or actual per-app billing without authoritative data. Public Slidev remains a synthetic Replay demonstration.

## 🎬 See the experience

| MerlinOps | Mission Control |
|---|---|
| <img src="assets/mascot/merlinops.svg" alt="MerlinOps original wizard mascot illustration" width="260" /> | [![Mission Control illustration (not screenshot)](assets/previews/mission-control-illustration.svg)](https://davidop.github.io/netcoreconf-barcelona-2026/7) |
| Original reusable wizard mascot | **UI illustration, not a captured screenshot.** [Open actual slide 4](https://davidop.github.io/netcoreconf-barcelona-2026/4). |

![Three scenario cards: optimization, policy block and rollback](assets/scenarios/three-scenarios.svg)

**Authentic screenshots:** download the test artifacts from the passing [Slidev Browser E2E workflow](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml). Illustrations are never presented as actual captures.

## 🧱 Architecture at a glance

![MerlinOps stack on 2026-12-09: Slidev and the API run locally; the shared .NET 10 decision core turns DENY into BLOCKED and PASS into AWAITING_HUMAN_REVIEW; Azure Container Apps hosts the API behind Microsoft Entra ID, with telemetry in Application Insights; the published Copilot Studio agent calls the API through the custom connector from Teams and Microsoft 365 Copilot; a Foundry model explains each decision but does not make it; human approval is not implemented](assets/diagrams/merlinops-stack.png)

State on 2026-12-09: solid lines work today; the dotted line is NO IMPLEMENTADO. Labels are in Spanish; the [HTML version](assets/diagrams/merlinops-stack.html) carries a full text description. Where the diagram and [docs/status.md](docs/status.md) disagree, `status.md` wins.

**Current working slice:** local .NET 10 API → MAF workflow graph → four deterministic Guardians → fail-closed YAML policy → SQLite snapshot → SSE/Replay in Slidev.

**Public site:** GitHub Pages serves static Slidev and synthetic Replay fixtures; it does **not** access a privileged API.

**LIVE in the development tenant:** the MerlinOps API runs on Azure Container Apps behind Entra, a Copilot Studio agent published to Teams and Microsoft 365 Copilot calls it through a custom connector, and a Foundry model (`gpt-5-mini`) explains each decision. The decision itself stays deterministic, local to the API and based on synthetic data. **Not connected:** model cost measurement, live event streaming, verified human approval and Teams approval flows. Current evidence is in [docs/status.md](docs/status.md). Explore [six architecture diagrams](docs/diagrams/README.md) and [security boundaries](docs/security.md).

## 🏗️ Infrastructure as code — Terraform, not manual Azure setup

**Microsoft Foundry is optional to run MAF.** For the agreed three-product LIVE talk, it is the managed inference provider. The preferred choice is to **reuse** the existing `ai-omniroute-dev` project, without creating a second Foundry project or accepting Terraform ownership of existing shared resources.

The `infra/` Terraform template supports **none / existing / create** modes; it is completely disabled by default. It can describe a new Foundry account, project and explicitly selected model deployments for an approved future deployment; Azure Container Apps hosting remains independently optional and off. The current GitHub CI only runs `fmt`, `init -backend=false` and `validate`, **never `apply`**.

Copilot Studio agent definitions have a separate, versioned **Power Platform ALM** lifecycle; the initial [agent design specification](copilot-studio/agent.spec.yaml) is intentionally not a deployable agent. [Terraform architecture, toggles and approval boundaries](infra/README.md) · [Copilot Studio agent ALM](copilot-studio/README.md).

## 🧑‍🚀 Three MerlinOps missions — same synthetic incident

**Conference protagonist:** MerlinOps improves **its own** incident-resolution workflow. The engine runs real MAF Guardian orchestration. Since 2026-12-09 a Copilot Studio agent also sends the same synthetic incident to the hosted API, where a Foundry model explains the deterministic decision without changing it; Érika's own connection is still pending and workflow self-generation is not built ([status](docs/status.md)).

| Mission | Question from Érika | What the current local engine proves |
|---|---|---|
| **01 · Aprende** | Did v2 really improve the workflow without losing quality? | v1 makes 9 counted local tool calls; v2 makes 4 against the same incident fixture; measured local elapsed time and full evidence trace |
| **02 · El escudo** | What if the proposed retry budget exceeds policy? | Deterministic backend **DENY** before any human-approval or deployment events |
| **03 · La reversión** | Can we prove recovery after a late regression? | Synthetic quality regression; actual on-disk **local** workflow manifest restored to v1, SHA-256 verified |

**Source provenance:** fixture values are synthetic, and local duration is observed in .NET using a Stopwatch. Counts are local tool operations, **not Azure API calls**. Foundry tokens/cost are `null` until actual inference is verified. Technical PASS does not mean human approval.

[10 final scope decisions](docs/ten-decisions-implementation.md) · [Érika-first code and tests](docs/erika-first-slice.md)

## ⚡ Quickstart — no Azure subscription needed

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

Open **Mission Control (slide 7)** for synthetic Replay. Open **the incident self-improvement scene (slide 8)**, where Érika runs the improvement and Merlín (David) checks it, for the real local MAF v1/v2 comparison. The local API is required for executable tests; public Pages is read-only Replay.

~~~bash
curl -X POST http://localhost:5080/api/incident/compare \
  -H 'Content-Type: application/json' \
  -d '{"caseId":"incident-improvement"}'

dotnet test tests/MerlinOps.Tests/MerlinOps.Tests.csproj
~~~

[Detailed quickstart](docs/quickstart.md) · [Presenter runbook](docs/demo-runbook.md)

## 🔐 Provenance is a feature, not a footnote

| Mode | Source | Available | Claim |
|---|---|---|---|
| **REPLAY** | Synthetic, version-controlled JSON | ✅ Public web | Reproducible narrative; **not real Azure evidence** |
| **SIMULATED** | Local .NET/MAF workflow + SSE | ✅ Localhost | Real workflow mechanics; **fictional data and approval** |
| **LIVE (partial)** | Copilot Studio agent → hosted API behind Entra → deterministic decision on synthetic data, explained by a Foundry model | ⚠️ Owner's development tenant only (2026-12-09) | Real identity, delegation and model explanation; **no** live event stream, cost metrics or human approval |

> [!CAUTION]
> A fictional approval never authorizes a deployment. Default policy denies cloud writes. GitHub Actions does **not** run Terraform apply.

## 📚 Documentation and navigation

| Resource | Use it for |
|---|---|
| [Getting started](docs/quickstart.md) | Prerequisites, commands and local checks |
| [Architecture](docs/architecture.md) and [six diagrams](docs/diagrams/README.md) | C4, modes, sequence, Guardian orchestration and trust boundaries |
| [Scenario playbook](docs/scenarios.md) | FinOps, critical-risk denial, and rollback |
| [Security](docs/security.md) | Threat boundaries, known gaps and governance |
| [Implementation status](docs/status.md) | Verified, simulated, scaffold and unverified features |
| [Design decision register](docs/decisions.md) | All **78 approved decisions** |
| [Coding assistants (APM)](docs/agent-tooling.md) | Shared instructions, skills and MCP servers for Copilot, Claude Code and Codex |
| [Presenter runbook](docs/demo-runbook.md) | Frases de Érika, acciones de David y ensayo escénico de 45 minutos |
| [Conference Mode](docs/conference-mode.md) | Diez decisiones, perfil de Érika, gates LIVE y contingencias |
| [Roadmap](docs/roadmap.md) | Backlog and graduation gates |
| [Media kit](docs/media-kit.md) and [brand guide](docs/brand-guidelines.md) | Original reusable visual assets and trademark conditions |
| [Agent engineering](docs/engineering.md) | GitHub Copilot, Claude Code and Codex specialization |
| [Contributing](CONTRIBUTING.md) · [Support](SUPPORT.md) | PR workflow and reporting channels |

## 🗂️ Repository map

~~~text
assets/                 Hero, social cards, wizard, illustrations and attributed logos
docs/diagrams/          C4 context, event sequence, execution modes and security
slides/                 Slidev, Mission Control and procedural MerlinOps 3D
src/MerlinOps.Api/      .NET 10 MAF simulation API, YAML policy, SQLite, SSE
src/MerlinOps.AppHost/  Local .NET Aspire orchestration
src/MerlinOps.AgentFrameworkAdapter/   SDK smoke test
tests/                  xUnit behavior and guardrail tests
policies/               Versioned fail-closed YAML rules
tools/                  Replay candidate sanitization with manual review
infra/                  Opt-in Terraform template, never automatically applied
.apm/                   Agent instructions and skills (APM source for Copilot, Claude Code, Codex)
.github/workflows/      CI, E2E screenshot evidence, manual Pages publication
~~~

## 🤝 Community sample and contributions

This repository documents **78 approved decisions**, not 78 completed features. Follow the [roadmap](docs/roadmap.md) and [GitHub Issues](https://github.com/davidop/netcoreconf-barcelona-2026/issues); changes must preserve truthful labels, pass quality gates, and never create or modify Azure resources without separate user authorization.

The project is a community conference sample by **Érika Cepeda and David Oliva Paredes**, **not a Microsoft product or official Microsoft sample**.

**License:** [MIT for original code and original artwork](LICENSE). Third-party logos and trademarks remain subject to [their owners' conditions](assets/brand/README.md). [Social preview PNG](assets/banners/social-preview.png) · [Repository presentation setup](docs/repository-setup.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md) · [Code of Conduct](CODE_OF_CONDUCT.md) · [Security reporting](SECURITY.md).

<p align="center"><strong>Magia sí. Observabilidad siempre. Cambios sin autorización, nunca. 🪄</strong></p>
