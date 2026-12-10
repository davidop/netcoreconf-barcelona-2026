<script setup>
// Layered architecture for the projected deck: a reduced version of
// assets/diagrams/merlinops-stack.html, which is too dense for a 980×551 slide.
// Solid connectors are implemented flows; the dashed node is NOT implemented
// (docs/brand-guidelines.md). State follows docs/status.md as of 2026-12-09.
</script>

<template>
  <figure class="ad">
    <figcaption class="nc-sr-only">
      Arquitectura. Entrada: el agente de Microsoft Copilot Studio, en Teams y Microsoft 365 Copilot,
      delega la misión con un token de Microsoft Entra ID. Orquestación en .NET 10: la API de MerlinOps
      en Azure Container Apps ejecuta cuatro Guardianes deterministas con Microsoft Agent Framework.
      Gobernanza: una política YAML fail-closed decide; DENY termina en BLOCKED y PASS queda en espera de
      revisión humana. La aprobación humana con Microsoft Power Automate no está implementada.
      Modelos: Microsoft Foundry, con gpt-5-mini, explica la decisión pero no la toma.
      Observabilidad: Application Insights recibe la traza de cada misión por su traceId.
      En el portátil, Slidev Mission Control lee eventos de la API local o un Replay sintético,
      no las trazas de Application Insights.
    </figcaption>
    <div class="ad-grid" aria-hidden="true">
      <section class="ad-lane ad-in">
        <h3>Entrada</h3>
        <div class="ad-node"><span class="ad-tile"><ProductIcon name="microsoft-copilot-studio" :size="24" /></span><span><b>Microsoft Copilot Studio</b><small>Teams · Microsoft 365 Copilot</small></span></div>
        <div class="ad-node"><span class="ad-tile"><ProductIcon name="microsoft-entra-id" :size="24" /></span><span><b>Microsoft Entra ID</b><small>token OAuth</small></span></div>
      </section>

      <div class="ad-link ad-a1"><span>delega</span></div>

      <section class="ad-lane ad-orch">
        <h3>Orquestación · .NET 10</h3>
        <div class="ad-row">
          <div class="ad-node"><span class="ad-tile"><ProductIcon name="azure-container-apps" :size="24" /></span><span><b>Azure Container Apps</b><small>API MerlinOps</small></span></div>
          <span class="ad-inline-arrow">→</span>
          <div class="ad-node"><span class="ad-tile"><ProductIcon name="microsoft-agent-framework" :size="24" /></span><span><b>Microsoft Agent Framework</b><small>4 Guardianes</small></span></div>
        </div>
      </section>

      <div class="ad-link ad-a2"><span>pide explicación</span></div>

      <section class="ad-lane ad-model">
        <h3>Modelos</h3>
        <div class="ad-node"><span class="ad-tile"><ProductIcon name="microsoft-foundry" :size="24" /></span><span><b>Microsoft Foundry</b><small>explica, no decide</small></span></div>
      </section>

      <div class="ad-down"><span>evalúa</span></div>

      <section class="ad-lane ad-gov">
        <h3>Gobernanza</h3>
        <div class="ad-row">
          <div class="ad-node"><span class="ad-tile ad-tile--text">YAML</span><span><b>Política fail-closed</b><small>decide fuera del modelo</small></span></div>
          <span class="ad-inline-arrow">→</span>
          <div class="ad-outcomes">
            <span class="ad-chip ad-chip--deny">✕ DENY → BLOCKED</span>
            <span class="ad-chip ad-chip--pass">✓ PASS → espera revisión</span>
          </div>
          <span class="ad-inline-arrow ad-inline-arrow--future">⇢</span>
          <div class="ad-node ad-node--future"><span class="ad-tile"><ProductIcon name="microsoft-power-automate" :size="24" /></span><span><b>Microsoft Power Automate</b><small>aprobación · NO IMPLEMENTADO</small></span></div>
        </div>
      </section>

      <div class="ad-link ad-a3"><span>traza</span></div>

      <section class="ad-lane ad-obs">
        <h3>Observabilidad</h3>
        <div class="ad-node"><span class="ad-tile"><ProductIcon name="application-insights" :size="24" /></span><span><b>Application Insights</b><small>traza por traceId</small></span></div>
      </section>

      <section v-if="$slots.local" class="ad-lane ad-local">
        <h3>Portátil · local</h3>
        <p><slot name="local" /></p>
      </section>
    </div>
  </figure>
</template>

<style scoped>
/* Starts below the event logo, which reaches past the header rule on the right. */
.ad { margin: 1.3rem 0 0; }
.ad-grid {
  display: grid; align-items: stretch;
  grid-template-columns: 222px 46px 1fr 46px 190px;
  grid-template-areas:
    "in   a1   orch a2 model"
    ".    .    down .  ."
    "gov  gov  gov  a3 obs"
    "local local local local local";
  row-gap: 0;
}
.ad-in { grid-area: in; } .ad-orch { grid-area: orch; } .ad-model { grid-area: model; }
.ad-gov { grid-area: gov; } .ad-obs { grid-area: obs; } .ad-local { grid-area: local; margin-top: .5rem; }
.ad-a1 { grid-area: a1; } .ad-a2 { grid-area: a2; } .ad-a3 { grid-area: a3; } .ad-down { grid-area: down; }

.ad-lane {
  display: flex; flex-direction: column; justify-content: center; gap: .4rem;
  padding: .5rem .7rem .55rem; border-radius: 12px;
  background: var(--nc-card); border: 1px solid var(--nc-card-border);
}
.ad-orch, .ad-gov { border-color: var(--nc-warm); }
/* Local lane: one line, lighter, so it reads as context under the cloud path. */
.ad-local { flex-direction: row; align-items: center; gap: .8rem; padding: .4rem .7rem; background: rgba(16, 8, 58, .35); }
.ad-local p { margin: 0; font-size: .72rem; color: var(--nc-text-2); }
.ad-lane h3 {
  margin: 0; font-family: var(--nc-font-title); font-size: .66rem; font-weight: 600;
  letter-spacing: .08em; text-transform: uppercase; color: var(--nc-warm);
}
.ad-row { display: flex; align-items: center; gap: .55rem; }
.ad-node { display: flex; align-items: center; gap: .5rem; min-width: 0; }
.ad-node b { display: block; font-size: .76rem; line-height: 1.2; color: var(--nc-text); }
/* Secondary lines stay short so they can be projector-sized. */
.ad-node small { display: block; font-size: .68rem; line-height: 1.25; color: var(--nc-muted); }
/* Official icons on a light tile keep their own colours on the violet field. */
.ad-tile {
  flex: none; display: inline-flex; align-items: center; justify-content: center;
  width: 34px; height: 34px; border-radius: 8px; background: #fff;
}
.ad-tile--text { font-family: var(--nc-font-title); font-size: .56rem; font-weight: 700; color: #241358; }
.ad-inline-arrow { flex: none; color: var(--nc-warm); font-size: .9rem; }
.ad-outcomes { display: flex; flex-direction: column; gap: .3rem; }
.ad-chip { padding: 2px 7px; border-radius: 5px; font-size: .7rem; font-weight: 700; white-space: nowrap; }
.ad-chip--deny { background: #5e2534; color: #ffb1bb; }
.ad-chip--pass { background: #675424; color: #ffe4a8; }
/* Not implemented: dashed and muted, never drawn as a working flow. */
.ad-node--future { padding: .3rem .45rem; border: 1.5px dashed var(--nc-muted); border-radius: 10px; }
.ad-node--future .ad-tile { opacity: .75; }
.ad-inline-arrow--future { color: var(--nc-muted); }

/* Orthogonal connectors with their verb above the line. */
.ad-link { position: relative; align-self: center; height: 1px; margin: 0 4px; background: var(--nc-warm); }
.ad-link::after {
  content: ''; position: absolute; right: -1px; top: -4px;
  border: 4px solid transparent; border-left: 6px solid var(--nc-warm); border-right: 0;
}
.ad-link span {
  position: absolute; bottom: 4px; left: 50%; transform: translateX(-50%);
  font-size: .6rem; line-height: 1.1; color: var(--nc-warm); text-align: center; white-space: normal; width: 56px;
}
.ad-down { position: relative; justify-self: center; width: 1px; height: 20px; background: var(--nc-warm); }
.ad-down::after {
  content: ''; position: absolute; left: -4px; bottom: -1px;
  border: 4px solid transparent; border-top: 6px solid var(--nc-warm); border-bottom: 0;
}
.ad-down span { position: absolute; left: 8px; top: 50%; transform: translateY(-50%); font-size: .6rem; color: var(--nc-warm); }

/* Portrait reading mode (styles/reading.css): lanes stack in flow order. */
@media (orientation: portrait) and (max-width: 640px) {
  .ad-grid { display: flex; flex-direction: column; gap: .6rem; }
  .ad-in { order: 1; } .ad-orch { order: 2; } .ad-gov { order: 3; } .ad-model { order: 4; } .ad-obs { order: 5; } .ad-local { order: 6; flex-direction: column; align-items: flex-start; }
  .ad-local p { font-size: .85rem; }
  .ad-link, .ad-down { display: none; }
  .ad-row { flex-wrap: wrap; }
  .ad-node b { font-size: .9rem; }
  .ad-node small { font-size: .8rem; }
}
</style>
