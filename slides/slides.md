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

# La aprendiz y Merlín: dos perspectivas.

<div class="duel">
  <div class="duel-pane">
    <div class="duel-pane__who"><SpeakerAvatar who="erika" :size="64" /><div class="role">ÉRIKA · LA APRENDIZ</div></div>
    <h2>¿Qué necesita un buen agente de Copilot?</h2>
    <p>Érika, especialista M365 Copilot: caso de uso, delegación, experiencia, privacidad y criterios de aceptación. Érika propone la mejora y la ejecuta.</p>
  </div>
  <div class="duel-pane">
    <div class="duel-pane__who"><SpeakerAvatar who="david" :size="64" /><div class="role">DAVID · MERLÍN</div></div>
    <h2>¿Quién demuestra que la mejora es segura?</h2>
    <p>David revisa la evidencia de .NET + MAF, los Guardianes, la telemetría, las reglas independientes y el rollback local.</p>
  </div>
</div>

<div class="slide-caption">Érika domina la experiencia Copilot; aprende el motor de ingeniería de MerlinOps, no Copilot Studio.</div>

<SpeakerCue erika="define la experiencia Copilot y lanza las mejoras" david="controla MAF y las reglas" />

<!-- Diálogo alternado. No público interactuando con la infraestructura. -->

---
layout: default
---

# Presentamos a MerlinOps

<div class="mascot-layout">
  <MerlinOps3D status="planning" />
  <div>
    <h2>Un aprendiz. Cuatro guardianes.</h2>
    <p>El supervisor coordina especialistas en telemetría, FinOps, calidad y gobernanza.</p>
    <p><strong>No decide por encima de las políticas.</strong> Propone, mide, explica y pide aprobación.</p>
    <div class="tag-line">EL PERSONAJE REPRESENTA EVENTOS TÉCNICOS, NO UNA IA INFALIBLE</div>
  </div>
</div>

<SpeakerCue erika="define la misión de Copilot" david="presenta a los Guardianes" />

---
layout: default
---

# La arquitectura detrás del hechizo

<div class="arch-reason">
<div class="architecture">
  <div class="arch-node high"><span class="arch-title"><ProductIcon name="microsoft-copilot-studio" :size="22" />Microsoft Copilot Studio · Entrada</span><br><small>Conector con Entra · probado en Teams y Microsoft 365 Copilot</small></div>
  <div class="arch-arrow">↓ misión de incidencias</div>
  <div class="arch-node accent">MerlinOps · Microsoft Agent Framework · .NET 10<br><small>Reglas y workflows v1/v2 · datos sintéticos</small></div>
  <div class="arch-grid">
    <div>📈 Telemetry</div><div>💶 FinOps</div><div>🧪 Quality</div><div>🛡️ Governance</div>
  </div>
  <div class="arch-node"><span class="arch-title"><ProductIcon name="microsoft-foundry" :size="22" />Microsoft Foundry</span><br><small>Explica la decisión ya tomada · no decide</small></div>
  <div class="arch-arrow">↓ trazas en Application Insights</div>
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

<SpeakerCue erika="explica delegación, calidad y privacidad" david="razonar frente a workflow; el modelo no decide" />

<!-- Estado a 9/12: el agente publicado llama a la API alojada vía conector REST con Entra, verificado desde el panel de prueba, Microsoft 365 Copilot y Teams. En la API alojada, Foundry (gpt-5-mini) escribe una explicación después de que la política decide; no cambia la decisión y el coste no se mide. En #8 (API local) no interviene Foundry. Evaluación LOCAL_SYNTHETIC. A2A no construido. -->

---
layout: default
---

# El ciclo

<ol class="loop">
  <li>Medir</li>
  <li>Proponer</li>
  <li class="loop-act"><span>Acto 1</span>Evaluar</li>
  <li class="loop-act"><span>Acto 2</span>Reglas</li>
  <li>Aprobar</li>
  <li>Publicar</li>
  <li>Vigilar</li>
  <li class="loop-act"><span>Acto 3</span>Volver atrás</li>
</ol>

<div class="loop-captures">
  <div><b>Evaluar en Copilot Studio</b><CaptureFrame id="evaluate-compare" /></div>
  <div><b>Medir en Application Insights</b><CaptureFrame id="appinsights-deny" /></div>
</div>

<div class="slide-caption">Mejora supervisada inspirada en self-learning · las métricas sintéticas no son facturación ni telemetría de producción.</div>

<SpeakerCue erika="enseña Evaluate: misma batería, dos versiones" david="enseña de dónde sale la evidencia" />

<!-- Érika presenta la captura de Evaluate (versión publicada frente a borrador, sin publicar). David presenta Application Insights: telemetría de la API a la que llama el agente, no telemetría propia de Copilot Studio. -->

---
layout: default
---

# Mission Control

<div class="demo-context">Seleccionad un escenario y recorred la secuencia. El modo inicial es REPLAY de un dataset sintético versionado.</div>

<MissionControl />

<SpeakerCue erika="interpreta el resultado para el usuario" david="opera Replay solo en contingencia" />

<!-- Escena principal. Alternar la explicación de eventos y Quality Gates. En dev se puede ejecutar SIMULATED vía SSE. -->

---
layout: default
---

# Merlín: ¿de verdad ha aprendido MerlinOps?

<div class="demo-context">MerlinOps mejora su PROPIO workflow de resolución de incidencias. Cuatro Guardianes en MAF, evidencias iguales para v1/v2, telemetría de la ejecución local y políticas fuera del LLM.</div>

<IncidentImprovement />

<SpeakerCue erika="presenta el objetivo Copilot y ejecuta v1/v2" david="enseña trazas y 9 → 4" />

<!-- ÉRIKA (especialista en Copilot Studio): propone el caso empresarial, criterios UX y evaluación. ÉRIKA pulsa ▶ en cada acto. DAVID prepara MAF y lee la evidencia: 9→4 llamadas medidas a herramientas locales con un fixture sintético, DENY y rollback local. El flujo v2 actual es predefinido, NO autogenerado. Full LIVE Copilot/Foundry NO CONECTADO. -->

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
    <p><strong>SIMULATED:</strong> el incidente es ficticio. La vuelta atrás es real y local; nunca un rollback de Azure.</p>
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

<!-- David busca primero en Application Insights, por su traceId, la misión DENY del acto 2 (la ingesta tarda unos cinco minutos; si sale vacía, captura appinsights-deny). La misión PASS queda en AWAITING_HUMAN_REVIEW: el sistema se detiene y una persona decide. La aprobación no está implementada; no simularla como real. Historial de publicación: publicación existente del 9/12, sin publicar de nuevo. -->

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

<p class="footnote">Lo marcado como LIVE en esta charla solo cuenta como verificado tras un ensayo real autorizado.</p>

<SpeakerCue erika="resume usar, delegar, construir y gobernar" david="PASS técnico nunca autoriza cambios" />

---
layout: default
class: nc-official-slide
---

<ConferenceThanks />

<!-- Cierre original del organizador. La aprobación humana y Policy-as-Code siguen independientes del relato. -->
