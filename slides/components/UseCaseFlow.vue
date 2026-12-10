<script setup>
// End-to-end use case: one request from Teams / Microsoft 365 Copilot to the trace.
// The ordered list is the text alternative: steps read in flow order, arrows are decorative.
// State follows docs/status.md: since 2026-12-10 evaluation goes over A2A (connected agent) with the
// REST tools as fallback. The A2A call uses the connection that created it, and which identity it
// carries is unverified until the joint test, so the slide says "token de Entra", not "of whoever asks".
// Data is synthetic. The 503 symptom comes from the INC-2042 fixture in IncidentImprovementEngine.cs.
</script>

<template>
  <ol class="uc" aria-label="Caso de uso de principio a fin, en cuatro pasos">
    <li class="uc-step">
      <h2 class="uc-head"><span aria-hidden="true">①</span> Petición</h2>
      <p class="uc-quote">«Evalúa la propuesta para INC-2042»</p>
      <p class="uc-sub">Los pedidos fallan a ratos (503)</p>
      <p class="uc-sub">Teams · Microsoft 365 Copilot</p>
      <span class="uc-chip">INC-2042 · SINTÉTICO</span>
      <span class="uc-arrow" aria-hidden="true"><span>pide</span></span>
    </li>
    <li class="uc-step">
      <h2 class="uc-head"><span aria-hidden="true">②</span> Entrada</h2>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="microsoft-copilot-studio" :size="22" /></span><span><b>Microsoft Copilot Studio</b><small>agente publicado</small></span></div>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="microsoft-entra-id" :size="22" /></span><span><b>Microsoft Entra ID</b><small>token de Entra</small></span></div>
      <p class="uc-sub">agente conectado · REST de respaldo</p>
      <span class="uc-arrow" aria-hidden="true"><span>delega</span></span>
    </li>
    <li class="uc-step uc-step--core">
      <h2 class="uc-head"><span aria-hidden="true">③</span> Decisión</h2>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="azure-container-apps" :size="22" /></span><span><b>Azure Container Apps</b><small>API MerlinOps · .NET 10</small></span></div>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="microsoft-agent-framework" :size="22" /></span><span><b>Microsoft Agent Framework</b><small>4 Guardianes</small></span></div>
      <div class="uc-node uc-node--rule"><span class="uc-tile uc-tile--text" aria-hidden="true">YAML</span><span><b>Política YAML</b><small>decide</small></span></div>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="microsoft-foundry" :size="22" /></span><span><b>Microsoft Foundry</b><small>solo explica</small></span></div>
      <span class="uc-arrow" aria-hidden="true"><span>responde</span></span>
    </li>
    <li class="uc-step">
      <h2 class="uc-head"><span aria-hidden="true">④</span> Respuesta</h2>
      <p class="uc-result uc-result--pass"><span aria-hidden="true">✓</span> PASS → espera revisión</p>
      <p class="uc-result uc-result--deny"><span aria-hidden="true">✕</span> DENY → BLOCKED</p>
      <div class="uc-node"><span class="uc-tile"><ProductIcon name="application-insights" :size="22" /></span><span><b>Application Insights</b><small>la misión, por traceId</small></span></div>
    </li>
  </ol>
  <p class="uc-foot">Datos sintéticos · sin escrituras en la nube · el agente pide, el backend decide</p>
</template>

<style scoped>
.uc {
  list-style: none; margin: 1.6rem 0 0; padding: 0;
  display: grid; grid-template-columns: .95fr 1.05fr 1.2fr 1.15fr; gap: 0 56px;
}
.uc-step {
  position: relative; display: flex; flex-direction: column; gap: .45rem;
  margin: 0; padding: .75rem .7rem; border-radius: 14px;
  background: var(--nc-card); border: 1px solid var(--nc-card-border);
}
.uc-step--core { border-color: var(--nc-warm); }
.uc-head {
  margin: 0 0 .15rem; font-family: var(--nc-font-title); font-size: .78rem; font-weight: 600;
  letter-spacing: .06em; text-transform: uppercase; color: var(--nc-warm);
}
.uc-quote { margin: .2rem 0; font-family: var(--nc-font-title); font-size: 1.02rem; line-height: 1.3; color: var(--nc-text); }
.uc-sub { margin: 0; font-size: .72rem; color: var(--nc-muted); }
.uc-chip {
  align-self: flex-start; margin-top: auto; padding: 2px 7px; border-radius: 5px;
  font-size: .7rem; font-weight: 700; letter-spacing: .04em; line-height: 1.3;
  background: #304a6c; color: #d6dce5;
}
.uc-node { display: flex; align-items: center; gap: .5rem; }
.uc-node b { display: block; font-size: .76rem; line-height: 1.2; color: var(--nc-text); }
.uc-node small { display: block; font-size: .7rem; line-height: 1.25; color: var(--nc-muted); }
/* Official icons sit on a light tile so they keep their own colours on the violet field. */
.uc-tile {
  flex: none; display: inline-flex; align-items: center; justify-content: center;
  width: 34px; height: 34px; border-radius: 8px; background: #fff;
}
/* The YAML tile stands in for a product icon in a fixed 34 px tile: icon-sized, exempt from the 11 px text floor. */
.uc-tile--text { font-family: var(--nc-font-title); font-size: .55rem; font-weight: 700; color: #241358; }
.uc-node--rule b { color: var(--nc-warm); }
.uc-result {
  margin: 0; padding: 3px 7px; border-radius: 5px; font-size: .74rem; font-weight: 700;
}
.uc-result--pass { background: #675424; color: #ffe4a8; }
.uc-result--deny { background: #5e2534; color: #ffb1bb; }
/* Orthogonal connector into the next step, with its verb above the line. */
.uc-arrow {
  position: absolute; top: 50%; right: -56px; width: 56px; height: 1px;
  background: var(--nc-warm);
}
.uc-arrow::after {
  content: ''; position: absolute; right: -1px; top: -4px;
  border: 4px solid transparent; border-left: 6px solid var(--nc-warm); border-right: 0;
}
.uc-arrow span {
  position: absolute; bottom: 4px; left: 50%; transform: translateX(-50%);
  font-size: .7rem; color: var(--nc-warm); white-space: nowrap;
}
.uc-foot { margin: 1.2rem 0 0; font-size: .75rem; color: var(--nc-muted); text-align: center; }

/* Portrait reading mode (styles/reading.css): steps stack, connectors point down. */
@media (orientation: portrait) and (max-width: 640px) {
  .uc { grid-template-columns: 1fr; gap: 30px 0; }
  .uc-node b { font-size: .9rem; }
  .uc-node small, .uc-sub { font-size: .8rem; }
  .uc-arrow { top: auto; bottom: -30px; right: auto; left: 50%; width: 1px; height: 30px; }
  .uc-arrow::after { right: -4px; top: auto; bottom: -1px; border: 4px solid transparent; border-top: 6px solid var(--nc-warm); border-bottom: 0; }
  .uc-arrow span { bottom: auto; top: 50%; left: 10px; transform: translateY(-50%); }
}
</style>
