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

<!-- Nota para ponentes: “aprendiz” alude al motor de ingeniería de MerlinOps; Érika es experta en M365 Copilot y Copilot Studio. -->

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

<div class="architecture">
  <div class="arch-node high"><span class="arch-title"><ProductIcon name="microsoft-copilot-studio" :size="22" />Microsoft Copilot Studio · Entrada</span><br><small>A2A preferido / REST protegido (PENDIENTE)</small></div>
  <div class="arch-arrow">↓ misión de incidencias</div>
  <div class="arch-node accent">MerlinOps · Microsoft Agent Framework · .NET 10<br><small>Orquestación real local, workflows v1/v2</small></div>
  <div class="arch-grid">
    <div>📈 Telemetry</div><div>💶 FinOps</div><div>🧪 Quality</div><div>🛡️ Governance</div>
  </div>
  <div class="arch-node"><span class="arch-title"><ProductIcon name="microsoft-foundry" :size="22" />Microsoft Foundry · Modelos principal + respaldo</span><br><small>Inferencia real PENDIENTE DE VALIDAR</small></div>
  <div class="arch-arrow">↓ Policy-as-Code y Quality Gates en .NET</div>
  <div class="arch-node high">Slidev · Mission Control<br><small>Comparación, auditoría, gobernanza · SIMULATED / REPLAY</small></div>
</div>

<SpeakerCue erika="explica delegación, calidad y privacidad" david="explica MAF local y Foundry pendiente" />

<!-- Las rutas LIVE no se han comprobado. La demo local utiliza adaptadores deterministas. -->

---
layout: default
---

# Los tres hechizos

<div class="triple">
  <div class="scenario-card"><h2>01 · Menos vueltas</h2><p>Compara v1 y v2 con las mismas evidencias.</p><strong>MAF LOCAL</strong></div>
  <div class="scenario-card"><h2>02 · Hasta aquí</h2><p>Bloquea una propuesta que supera el límite de reintentos.</p><strong>DENY EN .NET</strong></div>
  <div class="scenario-card"><h2>03 · Vuelta a terreno seguro</h2><p>Demuestra la restauración de la versión local anterior.</p><strong>ROLLBACK LOCAL</strong></div>
</div>

<div class="slide-caption">Evidencias sintéticas; comparación y restauración en local. No son métricas de facturación.</div>

<SpeakerCue erika="presenta los tres actos" david="explica qué prueba cada uno" />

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
    <p>GitHub Policy-as-Code → evaluación determinista en backend → auditoría → alternativas seguras.</p>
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
    <h2>Quality Gate + Restauración local verificable</h2>
    <p>Se activa v2 en un manifiesto de pruebas local → degradación sintética → Quality Gate → restauración de v1 → comprobación SHA-256.</p>
    <p><strong>SIMULATED:</strong> el incidente es ficticio. La restauración del archivo es real y local; nunca un rollback de Azure.</p>
  </div>
</div>

<SpeakerCue erika="exige recuperar la confianza y lanza el rollback" david="comprueba la restauración y el SHA-256" />

---
layout: default
---

# ¿Cómo probamos que ha mejorado?

<div class="metrics-line">
  <div><strong>9 → 4</strong><small>Llamadas locales contadas (fixture)</small></div>
  <div><strong>55,6%</strong><small>Reducción de llamadas en el caso sintético</small></div>
  <div><strong>4/4</strong><small>Guardianes MAF completados</small></div>
</div>

<p><b>Tiempo de proceso</b>: medido localmente en cada ejecución; no representa latencia cloud.</p>
<p><b>Foundry</b>: tokens, coste y latencia solo cuando la inferencia real esté conectada y verificada. Presupuesto objetivo: 115 €/mes.</p>

<SpeakerCue erika="interpreta el valor y la adopción" david="presenta medidas locales, sin coste ficticio" />

---
layout: default
---

# Qué probar antes de darlo por bueno

<div class="check-grid">
  <div>✓ Tests de políticas y escenarios</div>
  <div>✓ Contratos de eventos</div>
  <div>✓ Replay sin conexión</div>
  <div>✓ Accesibilidad + movimiento reducido</div>
  <div>✓ Conectores protegidos por identidad</div>
  <div>✓ Ensayo general con contingencia</div>
</div>

<p class="footnote">Las capacidades marcadas como LIVE solo se considerarán verificadas tras un ensayo real autorizado.</p>

<SpeakerCue erika="resume usar, delegar, construir y gobernar" david="PASS técnico nunca autoriza cambios" />

---
layout: default
class: nc-official-slide
---

<ConferenceThanks />

<!-- Cierre original del organizador. La aprobación humana y Policy-as-Code siguen independientes del relato. -->
