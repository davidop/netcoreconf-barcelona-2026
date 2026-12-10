<p align="center"><img src="../assets/banners/social-preview.png" alt="MerlinOps — El aprendiz de agente. Magia, telemetría y gobernanza bajo control. .NET 10, Agent Framework, Copilot Studio y Foundry. NetCoreConf Barcelona 2026, Érika Cepeda y David Oliva Paredes" width="100%"/></p>
<p align="center">
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/ci.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml"><img alt="E2E en navegador" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml/badge.svg"/></a>
<a href="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml"><img alt="Pages" src="https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/pages.yml/badge.svg"/></a>
<img alt="Código original MIT" src="https://img.shields.io/badge/code-MIT-2563eb?style=flat-square"/>
<img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512bd4?style=flat-square"/>
<img alt="SIMULATED y REPLAY" src="https://img.shields.io/badge/demo-SIMULATED%20%2B%20REPLAY-0891b2?style=flat-square"/>
</p>

# MerlinOps · El aprendiz de agente

[English](../README.md) | **Español**

> [!NOTE]
> Esta es una traducción de la [versión en inglés](../README.md). Si ambas no coinciden, manda la versión en inglés, y el estado verificado de cada integración está siempre en [docs/status.md](status.md).

Bienvenido a **MerlinOps**, la demo de *El aprendiz de agente*, una charla de 45 minutos de **Érika Cepeda** y **David Oliva Paredes** en **NetCoreConf Barcelona 2026**. Muestra cómo mejorar, medir y gobernar un workflow de agentes de IA con **Microsoft Agent Framework (.NET 10)**, **Copilot Studio** y **Microsoft Foundry**.

Cuando un equipo delega trabajo en agentes de IA, la primera respuesta rara vez es lo difícil. Lo difícil es demostrar que una versión nueva es realmente mejor, frenar un cambio que incumple la política antes de que alguien lo apruebe y volver a un estado conocido y bueno cuando la calidad cae tarde. **Una recomendación de IA no es permiso para cambiar nada.**

MerlinOps coordina cuatro Guardianes (Telemetría, FinOps, Calidad y Gobernanza) sobre una única incidencia sintética. Érika, la aprendiz, propone y ejecuta una mejora del propio workflow de incidencias de MerlinOps; David, como Merlín, exige la evidencia, revela el **DENY** de la política y comprueba la reversión. Cada resultado indica su procedencia: **LIVE**, **REPLAY** o **SIMULATED**.

<br/>

<div align="center">

[**RESUMEN DE LA SOLUCIÓN**](#resumen-de-la-solución) \| [**INICIO RÁPIDO**](#inicio-rápido) \| [**ESCENARIO DE LA CHARLA**](#escenario-de-la-charla) \| [**DOCUMENTACIÓN DE APOYO**](#documentación-de-apoyo)

<a href="https://davidop.github.io/netcoreconf-barcelona-2026/"><strong>▶ ABRIR PRESENTACIÓN INTERACTIVA</strong></a>

</div>
<br/>

> [!IMPORTANT]
> **Ejemplo de la comunidad, no es un repositorio oficial de Microsoft.** Tal cual, este proyecto **no** despliega en Azure, no llama a modelos de Foundry ni se conecta a Copilot Studio; la configuración LIVE parcial del propietario en un tenant de desarrollo se describe más abajo y en [docs/status.md](status.md). Una revisión humana aprueba o rechaza una misión, pero nunca despliega nada, y nunca se ejecuta una reversión real. Los datos públicos de la demo están marcados explícitamente como **SIMULATED** o **REPLAY**. Crear o modificar recursos de Azure sigue prohibido sin una autorización explícita aparte.

> [!NOTE]
> **IA responsable:** si construyes sobre este ejemplo, eres responsable de evaluar sus riesgos para tu caso y de cumplir las leyes y normas que te apliquen. Lee la [FAQ de transparencia](transparency-faq.md) (en inglés) y la documentación de transparencia de Microsoft sobre [Azure OpenAI en Foundry Models](https://learn.microsoft.com/es-es/azure/foundry/responsible-ai/openai/transparency-note), [Copilot Studio](https://learn.microsoft.com/es-es/microsoft-copilot-studio/responsible-ai-overview) y [Agent Framework](https://github.com/microsoft/agent-framework/blob/main/TRANSPARENCY_FAQ.md).

<br/>

## Resumen de la solución

La parte que funciona hoy es una **API local en .NET 10** que ejecuta un grafo de workflow real de **Microsoft Agent Framework (MAF)**: delegación en paralelo a cuatro Guardianes deterministas, una política YAML que falla en cerrado (*fail-closed*), una instantánea en SQLite y eventos SSE (o un Replay sintético) que se muestran en **Slidev Mission Control**. En el tenant de desarrollo del propietario, el mismo núcleo de decisión también se ejecuta en **Azure Container Apps** detrás de **Microsoft Entra ID**: un agente publicado de **Copilot Studio** le envía misiones mediante un conector personalizado, y un modelo de **Foundry** (`gpt-5-mini`) explica cada decisión sin tomarla. Los datos son siempre **sintéticos**. El estado verificado está en [docs/status.md](status.md); si este README y `status.md` no coinciden, manda `status.md`.

### Arquitectura de la solución

|![Stack de MerlinOps a 10/12/2026: Slidev y la API se ejecutan en local; el núcleo de decisión compartido en .NET 10 convierte DENY en BLOCKED y PASS en AWAITING_HUMAN_REVIEW; Azure Container Apps aloja la API detrás de Microsoft Entra ID, con la telemetría en Application Insights; el agente publicado de Copilot Studio llama a la API mediante el conector personalizado desde Teams y Microsoft 365 Copilot; un modelo de Foundry explica cada decisión pero no la toma; una línea discontinua lleva de AWAITING_HUMAN_REVIEW a la revisión humana, con cuatro ojos y sin despliegue, verificada solo en el panel de prueba de Copilot Studio y pendiente en Teams](../assets/diagrams/merlinops-stack.png)|
|---|

Estado a 10/12/2026: las líneas continuas funcionan hoy; la línea discontinua (revisión humana) funciona, pero solo se ha verificado en el panel de prueba de Copilot Studio y falta comprobarla en Teams. La [versión HTML](../assets/diagrams/merlinops-stack.html) incluye una descripción textual completa.

### Arquitectura agéntica

Una misión entra desde Mission Control (local) o desde el agente de Copilot Studio (API alojada). MAF reparte el trabajo entre los cuatro Guardianes; la puerta de política convierte sus resultados en una decisión. **DENY se convierte en `BLOCKED`. PASS se convierte en `AWAITING_HUMAN_REVIEW`, nunca en una aprobación.** En la API alojada, un modelo de Foundry explica la decisión después. Un PASS delegado espera entonces hasta 30 minutos una **revisión humana**: alguien con el rol `MerlinOps.Operator`, distinto de quien lo envió, lo aprueba o lo rechaza desde el agente de Copilot Studio, y una aprobación no despliega nada. Esta revisión está verificada en el panel de prueba del agente; falta comprobarla en Teams.

~~~mermaid
flowchart TB
  CS["Agente de Copilot Studio<br/>Teams · Microsoft 365 Copilot"] -->|conector personalizado · Entra ID| API["API de MerlinOps<br/>.NET 10"]
  UI["Slidev Mission Control"] -->|REST / SSE| API
  API --> MAF["Grafo de workflow MAF"]
  MAF --> T["Guardián de Telemetría"] & F["Guardián de FinOps"] & Q["Guardián de Calidad"] & G["Guardián de Gobernanza"]
  T & F & Q & G --> Gate{"Política YAML<br/>fail-closed"}
  Gate -->|DENY| B["BLOCKED"]
  Gate -->|PASS| A["AWAITING_HUMAN_REVIEW"]
  B & A -.->|explica, nunca decide| FM["Modelo de Foundry<br/>solo API alojada"]
  A -->|REQUESTED · 30 min| H{"Revisión humana · cuatro ojos<br/>agente de Copilot Studio"}
  H -->|APPROVE| AP["APPROVED_NO_DEPLOYMENT<br/>no se despliega nada"]
  H -->|REJECT| RJ["REJECTED"]
~~~

Hay más vistas (contexto C4, modos de ejecución, secuencia de aprobación, fronteras de confianza) en los [seis diagramas de arquitectura](diagrams/README.md) (en inglés).

### La tecnología de un vistazo

<table><tr>
<td align="center"><img src="../assets/brand/microsoft-mark.svg" alt="Marca del ecosistema Microsoft" height="42"/><br/><sub>Ecosistema Microsoft</sub></td>
<td align="center"><img src="../assets/brand/dotnet.svg" alt=".NET" height="42"/><br/><sub>.NET 10</sub></td>
<td align="center"><img src="../assets/brand/azure.svg" alt="Azure" height="42"/><br/><sub>Azure (tenant de desarrollo)</sub></td>
<td align="center"><img src="../assets/brand/github.svg" alt="GitHub" height="42"/><br/><sub>GitHub Actions</sub></td>
<td align="center"><img src="../assets/brand/vue.svg" alt="Vue" height="42"/><br/><sub>Slidev / Vue</sub></td>
<td align="center"><img src="../assets/brand/terraform.svg" alt="Terraform" height="42"/><br/><sub>Terraform (opcional)</sub></td>
</tr></table>

### Recursos adicionales

- [Documentación de Microsoft Agent Framework](https://learn.microsoft.com/es-es/agent-framework/)
- [Documentación de Microsoft Copilot Studio](https://learn.microsoft.com/es-es/microsoft-copilot-studio/)
- [Documentación de Microsoft Foundry](https://learn.microsoft.com/es-es/azure/ai-foundry/)
- [Documentación de Azure Container Apps](https://learn.microsoft.com/es-es/azure/container-apps/)
- [OpenTelemetry con Azure Monitor Application Insights](https://learn.microsoft.com/es-es/azure/azure-monitor/app/opentelemetry-enable)
- [Slidev](https://sli.dev/)

### Características principales

<details open>
  <summary>Haz clic para saber más sobre las características principales que muestra esta demo</summary>

  - **Evidencia antes que aplausos** <br/>
  La v1 y la v2 del workflow de incidencias se ejecutan sobre la misma incidencia sintética versionada: **9 llamadas a herramientas locales contadas frente a 4**, con el tiempo local medido y la traza de evidencia completa. Los recuentos son operaciones de herramientas locales, no llamadas a la API de Azure.

  - **Política como código que falla en cerrado** <br/>
  Un presupuesto de reintentos por encima de la política recibe un **DENY** determinista en el backend antes de cualquier evento de aprobación humana o de despliegue. Una política crítica o una latencia ausente bloquean la aprobación.

  - **Reversión local verificada** <br/>
  Tras una regresión tardía sintética, el manifiesto **local** del workflow en disco se restaura a la v1 y se comprueba con SHA-256.

  - **El modelo explica, nunca decide** <br/>
  En la API alojada, un modelo de Foundry explica la decisión determinista. Una respuesta hostil del modelo no puede convertir un DENY en una aprobación (cubierto por tests).

  - **Revisión humana con cuatro ojos** <br/>
  Un PASS delegado espera a que una persona con el rol de revisor, nunca la que lo envió, lo apruebe o lo rechace desde el agente de Copilot Studio. Una aprobación es `APPROVED_NO_DEPLOYMENT`: registra una decisión y no despliega nada. Verificada en el panel de prueba del agente; falta Teams.

  - **Procedencia en cada resultado** <br/>
  Mission Control etiqueta cada resultado como **LIVE**, **REPLAY** o **SIMULATED**. Las explicaciones del modelo solo informan de los recuentos de tokens que vienen en la respuesta del modelo; el coste nunca se estima ni se mide.

  - **Observable por diseño** <br/>
  Los workflows de MAF y el explicador de Foundry emiten spans de OpenTelemetry; el `traceId` de cada misión permite encontrarla en Application Insights cuando hay una cadena de conexión configurada. Los spans nunca llevan usuarios, prompts ni texto del modelo.

  - **Presentación accesible** <br/>
  Una alternativa estática accesible para las escenas 3D; el acceso por teclado, los equivalentes textuales del 3D y la telemetría y el movimiento reducido son prioridades de la auditoría. WCAG 2.2 AA es un objetivo, [no una declaración de conformidad](../ACCESSIBILITY.md).

</details>

<br/>

## Inicio rápido

### Abre un entorno de desarrollo ya preparado

El repositorio incluye un [dev container](../.devcontainer/devcontainer.json) con las mismas herramientas de Linux que el CI: SDK de .NET 10, Node.js 22 con Playwright Chromium, Python 3.12 con la CLI de APM fijada, PowerShell 7, Terraform 1.10.5, Azure CLI y GitHub CLI. Funciona igual en Windows, en macOS (Intel y Apple Silicon) y en la nube, así que nadie tiene que instalar seis cadenas de herramientas a mano.

| [![Abrir en GitHub Codespaces](https://github.com/codespaces/badge.svg)](https://codespaces.new/davidop/netcoreconf-barcelona-2026?quickstart=1) | [![Abrir en Dev Containers](https://img.shields.io/static/v1?style=for-the-badge&label=Dev%20Containers&message=Open&color=blue&logo=visualstudiocode)](https://vscode.dev/redirect?url=vscode://ms-vscode-remote.remote-containers/cloneInVolume?url=https://github.com/davidop/netcoreconf-barcelona-2026) |
|---|---|
| Se ejecuta en la nube; no hay que instalar nada. | Necesita Docker (Docker Desktop, Rancher Desktop u OrbStack) y VS Code con la extensión Dev Containers. Clona el repositorio en un volumen del contenedor, que es más rápido que una carpeta de Windows o macOS. |

> [!NOTE]
> El dev container es para desarrollo y pruebas. Presenta la charla desde la configuración local ensayada del [runbook del ponente](demo-runbook.md).
>
> Nunca inicia sesión en Azure y no monta tus credenciales del equipo. Para el trabajo LIVE, ejecuta `az login --tenant <tu-tenant-de-desarrollo> --use-device-code` dentro del contenedor.
>
> La API solo acepta llamadas del navegador desde `http://localhost:3030`. En Codespaces, abre el codespace en VS Code de escritorio para ejecutar las diapositivas en vivo contra la API local; el editor del navegador sigue mostrando el Replay sintético. Mantén los puertos reenviados como **privados**.

### Ejecútalo en local, sin suscripción de Azure

**Requisitos previos:** SDK de .NET 10, Node.js 22+, npm. Para la ejecución local no hacen falta credenciales de Azure, claves de API de Foundry ni un tenant de Copilot Studio.

~~~bash
git clone https://github.com/davidop/netcoreconf-barcelona-2026.git
cd netcoreconf-barcelona-2026

# Terminal 1 — API local en .NET 10
dotnet run --project src/MerlinOps.Api
~~~

~~~bash
# Terminal 2 — diapositivas interactivas
cd slides
npm install
npm run dev
~~~

O arranca las dos cosas con un solo comando con el AppHost local de Aspire, tras un `npm ci` en `slides/`: `dotnet run --project src/MerlinOps.AppHost`. Además arranca el dashboard de Aspire (abre la URL de inicio de sesión que imprime la consola) con las trazas de la API y un recurso `preflight` que se arranca con ▶ ([dashboard de Aspire](aspire-dashboard.md)). No lo combines con las dos terminales de arriba: usan los mismos puertos.

Abre **Mission Control (diapositiva 11)** para el Replay sintético. Abre **la escena de automejora de la incidencia (diapositiva 12)**, donde Érika ejecuta la mejora y Merlín (David) la comprueba, para la comparación real v1/v2 con MAF en local. La API local es necesaria para las pruebas ejecutables; la web pública en Pages es un Replay de solo lectura.

~~~bash
curl -X POST http://localhost:5080/api/incident/compare \
  -H 'Content-Type: application/json' \
  -d '{"caseId":"incident-improvement"}'

dotnet test tests/MerlinOps.Tests/MerlinOps.Tests.csproj
~~~

[Inicio rápido detallado](quickstart.md) · [Runbook del ponente](demo-runbook.md) · [Preflight de la conferencia](../tools/conference-preflight.ps1): `./tools/conference-preflight.ps1` (sin API) o `-ExerciseLocal` (con API).

### Configuración LIVE en un tenant de desarrollo

La ruta LIVE parcial solo se ejecuta en el tenant de desarrollo del propietario y **no** es necesaria para ejecutar la demo. Cada creación de un recurso de Azure, despliegue de modelo, publicación en Copilot Studio, cambio de conexión o `terraform apply` necesita la confirmación explícita del propietario para esa acción concreta.

- **Infraestructura como código:** la [plantilla Terraform de `infra/`](../infra/README.md) admite los modos **none / existing / create** y está totalmente desactivada por defecto. El CI de GitHub solo ejecuta `fmt`, `init -backend=false` y `validate`, **nunca `apply`**.
- **Alojamiento:** [API de MerlinOps en Azure Container Apps](live-hosting.md), desplegada con [`tools/deploy-merlinops-api.ps1`](../tools/deploy-merlinops-api.ps1) (plan de solo lectura por defecto).
- **Copilot Studio:** [runbook del conector personalizado y del agente](../copilot-studio/live-connection.md) y [ALM del agente](../copilot-studio/README.md); el [diseño de la integración](copilot-studio-integration-design.md) y el [contrato de delegación](../contracts/copilot-delegation.openapi.yaml).
- **Foundry:** [adaptador que explica las decisiones](foundry-adapter.md), solo con Entra (sin claves), desactivado por defecto.

> [!NOTE]
> No se ha leído ningún dato real de Azure a través de esta implementación. El [diagnóstico de solo lectura](azure-readonly-evidence.md), que hay que activar expresamente, nunca usa operaciones de escritura en Azure y no declara latencias p95 ni facturación por aplicación sin datos autorizados.

### Requisitos previos y costes

Ejecutarlo en local no cuesta nada. Una configuración LIVE necesita una suscripción de Azure y un entorno de Copilot Studio donde puedas crear recursos. Los precios varían según la región y el uso, así que este repositorio **no** estima costes y **no** mide el coste del modelo; usa la [calculadora de precios de Azure](https://azure.microsoft.com/es-es/pricing/calculator/) para tu propia configuración.

Antes de una configuración LIVE, comprueba que `gpt-5-mini` y `gpt-5-nano` están [disponibles en tu región](https://learn.microsoft.com/es-es/azure/foundry/foundry-models/concepts/models-sold-directly-by-azure-region-availability) y que tu suscripción tiene [cuota](https://learn.microsoft.com/es-es/azure/foundry/openai/quotas-limits) para ellos: en el nivel de cuota más bajo, `gpt-5-mini` Global Standard no tiene ninguna.

| Producto | Descripción | Coste |
|---|---|---|
| [Microsoft Copilot Studio](https://learn.microsoft.com/es-es/microsoft-copilot-studio/) | Agente publicado en Teams y Microsoft 365 Copilot; llama a la API mediante un conector personalizado | [Precios](https://www.microsoft.com/microsoft-copilot/microsoft-copilot-studio#Pricing) |
| [Microsoft Foundry](https://learn.microsoft.com/es-es/azure/ai-foundry/) | Modelo que explica cada decisión (`gpt-5-mini`, con `gpt-5-nano` como alternativa) | [Precios](https://azure.microsoft.com/pricing/details/microsoft-foundry/) |
| [Azure Container Apps](https://learn.microsoft.com/es-es/azure/container-apps/) | Aloja la API de MerlinOps detrás de Entra ID | [Precios](https://azure.microsoft.com/pricing/details/container-apps/) |
| [Azure Container Registry](https://learn.microsoft.com/es-es/azure/container-registry/) | Guarda la imagen de la API (nivel Basic) | [Precios](https://azure.microsoft.com/pricing/details/container-registry/) |
| [Application Insights](https://learn.microsoft.com/es-es/azure/azure-monitor/app/app-insights-overview) | Trazas y métricas de las misiones y de las explicaciones del modelo | [Precios](https://azure.microsoft.com/pricing/details/monitor/) |

> [!WARNING]
> Azure Container Registry tiene un coste diario fijo. Para evitar costes innecesarios, [elimina](live-hosting.md#tear-down) los recursos LIVE cuando ya no los necesites (`terraform destroy` en `infra/`).

<br/>

## Escenario de la charla

**Protagonista de la conferencia:** MerlinOps mejora **su propio** workflow de resolución de incidencias. Un diagnóstico sintético concreto de Container Apps se usa *solo como datos de ejemplo*; no hace falta crear ninguna Container App. Es **mejora supervisada inspirada en el autoaprendizaje**, no una afirmación sobre la función nativa de autoaprendizaje de Microsoft.

Los equipos que dejan que los agentes cambien sus propios workflows se encuentran con los mismos problemas:

- Una versión nueva "parece" más rápida, pero nadie la ha comparado con la anterior con la misma entrada
- Una propuesta que incumple la política es fácil de aprobar por error cuando parece una mejora
- Una regresión aparece tarde y nadie puede demostrar qué versión se está ejecutando ahora
- Un PASS técnico se interpreta como permiso, sin que ningún humano lo haya aprobado

### Tres misiones, la misma incidencia sintética

| Misión | Pregunta de Érika | Qué demuestra el motor local actual |
|---|---|---|
| **Acto 1 · Menos vueltas** (01 · Aprende) | ¿De verdad la v2 mejoró el workflow sin perder calidad? | La v1 hace 9 llamadas a herramientas locales contadas; la v2 hace 4 contra el mismo fixture de incidencia; tiempo local medido y traza de evidencia completa |
| **Acto 2 · Hasta aquí** (02 · El escudo) | ¿Y si el presupuesto de reintentos propuesto supera la política? | **DENY** determinista en el backend antes de cualquier evento de aprobación humana o de despliegue |
| **Acto 3 · Vuelta a terreno seguro** (03 · La reversión) | ¿Podemos demostrar la recuperación tras una regresión tardía? | Regresión de calidad sintética; el manifiesto **local** real del workflow en disco se restaura a la v1 y se verifica con SHA-256 |

**Procedencia de los datos:** los valores del fixture son sintéticos y la duración local se observa en .NET con un Stopwatch (no es latencia real en la nube). Desde el 9/12/2026, un agente de Copilot Studio también envía la misma incidencia sintética a la API alojada, donde un modelo de Foundry explica la decisión determinista sin cambiarla; la conexión propia de Érika sigue pendiente y la autogeneración del workflow no está construida ([estado](status.md)).

### Echa un vistazo a la experiencia

| MerlinOps | Mission Control |
|---|---|
| <img src="../assets/mascot/merlinops.svg" alt="Ilustración original del mago mascota de MerlinOps" width="260" /> | [![Ilustración de Mission Control (no es una captura)](../assets/previews/mission-control-illustration.svg)](https://davidop.github.io/netcoreconf-barcelona-2026/11) |
| Mascota original y reutilizable del mago | **Ilustración de la interfaz, no una captura real.** [Abre la diapositiva 11 real](https://davidop.github.io/netcoreconf-barcelona-2026/11). |

![Tres tarjetas de escenario: optimización, bloqueo por política y reversión](../assets/scenarios/three-scenarios.svg)

**Capturas reales (9/12/2026, datos sintéticos):**

| El agente de Copilot Studio lee una misión | Application Insights muestra un DENY |
|---|---|
| <img src="../slides/public/captures/mission-pass-review.png" alt="Panel de prueba de Copilot Studio: el agente de MerlinOps lee una misión de la incidencia INC-2042 con datos sintéticos. Decisión técnica PASS, motivo POLICY_PASSED_APPROVAL_REQUIRED, resultado AWAITING_HUMAN_REVIEW, aprobación humana NOT_REQUESTED y el traceId; añade que un PASS no es una aprobación y después la explicación generada por gpt-5-mini" width="420" /> | <img src="../slides/public/captures/appinsights-deny.png" alt="Application Insights: propiedades del span merlinops.mission.evaluate de una misión: escenario incident-policy-block, procedencia de los datos LOCAL_SYNTHETIC, estado COMPLETED, decisión DENY, motivo INCIDENT_RETRY_LIMIT y resultado BLOCKED" width="280" /> |
| El agente transmite la decisión de la API y la explicación de Foundry. Capturada antes del 10/12/2026; desde entonces un PASS devuelve `humanApproval: REQUESTED` y espera una revisión humana. | La misma decisión, encontrada en la telemetría por su `traceId`. El span no lleva usuarios, prompts ni texto del modelo. |

**Capturas auténticas de las diapositivas:** descarga los artefactos de prueba del [workflow Slidev Browser E2E](https://github.com/davidop/netcoreconf-barcelona-2026/actions/workflows/e2e.yml) cuando pasa. Las ilustraciones nunca se presentan como capturas reales.

### Conference Mode: Érika propone y ejecuta, David (Merlín) comprueba

<details>
  <summary>Haz clic para saber más sobre los papeles en el escenario</summary>

  **Diez decisiones escénicas confirmadas (7 de diciembre de 2026).** Érika es Microsoft MVP especialista en M365 Copilot y Copilot Studio: describe el problema de negocio, delegación, experiencia de agente, criterios de calidad, privacidad y adopción. Su papel de **aprendiz** se refiere a descubrir la ingeniería de MerlinOps, **no** a desconocer Copilot Studio. En escena, Érika ejecuta cada acto y nunca aprueba su propia propuesta. David es **Merlín**: prepara el entorno .NET/MAF, explica los cuatro Guardianes, Policy-as-Code, pruebas de seguridad y reversión, y revela el DENY.

  La charla demuestra tres actos sobre **una incidencia sintética**: v1 9→v2 4 llamadas **locales**, **DENY** y rollback **local** verificado. El objetivo elegido de autogeneración del workflow y FULL LIVE Copilot Studio→MAF→Foundry permanece **pendiente de implementación y verificación**. Desde el 9/12/2026 hay un tramo LIVE parcial en el tenant de desarrollo: el agente de Copilot Studio envía la incidencia sintética a la API desplegada y un modelo de Foundry explica la decisión, sin tomarla. Nada de ello autoriza inferencia de pago ni cambios cloud.

  - [**Conference Mode**: perfil, las diez decisiones, reparto, 45 min y criterios GO/NO-GO](conference-mode.md)
  - [**Runbook**: frases y clics de Érika, comprobaciones de David, 3 actos y fallbacks A/B/C/D](demo-runbook.md)

</details>

### Detalles de la conferencia

<details>
  <summary>Haz clic para saber más sobre el evento y las diapositivas oficiales</summary>

  - **Cuándo y dónde:** sábado 12 de diciembre de 2026, Centre Urquinaona, Barcelona. Cena de ponentes el viernes 11 de diciembre. Consulta la agenda de la conferencia para conocer la franja horaria.
  - **Diapositivas oficiales:** la primera diapositiva usa el arte oficial de la marca en 16:9 con **texto editable, retratos de los ponentes, dos insignias Microsoft MVP y un QR de GitHub que funciona sin conexión**. La segunda es la **diapositiva original de patrocinadores sin modificar**; la diapositiva de cierre reutiliza el arte oficial de agradecimiento. Los recursos de la conferencia **no son el PowerPoint original del organizador**; consulta el [empaquetado y la procedencia de los recursos](conference-branding.md).
  - **Presentación de los ponentes:** un empaquetador local de PDF, respetuoso con la privacidad, combina las diapositivas oficiales en PowerPoint con el contenido Slidev de MerlinOps ([ensamblador](../tools/assemble_speaker_deck.py) · [comprobaciones del empaquetado](../tests/test_speaker_deck.py)). No se publican enlaces privados de inscripción de ponentes ni el PPTX original.
  - [Briefing de ponentes, plazos y límites entre lo privado y lo público](speaker-briefing-barcelona-2026.md)

</details>

### Valor para tu equipo

<details>
  <summary>Haz clic para saber más sobre lo que te puedes llevar a casa</summary>

  - **Compara antes de celebrar** <br/>
  Ejecuta la versión antigua y la nueva con la misma entrada y conserva la traza de evidencia, no solo la sensación de velocidad.

  - **Deja que la política diga que no primero** <br/>
  Pon los límites duros en una política versionada que falle en cerrado y que se ejecute antes de cualquier paso de aprobación.

  - **Haz que la reversión sea aburrida** <br/>
  Versiona la definición del workflow y verifica qué se está ejecutando después de una reversión.

  - **Mantén a las personas en la decisión** <br/>
  Trata un PASS técnico como "pendiente de revisión" y deja que lo apruebe otra persona con un rol explícito. Aquí la revisión pasa por el agente de Copilot Studio, la API la comprueba y una aprobación no despliega nada.

  - **Etiqueta lo que es real** <br/>
  Indica si cada cifra es LIVE, REPLAY o SIMULATED, para que nadie confunda datos sintéticos con ahorros.

</details>

### Casos de uso

<details>
  <summary>Haz clic para saber más sobre los casos de uso que cubre esta demo</summary>

| Caso de uso | Perfil | Reto | Qué muestra la demo |
|---|---|---|---|
| Mejorar un workflow de agentes | Creador de Copilot Studio | Una versión nueva del workflow parece mejor, pero no hay una comparación justa con la anterior. | La v1 y la v2 se ejecutan sobre la misma incidencia sintética con llamadas a herramientas contadas, tiempo local medido y una traza de evidencia completa. |
| Bloquear un cambio que incumple la política | Responsable de plataforma o de gobernanza | Una propuesta que supera un límite (aquí, ocho reintentos) puede colarse cuando parece una mejora. | Un DENY determinista en el backend marca la misión como `BLOCKED` antes de cualquier evento de aprobación o de despliegue. |
| Recuperarse de una regresión tardía | Operaciones / SRE | La calidad cae después del cambio y nadie puede demostrar qué versión se está ejecutando. | El manifiesto local del workflow se restaura a la v1 y se verifica con SHA-256. |
| Explicar una decisión a un usuario de negocio | Responsable del agente | La gente le pregunta al agente "¿por qué?", y la respuesta de un modelo no debe convertirse en la decisión. | En la API alojada, un modelo de Foundry explica la decisión determinista; la política decide. |

</details>

<br/>

## Documentación de apoyo

La documentación enlazada está en inglés, salvo el runbook del ponente y Conference Mode, que están en español.

### Pautas de seguridad

- La API alojada solo expone `/health`, la tarjeta de agente A2A y las rutas de Copilot (delegación, revisión humana y A2A), detrás de **Microsoft Entra ID** con el permiso `incident.evaluate` y una lista de permitidos; las rutas de revisión exigen además el rol de aplicación `MerlinOps.Operator`. Cualquier otro endpoint devuelve 404. El adaptador de Foundry usa solo Entra (sin claves de API) y una identidad administrada en la aplicación alojada.
- Las políticas son YAML versionado que **falla en cerrado**; la política por defecto deniega las escrituras en la nube. Una aprobación simulada no es un permiso, y un PASS técnico no es una aprobación.
- El repositorio nunca incluye IDs de tenant, IDs de suscripción, nombres de entorno, referencias de conexión, endpoints, credenciales, prompts privados, datos reales de usuarios ni telemetría sin procesar.
- Nunca expongas públicamente la API local sin autenticación y sin una revisión de seguridad.

> [!CAUTION]
> Una aprobación ficticia nunca autoriza un despliegue. GitHub Actions **no** ejecuta Terraform apply.

Si construyes sobre este ejemplo, activa el [análisis de secretos de GitHub](https://docs.github.com/es/code-security/secret-scanning/about-secret-scanning) y valora [Microsoft Defender for Cloud](https://learn.microsoft.com/es-es/azure/defender-for-cloud/). La API alojada es accesible desde internet y está protegida por Entra ID; para algo más que una demo, limita también su entrada con [restricciones de IP](https://learn.microsoft.com/es-es/azure/container-apps/ip-restrictions) o con una [red virtual y un endpoint privado](https://learn.microsoft.com/es-es/azure/container-apps/secure-deployment#network-security). Lee las [fronteras de seguridad](security.md), el [modelo de amenazas](threat-model.md) y cómo [notificar una vulnerabilidad](../SECURITY.md).

### Documentación y navegación

| Recurso | Para qué sirve |
|---|---|
| [Primeros pasos](quickstart.md) | Requisitos previos, comandos y comprobaciones locales |
| [Arquitectura](architecture.md) y [seis diagramas](diagrams/README.md) | C4, modos, secuencia, orquestación de los Guardianes y fronteras de confianza |
| [Arquitectura de los tres productos](demo-core-architecture.md) | Cómo encajan Copilot Studio, MAF y Foundry |
| [Guía de escenarios](scenarios.md) | FinOps, denegación por riesgo crítico y reversión |
| [Primer tramo de Érika](erika-first-slice.md) y [orquestación en Slidev](live-orchestration.md) | Código y tests detrás de las tres misiones |
| [Seguridad](security.md) | Fronteras de amenazas, carencias conocidas y gobernanza |
| [Estado de la implementación](status.md) | Funcionalidades verificadas, simuladas, en andamiaje y sin verificar |
| [FAQ de transparencia](transparency-faq.md) | Dónde se usa IA, usos previstos, evaluación y limitaciones |
| [Diez decisiones finales](ten-decisions-implementation.md) y [registro de decisiones de diseño](decisions.md) | Línea base del alcance y las **78 decisiones aprobadas** |
| [Asistentes de código (APM)](agent-tooling.md) | Instrucciones, skills y servidores MCP compartidos para Copilot, Claude Code y Codex |
| [Runbook del ponente](demo-runbook.md) | Frases de Érika, acciones de David y ensayo escénico de 45 minutos |
| [Conference Mode](conference-mode.md) | Diez decisiones, perfil de Érika, gates LIVE y contingencias |
| [Hoja de ruta](roadmap.md) | Backlog y criterios para pasar de fase |
| [Kit de prensa](media-kit.md) y [guía de marca](brand-guidelines.md) | Recursos visuales originales y reutilizables y condiciones de las marcas |
| [Ingeniería de agentes](engineering.md) | Especialización de GitHub Copilot, Claude Code y Codex |
| [Accesibilidad](../ACCESSIBILITY.md) y [auditoría](accessibility-audit.md) | Objetivo, limitaciones conocidas y cómo notificar una barrera |
| [Contribuir](../CONTRIBUTING.md) · [Soporte](../SUPPORT.md) | Flujo de PR y canales para informar |

### Mapa del repositorio

~~~text
assets/                 Hero, tarjetas sociales, mago, ilustraciones y logos con atribución
contracts/              Contrato de delegación de Copilot Studio (OpenAPI)
copilot-studio/         Especificación del agente, notas de ALM y runbook del conector LIVE
docs/diagrams/          Contexto C4, secuencia de eventos, modos de ejecución y seguridad
slides/                 Slidev, Mission Control y MerlinOps 3D procedural
src/MerlinOps.Api/      API MAF en .NET 10, política YAML, SQLite, SSE, delegación con Entra
src/MerlinOps.AppHost/  Orquestación local con .NET Aspire
src/MerlinOps.AgentFrameworkAdapter/   Smoke test del SDK
tests/                  Tests xUnit de comportamiento y salvaguardas, comprobaciones de la presentación
policies/               Reglas YAML versionadas que fallan en cerrado
tools/                  Preflight, plan de despliegue, saneado de replays y comprobaciones de documentación
infra/                  Plantilla Terraform opcional, nunca se aplica automáticamente
.apm/                   Instrucciones y skills de agentes (fuente APM para Copilot, Claude Code y Codex)
.github/workflows/      CI, evidencia de capturas E2E, publicación manual en Pages
~~~

### Referencias cruzadas

Ejemplos y guías de Microsoft relacionados:

| Recurso | Descripción |
|---|---|
| [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) | El framework que usa MerlinOps para su grafo de workflow, con ejemplos oficiales en .NET y Python |
| [Ejemplos de Copilot Studio](https://github.com/microsoft/CopilotStudioSamples) | Ejemplos oficiales para ampliar e integrar agentes de Copilot Studio |
| [Multi-Agent Custom Automation Engine](https://github.com/microsoft/Multi-Agent-Custom-Automation-Engine-Solution-Accelerator) | Acelerador de soluciones de Microsoft para automatizar tareas con varios agentes en Azure |
| [AI playbook](https://learn.microsoft.com/es-es/ai/playbook/) | Guía de ingeniería para construir soluciones de IA reales |

<br/>

## Procedencia e IA responsable

La procedencia es una funcionalidad, no una nota al pie. Cada resultado de la demo indica de dónde viene.

| Modo | Origen | Disponible | Qué afirma |
|---|---|---|---|
| **REPLAY** | JSON sintético bajo control de versiones | ✅ Web pública | Narrativa reproducible; **no es evidencia real de Azure** |
| **SIMULATED** | Workflow local .NET/MAF + SSE | ✅ Localhost | Mecánica real del workflow; **datos y aprobación ficticios** |
| **LIVE (parcial)** | Agente de Copilot Studio → API alojada detrás de Entra → decisión determinista sobre datos sintéticos, explicada por un modelo de Foundry | ⚠️ Solo en el tenant de desarrollo del propietario (9/12/2026; revisión humana 10/12/2026) | Identidad, delegación y explicación del modelo reales; revisión humana verificada solo en el panel de prueba de Copilot Studio, falta Teams; **sin** flujo de eventos en vivo ni métricas de coste |

La web pública en GitHub Pages sirve Slidev estático y fixtures sintéticos de Replay; **no** accede a ninguna API privilegiada. Los datos sintéticos siempre están etiquetados, y ningún ahorro, token, latencia o coste se presenta como real salvo que esté verificado.

Dónde usa IA MerlinOps, cómo se ha evaluado y para qué no debe usarse: [FAQ de transparencia de IA responsable](transparency-faq.md) (en inglés).

<br/>

## Danos tu opinión

¿Tienes una pregunta, has encontrado un error o quieres proponer una mejora? [Abre una issue](https://github.com/davidop/netcoreconf-barcelona-2026/issues) o lee [Soporte](../SUPPORT.md). Las barreras de accesibilidad se pueden [notificar aquí](../ACCESSIBILITY.md#reporting-a-barrier).

Este repositorio documenta **78 decisiones aprobadas**, no 78 funcionalidades terminadas. Sigue la [hoja de ruta](roadmap.md) y la [guía de contribución](../CONTRIBUTING.md); los cambios deben mantener etiquetas veraces, pasar los controles de calidad y no crear ni modificar nunca recursos de Azure sin una autorización aparte del usuario.

<br/>

## Avisos legales

Este proyecto es un ejemplo de la comunidad para una conferencia, de **Érika Cepeda y David Oliva Paredes**. **No es un producto de Microsoft ni un ejemplo oficial de Microsoft**, y no es software de producción.

Todos los datos de incidencias son **sintéticos**. Las explicaciones del modelo pueden ser incorrectas o incompletas, y nunca toman ni cambian una decisión. Las duraciones locales y los recuentos de llamadas describen solo esta demo; no son ahorros medidos, latencia en la nube ni coste.

**Licencia:** [MIT para el código original y el arte original](../LICENSE). El arte exportado de la conferencia, los retratos de los ponentes y la insignia MVP [no están cubiertos por la licencia MIT](../assets/brand/README.md#conference-artwork-speaker-portraits-and-mvp-badge). Los logos y marcas de terceros siguen sujetos a [las condiciones de sus propietarios](../assets/brand/README.md). [PNG de vista previa social](../assets/banners/social-preview.png) · [Configuración de la presentación del repositorio](repository-setup.md) · [Registro de cambios](../CHANGELOG.md) · [Código de conducta](../CODE_OF_CONDUCT.md) · [Notificar problemas de seguridad](../SECURITY.md).

<p align="center"><strong>Magia sí. Observabilidad siempre. Cambios sin autorización, nunca. 🪄</strong></p>
