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
    <p>Caso de uso, experiencia, delegación y criterios de éxito.</p>
  </div>
  <div class="duel-pane">
    <div class="duel-pane__who"><SpeakerAvatar who="david" :size="64" /><div class="role">DAVID · MERLÍN</div></div>
    <h2>Arquitectura bajo control</h2>
    <p>Arquitectura, evidencias, políticas y recuperación.</p>
  </div>
</div>

<div class="slide-caption"><strong>Yo propongo el hechizo. Merlín pide las pruebas.</strong></div>

<SpeakerCue erika="propone el caso de uso y los criterios de éxito" david="explica la arquitectura y comprueba las evidencias" />

<!-- Nota para ponentes: diálogo alternado. «Aprendiz» se refiere al motor de ingeniería de MerlinOps; Érika es experta en M365 Copilot y Copilot Studio: propone cada mejora y la ejecuta. Que se note por lo que cuenta y hace, no decirlo. El público no interactúa con la infraestructura. -->

---
layout: default
---

# Presentamos a MerlinOps

<div class="mascot-layout">
  <MerlinOps3D status="planning" />
  <div class="guardian-content">
    <h2>Cuatro preguntas. Una política.</h2>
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

<!-- Nota para ponentes: los Guardianes son recursos narrativos; no atribuirles capacidades autónomas ni mediciones de coste no implementadas. El personaje representa eventos técnicos, no una IA infalible. -->

---
layout: default
---

# La arquitectura detrás del hechizo

<div class="arch-reason">
<div class="architecture">
  <div class="arch-node high"><span class="arch-title"><ProductIcon name="microsoft-copilot-studio" :size="22" />Microsoft Copilot Studio · Entrada</span><br><small>Agente en Teams y Microsoft 365 Copilot · conector con Entra</small></div>
  <div class="arch-arrow">↓ misión de incidencias</div>
  <div class="arch-node accent">MerlinOps · Microsoft Agent Framework · .NET 10<br><small>Reglas y workflows v1/v2 · datos sintéticos · trazas en Application Insights (API desplegada)</small></div>
  <div class="arch-grid">
    <div>📈 Telemetry</div><div>💶 FinOps</div><div>🧪 Quality</div><div>🛡️ Governance</div>
  </div>
  <div class="arch-node"><span class="arch-title"><ProductIcon name="microsoft-foundry" :size="22" />Microsoft Foundry</span><br><small>gpt-5-mini explica la decisión · no decide</small></div>
  <div class="arch-arrow">↓ eventos de la API local o Replay</div>
  <div class="arch-node high">Slidev · Mission Control<br><small>Comparación, auditoría, gobernanza · SIMULATED / REPLAY</small></div>
</div>
<div class="reason-box">
  <h2>¿Razonar o workflow?</h2>
  <p><b>v1</b> · pasos repetidos, como cuando se decide cada vez · 9 llamadas</p>
  <p><b>v2</b> · secuencia fija · 4 llamadas</p>
  <p class="reason-rule">El modelo explica, la regla decide.</p>
  <small>Ilustrativo · secuencias sintéticas predefinidas</small>
</div>
</div>

<p class="footnote"><b>Pendiente:</b> medición de coste · eventos en directo · aprobación humana.</p>

<SpeakerCue erika="explica delegación, calidad y privacidad" david="razonar frente a workflow; el modelo no decide" />

<!-- Estado a 9/12 (docs/status.md): el agente publicado llama a la API desplegada por el conector REST con Entra; verificado con la conexión de David desde el panel de prueba, Teams y Microsoft 365 Copilot. En la API desplegada, gpt-5-mini explica cada decisión ya tomada por la política; no la cambia. En #8 (API local) no interviene Foundry. Datos sintéticos. Pendiente: conexión de Érika y prueba del 403, coste del modelo, eventos en directo y aprobación humana. A2A no construido. -->

---
layout: default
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

<div class="loop-captures">
  <div><b>Evaluar en Copilot Studio</b><CaptureFrame id="evaluate-compare" /></div>
  <div><b>Medir en Application Insights</b><CaptureFrame id="appinsights-deny" /></div>
</div>

<div class="slide-caption">Mejora supervisada inspirada en self-learning · datos sintéticos</div>

<SpeakerCue erika="presenta los tres actos y enseña Evaluate: misma batería, dos versiones" david="enseña de dónde sale la evidencia" />

<!-- Inspirado en self-learning. Las métricas sintéticas no son facturación ni telemetría de producción. Érika presenta los tres actos sobre el ciclo (Menos vueltas · Hasta aquí · Vuelta a terreno seguro). Érika presenta la captura de Evaluate: el texto de las instrucciones publicadas (v1) frente al borrador (v2); las dos ejecuciones se hicieron sobre el borrador y no se publicó nada. Las dos aprueban 4 de 5 en Comparar significado; la diferencia está en los casos: la v1 envía misiones que nadie ha pedido. En Evaluate también se diseña el evaluador: Calidad general marca como «pregunta sin responder» las respuestas que se niegan a propósito. David presenta Application Insights: telemetría de la API a la que llama el agente, no telemetría propia de Copilot Studio. -->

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

# Merlín: ¿de verdad ha aprendido MerlinOps?

<div class="demo-context">MerlinOps mejora su PROPIO workflow de resolución de incidencias. Cuatro Guardianes en MAF, evidencias iguales para v1/v2, telemetría de la ejecución local y políticas fuera del LLM.</div>

<IncidentImprovement />

<SpeakerCue erika="presenta el objetivo Copilot y ejecuta v1/v2" david="enseña trazas y 9 → 4" />

<!-- ÉRIKA (especialista en Copilot Studio): propone el caso empresarial, criterios UX y evaluación, y pulsa ▶ en los actos 1 y 3 (en el 2 solo si falla el agente). Nunca aprueba su propia propuesta. DAVID prepara MAF y lee la evidencia: 9→4 llamadas medidas a herramientas locales con un fixture sintético, DENY y rollback local. Este panel usa la API local: aquí no intervienen Copilot Studio ni Foundry. El flujo v2 es predefinido, no autogenerado. -->

---
layout: default
---

# El escudo de la gobernanza

<div class="split-flow">
  <div class="big-word denied">DENY</div>
  <div>
    <h2>Fail closed</h2>
    <p>Riesgo crítico detectado → bloqueo inmediato. Sin despliegue y sin excepción implícita.</p>
    <p>Políticas YAML evaluadas en .NET → decisión determinista en backend → auditoría → alternativas seguras.</p>
  </div>
</div>

<SpeakerCue erika="propone 8 reintentos y lanza el caso" david="revela el DENY independiente del LLM" />

<!-- David, en el rol de Merlín, explica el DENY de backend. Érika, la aprendiz, reformula la mejora. -->

---
layout: default
---

# El hechizo que salió mal

<div class="split-flow">
  <div class="big-word rollback">↩</div>
  <div>
    <h2>Puerta de calidad + vuelta atrás verificable</h2>
    <p>Se activa v2 → la calidad cae → la puerta lo detecta → vuelve v1 → la huella coincide con la original.</p>
    <p>Incidente simulado · la vuelta atrás es real, sobre el manifiesto local, no en Azure.</p>
  </div>
</div>

<SpeakerCue erika="exige recuperar la confianza y lanza el rollback" david="comprueba que la huella coincide" />

<!-- Detalle técnico: se restaura el manifiesto local del workflow de v2 a v1 y se comprueba su SHA-256. -->

---
layout: default
---

# Vuelta al ciclo

<div class="loop-captures">
  <div><b>PASS no es aprobación</b><CaptureFrame id="mission-pass-review" /></div>
  <div><b>La puerta real: publicar</b><CaptureFrame id="publish-history" /></div>
</div>

<p class="approval-note">En vuestra empresa: aprobación en Teams o Power Automate con Entra. Aquí no está construido.</p>
<p class="footnote"><b>Hoy, en el caso sintético:</b> 9 → 4 llamadas locales · 4/4 Guardianes · tokens y coste de Foundry N/D.</p>

<SpeakerCue erika="pregunta quién aprueba" david="dice qué comprobaría un aprobador" />

<!-- David busca primero la misión DENY del acto 2 con la consulta guardada de Logs y su traceId, sin abrir «Transacción completa» (la ingesta tarda unos cinco minutos; si sale vacía, o si el acto 2 se hizo en #8, captura appinsights-deny). La misión PASS queda en AWAITING_HUMAN_REVIEW: el sistema se detiene y una persona decide. La aprobación no está implementada; no simularla como real. Puerta de publicación: publicación existente del 9/12, sin publicar de nuevo. No hemos encontrado una lista de versiones publicadas en esta versión de Copilot Studio: no prometerla. -->

---
layout: default
---

# Qué hacer el lunes

<div class="check-grid">
  <div>✓ Una batería de pruebas en Evaluate antes de cada cambio</div>
  <div>✓ Monitor y Application Insights para medir después</div>
  <div>✓ Reglas fuera del modelo para lo que no se negocia</div>
  <div>✓ Publicación con revisión de otra persona</div>
  <div>✓ Conectores protegidos por identidad</div>
  <div>✓ Un plan de vuelta atrás probado</div>
</div>

<SpeakerCue erika="resume usar, delegar, construir y gobernar" david="PASS técnico nunca autoriza cambios" />

<!-- Lo marcado como LIVE en esta charla solo cuenta como verificado tras un ensayo real autorizado. -->

---
layout: default
class: nc-official-slide
---

<ConferenceThanks />

<!-- Cierre original del organizador. La aprobación humana y Policy-as-Code siguen independientes del relato. -->
