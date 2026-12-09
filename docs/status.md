# Implementation status — evidence-oriented

> **Actualización 2026-12-09 (agente Copilot Studio conectado y publicado):** con la confirmación del propietario para cada paso, el agente migrado «MerlinOps Aprendiz (Upgraded)» tiene las herramientas `SubmitMission` y `GetMission` del conector, con credenciales del usuario final, `INC-2042` fijo y las instrucciones y el saludo nuevos («LIVE · Datos sintéticos · Conectado a la API de MerlinOps»). Desde el panel de prueba, con la conexión de David, una misión de mejora dio PASS → `AWAITING_HUMAN_REVIEW` y la de los ocho reintentos DENY → `BLOCKED`, ambas con `NOT_REQUESTED`; el agente dijo que un PASS no es una aprobación y que la decisión la toma el backend. Las dos misiones y sus lecturas aparecen en Application Insights, con `LOCAL_SYNTHETIC` y sin escrituras cloud ([runbook](../copilot-studio/live-connection.md)). Publicado en Teams + Microsoft 365 Copilot y compartido solo con las dos cuentas de Érika (sin uso compartido en la organización, sin correo de aviso). Además: las dos cuentas de Érika están en la lista de usuarios permitidos y David tiene el rol `MerlinOps.Operator` ([hosting](live-hosting.md#presenter-access-2026-12-09)). Cambio respecto al plan: `correlationId` lo rellena el agente con `cs-<escenario>-<8 hex>`, porque el editor de entradas no admite Power Fx. Pendiente: conexión de Érika, una llamada desde Teams o Microsoft 365 Copilot, la prueba del 403, comprobar el rol en un token y el rol de Foundry para la identidad de la app (requiere Owner). El agente clásico Mode B no cambia.

> **Actualización 2026-12-09 (contrato 0.3.1 desplegado):** con la confirmación del propietario se redesplegó la API desde `23abd89` con `-SkipFoundry` y se actualizó el conector personalizado a la versión 0.3.1 sin perder la credencial federada ni la redirección ([hosting](live-hosting.md#redeployed-with-contract-031-2026-12-09)). Prueba de humo correcta; una misión DENY real con token de ponente devuelve `BLOCKED` y `NOT_REQUESTED`, sin ningún valor `null`. Pendiente: acceso y conexión de Érika, herramientas en el agente Mode B, y el rol de Foundry para la identidad de la app (requiere Owner).

> **Actualización 2026-12-09 (conector Copilot Studio):** con la confirmación del propietario para cada paso, se creó la app cliente de Entra del conector (un solo tenant, sin secreto) y se importó el conector personalizado en el entorno de la demo. Usa identidad administrada y credencial federada, con la redirección propia del conector. La conexión de David funciona: `SubmitMission` 202 y `GetMission` 200 con PASS → `AWAITING_HUMAN_REVIEW` y `humanApproval: NOT_REQUESTED` ([runbook](../copilot-studio/live-connection.md)). La importación destapó cuatro fallos de la plantilla, que se corrigen con el contrato 0.3.1. Pendiente: conexión de Érika, herramientas en el agente y redesplegar la API y actualizar el conector con 0.3.1. Copilot Studio aún no llama a la API desde el agente.

> **Actualización 2026-12-09 (primera respuesta real de Foundry):** con el rol «Azure AI Developer» asignado a un ponente (tardó unos 24 minutos en aplicarse), el [adaptador Foundry](foundry-adapter.md#with-the-role-2026-12-09) en local devolvió `LIVE_MODEL_RESPONSE` de `gpt-5-mini` sin respaldo, con PASS y DENY sin cambios. Se detectó y corrigió un fallo: las instrucciones llevaban al modelo a llamar «final» a un PASS, que solo espera revisión humana. Con la corrección, seis misiones reales lo explican bien. En la Container App Foundry sigue desactivado hasta que su identidad tenga el rol (requiere Owner).

> **Actualización 2026-12-09 (despliegue):** con la confirmación del propietario se ha desplegado la nueva imagen (`034dd1c`) en la Container App con `-SkipFoundry`: telemetría activa, identidad administrada creada y Foundry todavía desactivado. Evidencia ([hosting](live-hosting.md#deployed-with-telemetry-2026-12-09)): prueba de humo correcta y una misión DENY real con token de ponente localizada en Application Insights por su `traceId`, con la petición, el span `merlinops.mission.evaluate` (DENY, `BLOCKED`, `NOT_REQUESTED`, `LOCAL_SYNTHETIC`) y la métrica `merlinops.missions`, sin usuario ni correlación en las etiquetas. Pendiente: rol de inferencia para la identidad de la app (requiere Owner), activar Foundry en el hosting y conectar Copilot Studio.

> **Actualización 2026-12-09 (escena y guion):** reparto revisado por el propietario ([PR #44](https://github.com/davidop/netcoreconf-barcelona-2026/pull/44)): **Érika propone y ejecuta cada acto** (pulsa ▶ en el panel #8) y nunca aprueba su propia propuesta; **David (Merlín)** prepara el entorno, lee la evidencia, revela el `DENY` y solo toma el control para pasar a Replay. Sustituye la decisión 9B del 7/12 («David opera la demo»); actualizados AGENTS.md (vía `.apm`), runbook, Conference Mode, slides #3/#8 y sus pruebas. [PR #46](https://github.com/davidop/netcoreconf-barcelona-2026/pull/46): [runbook](demo-runbook.md) con las frases que faltaban a Érika (apertura, una al pulsar ▶ y otra ante el resultado en cada acto, valor y cierre), marcadas **(borrador)** y **pendientes de su revisión**; ninguna afirma ahorros, cifras de Foundry ni conexión Copilot Studio→MAF. Mantenimiento del mismo día: GitHub Actions fuera de Node 20 (#42), actualizaciones de Dependabot (#9, #10, #11, #13, #45) y renombrado en pruebas (#43). Evidencia: CI de `main` correcto en `034dd1c`; en local, Slidev 6/6, build y Playwright 12/12. Pendiente: que Érika revise sus frases y los dos ensayos completos de 45 minutos.

> **Actualización 2026-12-09 (noche):** preparados, **sin aplicar**, los tres pasos que faltan para la demo real. (1) Telemetría OpenTelemetry de misiones y explicaciones del modelo, exportada a Application Insights solo si hay cadena de conexión; el `traceId` de la misión es el ID de operación. Sin usuario, correlación, prompts ni texto del modelo en las etiquetas. (2) [`tools/deploy-merlinops-api.ps1`](../tools/deploy-merlinops-api.ps1): plan de solo lectura por defecto; con `-Apply` construye la imagen, activa la identidad administrada, conecta Foundry y la telemetría y hace una prueba de humo ([hosting](live-hosting.md#deploying-a-new-image-foundry-and-telemetry)). Ejecutado en modo plan contra los recursos reales: la Container App sigue con la imagen anterior y sin identidad. (3) [Conector personalizado y runbook](../copilot-studio/live-connection.md) para que Copilot Studio llame a la API con OAuth de Entra. Evidencia: 12 pruebas nuevas (94/94 .NET). El rol se llama ahora «Foundry User» (antes «Azure AI User»); «Azure AI Developer» también permite la inferencia. Nada de esto está desplegado ni conectado.

> **Actualización 2026-12-09 (tarde):** [adaptador Foundry](foundry-adapter.md) implementado: un agente MAF (`ChatClientAgent`) pide a Foundry, con `gpt-5-mini` y `gpt-5-nano` de respaldo, que **explique** la decisión determinista; nunca la toma ni la cambia. Desactivado por defecto, solo Entra (sin claves) y fijado al tenant configurado. Evidencia: 23 pruebas nuevas (82/82 .NET), incluida una respuesta hostil del modelo que no convierte un DENY en aprobación. En local contra el Foundry real: misiones PASS y DENY correctas y `MODEL_UNAVAILABLE` por `401 PermissionDenied` en los dos modelos, porque falta el rol «Azure AI User» (requiere Owner). Aún no hay respuesta real del modelo.

> **Actualización 2026-12-09:** misión probada contra la API desplegada con un **token real de Entra** de un ponente autorizado ([evidencia](live-hosting.md#verified-with-a-real-entra-token-2026-12-09)): 202 al aceptar, repetición idempotente con el mismo `missionId`, PASS → `AWAITING_HUMAN_REVIEW`, DENY → `BLOCKED` y 409 al reutilizar la correlación con otro payload. La evaluación sigue siendo **local y sintética** (`LOCAL_SYNTHETIC`): no llama a Foundry ni hay aprobación humana. Pendiente: rol «Azure AI User» (requiere Owner), adaptador Foundry y conexión desde Copilot Studio.

> **Actualización 2026-12-08 (tarde):** recursos de la demo real creados en la suscripción de desarrollo del propietario con Terraform (`infra/`) y desplegada la API en Azure Container Apps con la delegación protegida por Entra y solo `/health` + delegación expuestos ([hosting](live-hosting.md)). Verificado desde fuera: 401 sin token o con token falso, 404 en todos los endpoints de desarrollo. Pendiente: misión con token real de Entra, rol «Azure AI User» para llamar a Foundry (requiere Owner) y conexión desde Copilot Studio.

> **Actualización 2026-12-08:** primer paso del [diseño Copilot Studio → MerlinOps](copilot-studio-integration-design.md): núcleo de delegación y endpoint REST del [contrato](../contracts/copilot-delegation.openapi.yaml) implementados **en local, desactivados por defecto y sin conectar a ningún tenant**. Validación Entra (JwtBearer) + permiso `incident.evaluate` + lista de usuarios; contrato estricto; idempotencia por usuario y correlación (409 si cambia el payload); una misión a la vez (429); tiempo máximo; solo MAF local con datos sintéticos, sin Foundry ni escrituras cloud. Evidencia: 21 pruebas nuevas (51/51 .NET). Pendiente: skill A2A sobre el mismo núcleo, preflight de solo lectura del entorno y, con aprobación, la conexión OAuth.

> **Actualización 2026-12-07:** [Conference Mode](conference-mode.md) contiene las diez decisiones más recientes y el guion Érika (experta en Copilot Studio/valor; desde el 9/12 ejecuta cada acto en Slidev) ↔ David (Merlín: entorno MAF/gobernanza). La cobertura MAF local/SIMULATED sigue siendo la funcionalidad demostrable; **Copilot Studio, inferencia Foundry, generación autónoma de workflows y FULL LIVE streaming no están conectados**. Último main comprobado al crear la rama: `d8b07fb` (5 dic. 2026), CI correcto. GitHub Pages requiere dispatch manual. Si este documento menciona la PR #23 en borrador o sitúa el comparador en #7 es **histórico**: ya se fusionó y el comparador está en **#8**.


[← Back to README](../README.md) · [Roadmap](roadmap.md) · [CI](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml)

## Ten final decisions — scope baseline

[Read the ten accepted responses and implementation gates](ten-decisions-implementation.md). The protagonist is MerlinOps optimizing **its own incident-resolution workflow**, not an Azure resource. The full Copilot Studio → MAF → Foundry → evals → Slidev path is the live **target**, not yet a completed integration.

New `IncidentImprovementEngine` executes real MAF local Guardian graph and counted local tool calls on one versioned synthetic incident; records actual local elapsed time separately from synthetic source metrics. New slide #7 shows improvement, backend DENY and local rollback with guarded provenance. `/api/integrations/preflight` reports Foundry/Copilot NOT_CONNECTED without credentials or network calls.

## Azure subscription identified; GitHub authentication not yet active

As of 2026-11-28, an Azure subscription was identified in the same Entra tenant as the user-selected Copilot Studio environment. Its GUIDs are intentionally **not committed** to this public repository. An isolated [Terraform OIDC bootstrap](../infra/bootstrap-oidc/README.md) and a [manual read-only GitHub Actions preflight](../.github/workflows/azure-oidc-preflight.yml) have been staged in PR #23. They remain disabled until a separately reviewed Azure bootstrap and GitHub protected-environment setup; no Azure access or resource changes were performed. The draft PR's CI status must be reverified after each change.

## Terraform template update — 2026-11-24

- [Foundry and optional Azure infrastructure as code](../infra/README.md): zero-create defaults, reuse existing `ai-omniroute-dev` without importing ownership, or opt-in new account/project/model deployment template.
- Azure Container Apps hosting no longer follows automatically from enabling Foundry. Optional monitoring/legacy hosting are separately gated and off.
- [Copilot Studio agent ALM draft](../copilot-studio/README.md): reviewed spec is **NOT deployable** until real native agent definitions are exported and verified.
- Terraform CI does **not** provision Azure. A passing validate result is not a working Foundry connection, a successful deployment, or a runtime test.

## Core priority correction: Copilot Studio + MAF + Foundry

[The original three-product architecture](demo-core-architecture.md) is now the implementation priority. No Container App needed creating for the case study (the hosting Container App added on 2026-12-08 only runs the MerlinOps API; see [live hosting](live-hosting.md)). Synthetic Container Apps data is a reproducible case study; the read-only Azure script is optional. Since 2026-12-09 a Copilot Studio agent calls the hosted API through the REST fallback, verified only from its test pane with one presenter's connection ([runbook](../copilot-studio/live-connection.md)); evaluation stays local and synthetic. Foundry inference is not connected in the hosted app and must not be described as working.

## New Érika-first vertical slice (draft PR; verify latest CI)

- [Technical walkthrough, source and demo acceptance](erika-first-slice.md).
- [Opt-in Azure Container Apps read-only evidence probe](azure-readonly-evidence.md): new local PowerShell tool for authorized Azure CLI configuration and basic metric reads; output private and quality remains INCOMPLETE until p95/cost attribution is independently verified. **Not yet tested against a real Azure resource.**
- Local synthetic Container Apps comparison: v1 actually calls nine local tool adapters; v2 calls four against identical immutable evidence.
- Deterministic backend gates reject unsafe proposals and missing required latency data, with no approval or cloud-write capability.
- A local manifest file is switched from v2 back to v1 and its SHA-256 verified for the rollback case. This is a **local demo sandbox**, not an Azure rollback.
- Slidev now includes an evidence-first comparison panel; it calls the backend only from localhost and labels all evidence SYNTHETIC/SIMULATED.
- Additional regression tests cover the core scenarios. Build and CI are still required before describing this branch as validated.

## Implemented and CI-validated

- .NET 10 API, three locally simulated scenarios, YAML fail-closed policy and SQLite synthetic run snapshots.
- Microsoft Agent Framework **real graph execution** with four **deterministic local Guardian executors**. MAF is genuinely executing workflow edges but **no generative AI models are connected**.
- Synthetic SSE, replay files and visible provenance.
- Slidev presentation, procedural 3D MerlinOps with reduced-motion fallback, Mission Control UI and static GitHub Pages.
- xUnit **10 tests**, Replay fixtures **4 tests**, privacy sanitizer **5 tests**, browser Playwright tests **2**, build of Slidev/Aspire, Terraform format and validate.
- Privacy tool produces REVIEW_REQUIRED candidates; it never publishes authentic private traces automatically.
- Visual assets and docs repository makeover (SVG banners, mascot, technology brand attribution and architecture diagram sources); Markdown/SVG integrity check in CI.

**Prior passing evidence:**
- [Four CI jobs passed](https://github.com/davidop/netcoreconf-barcelona-2026/actions/runs/44840427893)
- [Playwright browser E2E passed](https://github.com/davidop/netcoreconf-barcelona-2026/actions/runs/44840482115)
- [GitHub Pages published successfully](https://github.com/davidop/netcoreconf-barcelona-2026/actions/runs/44845428686)

New changes may require a fresh CI run. A passing badge does not imply real Azure integration.

## Approved next step: Slidev Live Orchestration

- [Architectural requirement and acceptance criteria](live-orchestration.md) and [issue #22](https://github.com/davidop/netcoreconf-barcelona-2026/issues/22) are recorded. **This is planned, not delivered.**
- Existing Slidev can start SIMULATED MAF execution and control synthetic Replay. The API currently saves a finished run before emitting delayed SSE events; that is **post-run playback, not real-time orchestration**.
- Private presenter controls, read-only synchronized projection, v1/v2 live execution, authenticated approval, resuming live events and verifiable local rollback remain to be built and tested.

## Current limitations and not implemented

- Foundry billing and cost attribution, quality evaluations, model routing and observed savings. Local explanations report only the token counts in the model response, and the hosted app has no inference role yet ([Foundry adapter](foundry-adapter.md)).
- Copilot Studio beyond the test pane. The published agent calls MerlinOps with David's connection from the test pane; Érika's connection, a call from Teams or Microsoft 365 Copilot and the 403 check are pending ([runbook](../copilot-studio/live-connection.md)). The A2A skill and the GitHub Copilot Harness / Microsoft 365 Agents SDK path are not built or verified.
- Backend RBAC beyond the `incident.evaluate` scope and the user allow-list, authenticated presenter controls in Slidev, GitHub Actions OIDC to Azure (staged, disabled) and verified Teams/Power Automate human approval. The hosted API already validates Entra tokens ([hosting](live-hosting.md)).
- Automatic rollback in Azure and Azure Table/Blob persistent storage. Development resources and the hosted API exist since 2026-12-08 (see the safety commitment below).
- Production-grade telemetry and an immutable, compliant event log. The export of hosted missions to the development Application Insights is deployed and verified ([hosting](live-hosting.md#deployed-with-telemetry-2026-12-09)).
- An authentic sanitized Replay captured from an authorized production environment.
- Two full 45-minute dress rehearsals with Érika and David.
- The README Mission Control SVG is an **illustration**, not an authentic screenshot.

## Safety commitment

**Cloud changes exist, made only in the designated development tenant, subscription and Copilot Studio environment.** The 2026-12-09 redeployments and connector steps record the owner's confirmation for each action. Since 2026-12-08 the changes are: the demo resources applied with Terraform (`infra/`); the Container App created with Azure CLI and redeployed on 2026-12-09 with `tools/deploy-merlinops-api.ps1 -Apply` (telemetry on, managed identity created, Foundry left disabled); the Entra app registrations for the API and the connector; the custom connector imported and David's connection created in the demo environment; Érika's two accounts added to the Container App allow-list and the `MerlinOps.Operator` app role assigned to David; the connector tools added to the migrated Copilot Studio agent, which was published to Teams + Microsoft 365 Copilot and shared only with the presenters ([live hosting](live-hosting.md), [connector runbook](../copilot-studio/live-connection.md)); and the inference role granted by a subscription Owner to one presenter ([Foundry adapter](foundry-adapter.md#with-the-role-2026-12-09)). No other tenant, subscription or environment has been touched.

Every further resource creation, deployment, role assignment, connection change or Copilot Studio publish still needs the owner's explicit confirmation for that action; a confirmation never carries over to the next one. The hosted API exposes only `/health` and the Entra-protected delegation route, and delegated missions cannot write to the cloud (`cloudWritesEnabled: false`). Local, simulated or fictional approvals, and a technical PASS, grant no right to change infrastructure.
