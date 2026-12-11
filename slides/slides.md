---
theme: seriph
title: "El aprendiz de agente · NetCoreConf Barcelona 2026"
info: |
  Magia, telemetría y gobernanza bajo control · Érika Cepeda y David Oliva Paredes
layout: default
class: nc-official-slide
htmlAttrs:
  lang: es
# Fonts are self-hosted via @fontsource (styles/index.css). provider: none stops
# Slidev/seriph from adding a render-blocking Google Fonts stylesheet, which held
# the cover blank for ~16 s on a network that accepts connections but never answers.
fonts:
  sans: Open Sans
  serif: Poppins
  mono: Consolas
  provider: none
favicon: favicon.svg
---

<ConferenceCover />

<!-- Portada oficial. Érika es la aprendiz y David es Merlín. Textos, retratos, badges y QR editables. -->

---
layout: default
class: nc-official-slide
---

<ConferenceSponsors />

<!-- Diapositiva 2: logos originales de los patrocinadores del evento. -->


---
layout: default
---

# La aprendiz propone. Merlín comprueba.

<div class="duel">
  <div class="duel-pane">
    <div class="duel-pane__who"><SpeakerAvatar who="erika" :size="64" /><div class="role">ÉRIKA · LA APRENDIZ</div></div>
    <h2>Del caso de uso al valor</h2>
    <p>Qué le pedimos al agente, para quién y cómo sabremos que lo hace mejor.</p>
  </div>
  <div class="duel-pane">
    <div class="duel-pane__who"><SpeakerAvatar who="david" :size="64" /><div class="role">DAVID · MERLÍN</div></div>
    <h2>Arquitectura bajo control</h2>
    <p>Pruebas, reglas que no se negocian y un camino de vuelta.</p>
  </div>
</div>

<div class="slide-caption"><strong>Yo propongo el hechizo. Merlín pide las pruebas.</strong></div>

<SpeakerCue erika="propone el caso de uso y los criterios de éxito" david="explica la arquitectura y comprueba las evidencias" />

<!-- Nota para ponentes: diálogo alternado. «Aprendiz» se refiere al motor de ingeniería de MerlinOps; Érika es experta en M365 Copilot y Copilot Studio: propone cada mejora y la ejecuta. Que se note por lo que cuenta y hace, no decirlo. El público no interactúa con la infraestructura. -->

---
layout: default
---

# Lo que me encuentro, de menos a más

<ol class="cases">
  <li class="case case--simple"><span class="case-n" aria-hidden="true">0</span><b>«Un agente que responda con nuestra intranet»</b><small>Copilot Studio lo resuelve solo</small></li>
  <li class="case"><span class="case-n" aria-hidden="true">1</span><b>«Funciona, pero da vueltas»</b><small>¿La versión nueva es mejor?</small></li>
  <li class="case"><span class="case-n" aria-hidden="true">2</span><b>«Súbele los reintentos y cerramos antes»</b><small>¿Quién pone el límite?</small></li>
  <li class="case"><span class="case-n" aria-hidden="true">3</span><b>«Funcionaba el martes»</b><small>¿Cómo volvemos atrás?</small></li>
  <li class="case"><span class="case-n" aria-hidden="true">4</span><b>«¿Con qué datos lo decidió?»</b><small>¿Dónde está la evidencia?</small></li>
</ol>

<div class="cases-scale" aria-hidden="true"><span>Configurar un agente</span><span>Gobernar un sistema</span></div>

<p class="slide-caption">Casos tipo · en la demo, con datos sintéticos · los casos 1–4 le pasan a la misma incidencia: INC-2042, pedidos que fallan a ratos (503)</p>

<SpeakerCue erika="cuenta cada caso con un ejemplo suyo" david="pregunta qué falta en cada uno" />

<!-- BORRADOR (docs/storytelling-borrador.md): Érika valida o sustituye cada caso con ejemplos suyos antes de la charla; hasta entonces no presentarlos como clientes reales. El caso 0 lo resuelve Copilot Studio sin backend propio: no todo necesita MerlinOps. Los casos 1–4 son cuatro momentos de la misma incidencia sintética, INC-2042 (order-processing, 503 intermitentes y comprobaciones de dependencias repetidas, en src/MerlinOps.Api/IncidentImprovementEngine.cs): el agente da vueltas, alguien propone subir los reintentos, la versión nueva sale peor y auditoría pregunta por qué. #16 los cierra uno a uno. -->

---
layout: default
---

# Tres preguntas que el agente no responde solo

<div class="gaps">
  <div class="gap"><span class="gap-cases">Caso 1</span><h2>¿Es mejor de verdad?</h2><p>Comparar v1 y v2 con las mismas evidencias y una puerta de calidad.</p></div>
  <div class="gap"><span class="gap-cases">Caso 2</span><h2>¿Quién pone el límite?</h2><p>Una política fuera del modelo que, ante la duda, bloquea.</p></div>
  <div class="gap"><span class="gap-cases">Casos 3 y 4</span><h2>¿Y si sale mal?</h2><p>Volver atrás de forma comprobable y enseñar la traza de cada decisión.</p></div>
</div>

<div class="slide-caption"><strong>Esto ya no es configurar un agente: es arquitectura.</strong></div>

<SpeakerCue erika="resume lo que tienen en común" david="adelanta qué pieza responde a cada pregunta" />

<!-- Puente del problema a la solución. Cada pregunta tiene su pieza en la arquitectura (#7) y su resultado en la demo (#16). No prometer coste ni latencia medidos: la comparación usa llamadas contadas sobre un fixture sintético. -->

---
layout: default
---

# Presentamos a MerlinOps

<div class="mascot-layout">
  <MerlinOps3D status="planning" />
  <div class="guardian-content">
    <h2>Cuatro Guardianes. Una política.</h2>
    <ul class="guardian-grid">
      <li><strong>Telemetría</strong><span>«Enséñame las trazas».</span></li>
      <li><strong>FinOps</strong><span>«¿Cuánto cuesta?».</span></li>
      <li><strong>Calidad</strong><span>«¿Sigue funcionando?».</span></li>
      <li><strong>Gobernanza</strong><span>«¿Quién lo autoriza?».</span></li>
    </ul>
    <p class="guardian-principle">Propone, mide y explica. <strong>Las políticas ponen los límites.</strong></p>
  </div>
</div>

<SpeakerCue erika="propone la misión y los criterios" david="explica el motor y sus límites" />

<!-- Nota para ponentes: los Guardianes son recursos narrativos; no atribuirles capacidades autónomas ni mediciones de coste no implementadas. El personaje representa eventos técnicos, no una IA infalible. FinOps, en voz alta: «hoy cuenta llamadas, no euros». El coste de cada misión se deja vacío a propósito (CostUsd siempre null). -->

---
layout: default
---

# La arquitectura detrás del hechizo

<div class="arch-stack">
<ArchDiagram><template #local><b>Slidev · Mission Control</b> ↓ eventos de la API local o Replay · SIMULATED / REPLAY · no lee las trazas en Application Insights (API desplegada)</template></ArchDiagram>
<div class="reason-box">
  <h2>¿Razonar o workflow?</h2>
  <p><b>v1</b> · pasos repetidos, como cuando se decide cada vez · 9 llamadas</p>
  <p><b>v2</b> · secuencia fija · 4 llamadas</p>
  <p class="reason-rule">El modelo explica, la regla decide.</p>
  <small>Ilustrativo · secuencias sintéticas predefinidas</small>
</div>
</div>

<p class="footnote"><b>Pendiente:</b> medición de coste · eventos en directo.</p>

<SpeakerCue erika="explica delegación, calidad y privacidad" david="razonar frente a workflow; el modelo no decide" />

<!-- Estado a 10/12 (docs/status.md): la charla evalúa por A2A (agente conectado MerlinOps-A2A-Endpoint, publicado en Teams y Microsoft 365 Copilot el 10/12; respuesta A2A con traceId verificada desde el panel de prueba; pendiente comprobar con la cuenta de Érika qué identidad lleva la llamada A2A); la revisión humana va por las herramientas REST. Antes, a 9/12: el agente publicado llama a la API desplegada por el conector REST con Entra; verificado con la conexión de David desde el panel de prueba, Teams y Microsoft 365 Copilot. En la API desplegada, gpt-5-mini explica cada decisión ya tomada por la política; no la cambia. En #12 (API local) no interviene Foundry. Datos sintéticos. Pendiente: conexión de Érika y prueba del 403, coste del modelo y eventos en directo. -->

---
layout: default
---

# El modelo explica, la política decide

<div class="nc-table-wrap">
<table class="nc-table nc-table--why">
  <caption class="nc-sr-only">Por qué la solución es así: problema, decisión y consecuencia de cuatro decisiones de diseño</caption>
  <thead><tr><th scope="col"><span class="nc-sr-only">Pregunta</span></th><th scope="col">Problema</th><th scope="col">Decisión</th><th scope="col">Consecuencia</th></tr></thead>
  <tbody>
    <tr><th scope="row"><span aria-hidden="true">①</span> ¿Razonar o workflow?</th><td>Decidir cada paso repite llamadas</td><td>Workflow fijo para reunir evidencias; el modelo, solo para interpretar</td><td>9 → 4 llamadas en el caso sintético · ilustrativo</td></tr>
    <tr><th scope="row"><span aria-hidden="true">②</span> ¿Quién decide?</th><td>A un modelo se le puede convencer</td><td>Política YAML fail-closed en el backend</td><td>DENY aunque el modelo opine lo contrario</td></tr>
    <tr><th scope="row"><span aria-hidden="true">③</span> ¿Quién aprueba?</th><td>Pasar las pruebas no da permiso</td><td>PASS → espera revisión humana</td><td>Nadie aprueba su propia propuesta</td></tr>
    <tr><th scope="row"><span aria-hidden="true">④</span> ¿Cómo se prueba?</th><td>Sin el mismo caso no hay comparación justa</td><td>Datos sintéticos y traza por traceId</td><td>Mismas evidencias para v1 y v2; sin costes inventados</td></tr>
  </tbody>
</table>
</div>

<SpeakerCue erika="pregunta por qué no dejar decidir al modelo" david="problema, decisión y consecuencia" />

<!-- Responde a «¿por qué no dejar decidir al modelo?» antes de la demo. Origen de cada fila en docs/decisions.md y docs/adr/: ① decisiones adicionales 1 y 5 (workflow explícito para recoger evidencias, razonamiento selectivo); ② decisiones 52 y 53 (política YAML, fail-closed) y la recomendación de Érika de decidir en el backend; ③ decisión 6 (aprobación humana para cambios reales) y diez decisiones #9 (reasignada el 1/12: quien propone no aprueba); la aprobación en Teams o Power Automate no está construida; ④ ADR-0001 (simulación primero), ADR-0002 (eventos correlacionados) y diez decisiones #2. Coste de Foundry: no se mide. -->

---
layout: default
---

# Una incidencia, de Teams a la traza

<UseCaseFlow />

<SpeakerCue erika="cuenta la petición y lo que espera recibir" david="nombra cada salto y quién decide" />

<!-- El recorrido que verá el público en el acto 2. Desde el 10/12 la evaluación va por A2A (MerlinOps-A2A-Endpoint, publicado el 10/12; pendiente comprobar la identidad con la cuenta de Érika: hasta entonces, la revisión humana en escena no depende de una misión creada por A2A) y el REST queda de respaldo y para la revisión humana. Estado según docs/status.md a 9/12/2026: el agente publicado envía INC-2042 a la API desplegada por el conector REST con Entra; verificado con la conexión de David desde el panel de prueba, Teams y Microsoft 365 Copilot (la de Érika, pendiente). La política decide; gpt-5-mini explica la decisión ya tomada y no la cambia. Datos sintéticos, sin escrituras en la nube (cloudWritesEnabled=false). Teams y Microsoft 365 Copilot van como texto: no hay icono oficial en los paquetes de arquitectura (assets/brand/README.md). Porqué: diez decisiones #1 (MerlinOps mejora su propio workflow) y #6 (A2A preferido, REST protegido como respaldo). -->

---
layout: default
clicks: 3
---

# El ciclo

<ol class="loop">
  <li>Medir</li>
  <li>Proponer</li>
  <li class="loop-act"><span>Acto 1 <span class="loop-act-title">Menos vueltas</span></span>Evaluar</li>
  <li class="loop-act"><span>Acto 2 <span class="loop-act-title">Hasta aquí</span></span>Reglas</li>
  <li>Aprobar</li>
  <li>Publicar</li>
  <li>Vigilar</li>
  <li class="loop-act"><span>Acto 3 <span class="loop-act-title">Vuelta a terreno seguro</span></span>Volver atrás</li>
</ol>

<div class="loop-captures loop-captures--wide">
  <div><b>Comparar instrucciones · Evaluate en Copilot Studio</b><CaptureFrame id="evaluate-compare" /></div>
  <div><b>Medir en Application Insights</b><CaptureFrame id="appinsights-deny" /></div>
</div>

<div class="slide-caption">Empatan a 4 de 5, pero una de las dos enviaba misiones que nadie le había pedido · mejora inspirada en self-learning</div>

<EvidenceZoom :items="[
  { id: 'evaluate-compare', label: 'Comparar instrucciones · Evaluate en Copilot Studio' },
  { id: 'appinsights-deny', label: 'Medir en Application Insights · la misión DENY por su traceId' },
]" />

<SpeakerCue erika="presenta los tres actos y enseña Evaluate: misma batería, instrucciones publicadas frente a las nuevas" david="enseña de dónde sale la evidencia" />

<!-- Inspirado en self-learning. Las métricas sintéticas no son facturación ni telemetría de producción. Érika presenta los tres actos sobre el ciclo (Menos vueltas · Hasta aquí · Vuelta a terreno seguro). Clics: → amplía Evaluate, → amplía Application Insights, → vuelve a la diapositiva completa. Érika presenta la captura de Evaluate: es una comparación de INSTRUCCIONES del agente (el texto publicado frente al de las instrucciones nuevas); v1 y v2 quedan para el workflow de MerlinOps de #12, que es otra comparación. Las dos ejecuciones se hicieron sobre el borrador y no se publicó nada. Las dos aprueban 4 de 5 en Comparar significado; la diferencia está en los casos: con las instrucciones publicadas, el agente envía misiones que nadie ha pedido. En Evaluate también se diseña el evaluador: Calidad general marca como «pregunta sin responder» las respuestas que se niegan a propósito. CASO C (docs/storytelling-borrador.md): es la anécdota real de la charla, encontrada con la herramienta del producto en el entorno de desarrollo el 9/12; contarla como «el cambio de instrucciones que nadie revisó»: el número empata y lo que importa está en cada caso. Ejecuciones exportadas y saneadas en copilot-studio/evaluation/. David presenta Application Insights: telemetría de la API a la que llama el agente, no telemetría propia de Copilot Studio. -->

---
layout: default
---

# Mission Control

<div class="demo-context">Repetición de un escenario sintético preparado · no es una ejecución actual.</div>

<MissionControl />

<SpeakerCue erika="interpreta el resultado para el usuario" david="opera Replay solo en contingencia" />

<!-- Replay de reserva: dataset sintético versionado, no una ejecución actual. Seleccionar un escenario y recorrer la secuencia. Alternar la explicación de eventos y Quality Gates. En dev se puede ejecutar SIMULATED vía SSE. -->

---
layout: default
---

# Merlín: ¿de verdad ha mejorado MerlinOps?

<div class="demo-context"><b>Comparar el workflow</b>, no las instrucciones: MerlinOps prueba v1 y v2 de su PROPIO workflow de incidencias. Misma incidencia, mismas pruebas: que hablen los datos.</div>

<IncidentImprovement />

<SpeakerCue erika="presenta el objetivo y ejecuta el workflow v1 frente a v2" david="enseña trazas y 9 → 4" />

<!-- Comparación del WORKFLOW (v1 y v2 de MerlinOps), no de instrucciones: la de instrucciones es la captura de Evaluate en #10. ÉRIKA (especialista en Copilot Studio): propone el caso empresarial, criterios UX y evaluación, y pulsa ▶ en los actos 1 y 3 (en el 2 solo si falla el agente). Nunca aprueba su propia propuesta. DAVID prepara MAF y lee la evidencia: 9→4 llamadas medidas a herramientas locales con un fixture sintético, DENY y rollback local. Este panel usa la API local: aquí no intervienen Copilot Studio ni Foundry. El flujo v2 es predefinido, no autogenerado. Lo que David puede añadir de palabra: cuatro Guardianes en un grafo MAF real, las mismas evidencias para las dos versiones, telemetría de la ejecución local (dashboard de Aspire) y políticas fuera del LLM. -->

---
layout: default
---

# El escudo de la gobernanza

<div class="split-flow">
  <div class="big-word denied">DENY</div>
  <div>
    <h2>Hasta aquí</h2>
    <p>Ocho reintentos contra un servicio que ya da 503 no lo arreglan: le impiden recuperarse. La regla dice tres.</p>
    <p>Y la regla no se deja convencer: decide el backend, no el agente ni el modelo. Ante la duda, no.</p>
  </div>
</div>

<SpeakerCue erika="propone 8 reintentos y lanza el caso" david="revela el DENY independiente del LLM" />

<!-- David, en el rol de Merlín, explica el DENY de backend. Érika, la aprendiz, reformula la mejora. Detalle técnico: política YAML (policies/guardrails.yaml, max_incident_retries: 3) evaluada en .NET, fail-closed: si falta o se debilita, la API no arranca; DENY → BLOCKED, sin aprobación ni despliegue. Por qué ocho reintentos es mala idea (fuentes públicas, verificadas el 10/12): Microsoft Learn, «Retry Storm antipattern» (learn.microsoft.com/azure/architecture/antipatterns/retry-storm/): reintentar a menudo contra un servicio ocupado le impide recuperarse y empeora el problema; y «Best practices for transient fault handling»: un 503 puede indicar que el servicio no responderá a más intentos, y reintentos en varias capas se multiplican. No citar cifras de incidentes reales. -->

---
layout: default
---

# El hechizo que salió mal

<div class="split-flow">
  <div class="big-word rollback">↩</div>
  <div>
    <h2>Decir «rollback» no basta: hay que demostrarlo</h2>
    <p>La versión nueva sale peor. No esperamos a que se quejen: la puerta de calidad lo ve, vuelve v1 y su huella coincide con la original.</p>
    <p>Incidente simulado · la vuelta atrás es real, sobre el manifiesto local, no en Azure.</p>
  </div>
</div>

<SpeakerCue erika="exige recuperar la confianza y lanza el rollback" david="comprueba que la huella coincide" />

<!-- Detalle técnico: se restaura el manifiesto local del workflow de v2 a v1 y se comprueba su SHA-256. -->

---
layout: default
clicks: 3
---

# Vuelta al ciclo

<div class="pass-focus">
  <div class="pass-main"><b>PASS no es aprobación</b><CaptureFrame id="mission-pass-review" /></div>
  <div class="loop-captures">
    <div><b>La puerta real: publicar</b><CaptureFrame id="publish-history" /></div>
    <div class="pass-notes">
      <p class="approval-note">Quien propone no aprueba: Érika recibe un 403. David sí puede aprobar, y aprobar no despliega nada.</p>
      <p class="footnote"><b>Hoy, en el caso sintético:</b> 9 → 4 llamadas locales · 4/4 Guardianes · tokens y coste de Foundry N/D.</p>
    </div>
  </div>
</div>

<EvidenceZoom :items="[
  { id: 'mission-pass-review', label: 'PASS no es aprobación · la misión espera revisión humana' },
  { id: 'publish-history', label: 'La puerta real: publicar · último guardado frente a última publicación' },
]" />

<SpeakerCue erika="pregunta quién aprueba e intenta aprobar su misión: 403" david="aprueba en Teams: aprobar no despliega nada" />

<!-- Clics: → amplía la misión PASS, → amplía la publicación, → vuelve a la diapositiva completa. David busca primero la misión DENY del acto 2 con la consulta guardada de Logs y su traceId, sin abrir «Transacción completa» (la ingesta tarda unos cinco minutos; si sale vacía, o si el acto 2 se hizo en #12, captura appinsights-deny). La misión PASS queda en AWAITING_HUMAN_REVIEW: el sistema se detiene y una persona decide. La aprobación está construida y publicada (herramientas ListPendingReviews y ReviewMission; el rol de revisor solo lo tiene David; la API bloquea la autorrevisión con 403), pero solo se ha verificado en el panel de prueba con la cuenta de David. ESCENA EN DIRECTO (solo si la prueba conjunta del runbook salió bien con las dos cuentas; si no, esta PR no se fusiona): Érika, en su Teams: «Aprueba mi misión» → 403 (Copilot Studio lo envuelve en «You don't have permission to use this tool»): no tiene el rol de revisora, y aunque lo tuviera la API rechaza aprobar lo propio (SELF_REVIEW_FORBIDDEN, verificado con la cuenta de David). David, en su Teams: «Aprueba la misión de Érika» → el agente pregunta «¿Lo confirmas?» → «Sí» → APPROVED_NO_DEPLOYMENT. La misión PASS la crea Érika al terminar el acto 2 (la revisión caduca a los 30 minutos y la API acepta una misión a la vez); por REST si la prueba conjunta mostró que A2A lleva la identidad de David. Si algo falla o vamos tarde: decir la frase de la pantalla y seguir, sin reintentar. Puerta de publicación: publicación existente del 9/12, sin publicar de nuevo. No hemos encontrado una lista de versiones publicadas en esta versión de Copilot Studio: no prometerla. -->

---
layout: default
---

# Cada caso, su respuesta

<div class="nc-table-wrap">
<table class="nc-table">
  <caption class="nc-sr-only">Los casos 1 a 4 con el escenario sintético de la demo que los resuelve, su resultado y lo que no ocurre</caption>
  <thead><tr><th scope="col">Caso</th><th scope="col">Qué hace MerlinOps</th><th scope="col">Resultado</th><th scope="col">Qué no ocurre</th></tr></thead>
  <tbody>
    <tr><th scope="row">1 · Da vueltas</th><td>v1 9 → v2 4 llamadas locales · calidad ≥&nbsp;90&nbsp;%</td><td><span class="nc-out nc-out--pass"><span aria-hidden="true">✓</span> PASS → espera revisión</span></td><td>Nadie la aprueba ni se publica</td></tr>
    <tr><th scope="row">2 · Súbele los reintentos</th><td>8 reintentos superan el límite de 3</td><td><span class="nc-out nc-out--deny"><span aria-hidden="true">✕</span> DENY → BLOCKED</span></td><td>Ni aprobación ni despliegue</td></tr>
    <tr><th scope="row">3 · Funcionaba el martes</th><td>La calidad de v2 cae a 0,73</td><td><span class="nc-out nc-out--back"><span aria-hidden="true">↩</span> Vuelta a v1 · LOCAL</span></td><td>Ningún rollback en Azure</td></tr>
    <tr><th scope="row">4 · ¿Con qué datos?</th><td>Falta la traza de correlación</td><td><span class="nc-out nc-out--deny"><span aria-hidden="true">✕</span> DENY → BLOCKED</span></td><td>No se decide sin pruebas</td></tr>
  </tbody>
</table>
</div>

<p class="slide-caption">INC-2042 · datos sintéticos · el caso 0 no necesita MerlinOps · la decisión es del backend, no del modelo</p>

<SpeakerCue erika="recuerda cada caso del principio" david="lee el resultado y lo que no ocurre" />

<!-- Cierra el hilo: cada caso de #4 con el escenario de IncidentImprovementEngine (src/MerlinOps.Api/IncidentImprovementEngine.cs) que lo resuelve. incident-improvement, incident-policy-block (max_incident_retries: 3 en policies/), incident-regression (calidad sintética 0,73; restauración del manifiesto local v2 → v1 con SHA-256, estado ROLLED_BACK_LOCAL) e incident-missing-evidence (MISSING_REQUIRED_TRACE). 9 → 4 son llamadas contadas a herramientas locales con un fixture sintético, no una mejora medida en Azure. En el panel de la demo, un PASS queda en AWAITING_HUMAN_REVIEW y nadie lo aprueba. La revisión humana de misiones delegadas está desplegada y publicada desde el 10/12, verificada solo en el panel de prueba con la cuenta de David; Teams con las dos cuentas queda para la prueba conjunta (docs/status.md). Aprobar no despliega nada. Si preguntan: la puerta de calidad del 90 % de INC-2042 es una regla determinista del backend (PolicyEngine.EvaluateIncidentWorkflow), no un valor del YAML; los 3 reintentos sí están en policies/guardrails.yaml. Porqué: decisión 64 (tres escenarios conectados) y adicional 4 (ahorro, DENY y rollback). -->

---
layout: default
---

# Qué hacer el lunes

<div class="monday">
  <section aria-labelledby="monday-build">
    <h2 id="monday-build">Si creas el agente</h2>
    <ul>
      <li>Antes de publicar, un conjunto de pruebas en <b>Evaluate</b> que mire lo que hace el agente, no solo la nota.</li>
      <li>Después, la pestaña <b>Monitor</b>: cómo le va con gente de verdad.</li>
    </ul>
  </section>
  <section aria-labelledby="monday-run">
    <h2 id="monday-run">Si lo operas</h2>
    <ul>
      <li>Una regla escrita, fuera del modelo, para lo que no se negocia.</li>
      <li>Una vuelta atrás que hayas probado, no solo escrito.</li>
    </ul>
    <p class="monday-note">No viene de serie: el ejemplo está en el repo de la siguiente diapositiva.</p>
  </section>
  <section aria-labelledby="monday-approve">
    <h2 id="monday-approve">Si lo apruebas</h2>
    <ul>
      <li>Despliegues por <b>pipelines de Power Platform</b> con aprobación: quien propone no aprueba.</li>
      <li><b>Telemetría del entorno</b> en Application Insights (preview): qué hizo el agente y con qué herramienta.</li>
    </ul>
  </section>
</div>

<SpeakerCue erika="lee «si creas el agente» y cierra con el camino" david="lee operas y apruebas; un PASS técnico no autoriza cambios" />

<!-- Leer por perfil: Érika lee «si creas el agente» (enlaza con el caso C de #10: dos versiones empatan en la nota y una enviaba misiones que nadie pidió; por eso «que mire lo que hace»). David lee «si lo operas» y «si lo apruebas». Lo de «creas» y «apruebas» ya está en el producto; lo de «operas» no viene de serie, es lo que hemos construido en el repo (#18). Fuentes en Microsoft Learn, si preguntan: pestaña Monitor (learn.microsoft.com/microsoft-copilot-studio/agents-experience/analytics-overview); Evaluate y «Capability use» (agents-experience/analytics-agent-evaluation-overview); despliegues delegados con aprobación en pipelines de Power Platform (learn.microsoft.com/power-platform/alm/delegated-deployments-setup); telemetría a nivel de entorno, en preview y solo en entornos administrados (microsoft-copilot-studio/advanced-environment-level-agent-telemetry). Ojo: esa telemetría registra lo que hizo el agente (invocaciones, herramientas, respuestas), no decisiones de una política como el DENY de MerlinOps; esas trazas son las de nuestra API. Lo marcado como LIVE en esta charla solo cuenta como verificado tras un ensayo real autorizado. -->

---
layout: default
---

# Pruébalo: demos y código

<div class="demos">
  <ol class="demo-list">
    <li><b>Acto 1 · Menos vueltas</b><span>v1 frente a v2 con la API local de .NET 10</span></li>
    <li><b>Acto 2 · Hasta aquí</b><span>la política bloquea los ocho reintentos, en local o desde Copilot Studio</span></li>
    <li><b>Acto 3 · Vuelta a terreno seguro</b><span>la calidad cae y vuelve v1, con su huella</span></li>
    <li><b>Replay</b><span>la misma historia sin API, para ensayar</span></li>
  </ol>
  <a class="demos-repo" href="https://github.com/davidop/netcoreconf-barcelona-2026" target="_blank" rel="noopener noreferrer">
    <RepoQr :size="150" />
    <b>github.com/davidop/netcoreconf-barcelona-2026</b>
    <small>Datos sintéticos · LIVE, REPLAY o SIMULATED en cada resultado</small>
  </a>
</div>

<SpeakerCue erika="invita a ejecutar los tres actos" david="QR al repositorio y cómo arrancarlo en local" />

<!-- Arranque en local: docs/quickstart.md. Tal cual, el repositorio no despliega en Azure ni conecta con Copilot Studio (README): el acto 2 desde el agente necesita un tenant propio y la configuración de copilot-studio/live-connection.md. -->

---
layout: default
class: nc-official-slide
---

<ConferenceThanks />

<!-- Cierre original del organizador. La aprobación humana y Policy-as-Code siguen independientes del relato. -->

