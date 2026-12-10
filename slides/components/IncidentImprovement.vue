<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { useStageSync } from '../composables/useStageSync'

type Version = {
  version: string
  toolCalls: number
  observedLocalDurationMs: number
  durationProvenance: string
  qualityScore: number
  mafGuardiansCompleted: number
  toolTrace: string[]
}
type Audit = { sequence: number, kind: string, message: string, gate: string, provenance: string }
type Report = {
  id: string
  caseId: string
  incidentId: string
  service: string
  mode: string
  evidenceSha256: string
  v1: Version
  v2: Version
  toolCallReductionPercent: number
  technicalDecision: string
  decisionReason: string
  proposedChange: string
  outcome: string
  humanApproval: string
  foundry: { provider: string, plannedProject: string, status: string, inputTokens: number|null, outputTokens: number|null }
  rollback?: { verified:boolean, restoredVersion:string, expectedSha256?:string, actualSha256?:string } | null
  // Quality of v2 after it goes live in the regression case (Act 3); absent in the other cases.
  regressionQualityScore?: number | null
  audit: Audit[]
}
const API = 'http://localhost:5080'
const REQUEST_TIMEOUT_MS = 15000
const scenario = ref('incident-improvement')
const comparison = ref<Report | null>(null)
const processing = ref(false)
const error = ref('')
let request: AbortController | undefined
const localhost = computed(() => typeof location !== 'undefined'
  && ['localhost', '127.0.0.1'].includes(location.hostname))

// Same number style as the rest of the deck (55,6%, 1.234 ms).
const decimal = new Intl.NumberFormat('es-ES', { maximumFractionDigits: 1 })
const integer = new Intl.NumberFormat('es-ES', { maximumFractionDigits: 0 })
const pct = (value: number) => decimal.format(value) + '%'
const ms = (value: number) => integer.format(value) + ' ms'
// A fingerprint short enough to read aloud and compare from the room: first 8 and last 4 hex digits.
const fingerprint = (sha?: string) => sha && sha.length > 12 ? `${sha.slice(0, 8)}…${sha.slice(-4)}` : (sha ?? '—')
const regressed = computed(() => typeof comparison.value?.regressionQualityScore === 'number'
  ? comparison.value.regressionQualityScore : null)

const announcement = computed(() => {
  if (processing.value) return 'Ejecutando la comparación v1 contra v2.'
  if (comparison.value) return `Comparación completada: ${comparison.value.technicalDecision} · ${comparison.value.outcome}.`
  return ''
})

function isReport(value: unknown): value is Report {
  const r = value as Report
  return !!r && typeof r.id === 'string' && typeof r.mode === 'string'
    && typeof r.v1?.toolCalls === 'number' && typeof r.v2?.toolCalls === 'number'
    && typeof r.toolCallReductionPercent === 'number' && typeof r.technicalDecision === 'string'
    && typeof r.foundry?.status === 'string' && Array.isArray(r.audit)
}
function clear() { comparison.value = null; error.value = '' }
async function execute() {
  if (!localhost.value || processing.value) return
  processing.value = true
  clear()
  request?.abort()
  request = new AbortController()
  const timeout = setTimeout(() => request?.abort('timeout'), REQUEST_TIMEOUT_MS)
  try {
    const response = await fetch(API + '/api/incident/compare', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({caseId:scenario.value}),
      signal: request.signal,
    })
    if (!response.ok) throw new Error(`La API de MerlinOps ha rechazado el escenario (HTTP ${response.status}).`)
    const result = await response.json().catch(() => null)
    if (!isReport(result)) throw new Error('La respuesta de la API no tiene el formato esperado; no se muestra nada.')
    if (result.mode !== 'SIMULATED' || result.foundry.status !== 'NOT_CONNECTED')
      throw new Error('Origen de ejecución no reconocido; no se muestran resultados.')
    comparison.value = result
  } catch (err) {
    if (request?.signal.aborted && request.signal.reason !== 'timeout') return
    error.value = request?.signal.reason === 'timeout'
      ? `La API local no ha respondido en ${REQUEST_TIMEOUT_MS / 1000} s.`
      : err instanceof TypeError
        ? 'No hay conexión con la API local (localhost:5080). Comprueba que está arrancada y que el deck se sirve en el puerto 3030 (CORS).'
        : err instanceof Error ? err.message : 'Error de comunicación con la API local.'
  } finally {
    clearTimeout(timeout)
    processing.value = false
  }
}
onBeforeUnmount(() => request?.abort())

const scenarioNames: Record<string, string> = {
  'incident-improvement': '01 · Optimización supervisada',
  'incident-policy-block': '02 · Merlín bloquea un riesgo',
  'incident-regression': '03 · Regresión y rollback local',
  'incident-missing-evidence': '04 · Evidencia ausente',
}
// With Slidev's presenter view open, the projected panel mirrors the presenter's panel and shows no controls.
type StageState = { scenario: string, comparison: Report | null, processing: boolean, error: string }
const { readOnly } = useStageSync<StageState>('incident-improvement',
  () => ({ scenario: scenario.value, comparison: comparison.value, processing: processing.value, error: error.value }),
  state => {
    // The mirror applies the same checks as a direct call: an unexpected payload shows nothing.
    const valid = state.comparison === null || (isReport(state.comparison)
      && state.comparison.mode === 'SIMULATED' && state.comparison.foundry.status === 'NOT_CONNECTED')
    scenario.value = state.scenario in scenarioNames ? state.scenario : 'incident-improvement'
    comparison.value = valid ? state.comparison : null
    processing.value = state.processing
    error.value = valid ? state.error : 'Estado recibido de la vista de presentador con formato inesperado; no se muestra nada.'
  })
// A mirror never runs anything of its own.
watch(readOnly, mirror => { if (mirror) request?.abort() })
</script>

<template>
  <section class="incident" aria-label="MerlinOps: mejora supervisada de un workflow de incidencias" :aria-busy="processing">
    <header class="heading">
      <div><strong>COMPARAR EL WORKFLOW · INC-2042</strong><small>v1 frente a v2 de MerlinOps · incidencia en order-processing · Guardianes y Quality Gates</small></div>
      <span class="provenance">LOCAL · SIMULATED</span>
    </header>
    <ul class="pipeline" aria-label="Estado de los tres productos">
      <li>Copilot Studio <b>CONECTADO · FUERA DE ESTE PANEL</b></li>
      <li>MAF <b>REAL · LOCAL</b></li>
      <li>Foundry <b>CONECTADO · FUERA DE ESTE PANEL</b></li>
    </ul>
    <div v-if="readOnly" class="controls controls--projection">
      <span>MISIÓN</span><strong>{{ scenarioNames[scenario] }}</strong>
      <span v-if="processing" class="running">Ejecutando MAF…</span>
    </div>
    <div v-else class="controls">
      <label for="incident-scenario">MISIÓN</label>
      <select id="incident-scenario" v-model="scenario" @change="clear">
        <option value="incident-improvement">01 · Optimización supervisada</option>
        <option value="incident-policy-block">02 · Merlín bloquea un riesgo</option>
        <option value="incident-regression">03 · Regresión y rollback local</option>
        <option value="incident-missing-evidence">04 · Evidencia ausente</option>
      </select>
      <button type="button" :disabled="!localhost || processing" @click="execute">
        <template v-if="processing">Ejecutando MAF…</template>
        <template v-else><span aria-hidden="true">▶ </span>Ejecutar v1 vs v2</template>
      </button>
    </div>
    <p class="nc-sr-only" role="status">{{ announcement }}</p>

    <div v-if="comparison" class="results">
      <div class="stats">
        <div><small>v1 · LLAMADAS LOCALES</small><strong>{{comparison.v1.toolCalls}}</strong></div>
        <div class="highlight"><small>LLAMADAS EVITADAS</small><strong>{{pct(comparison.toolCallReductionPercent)}}</strong></div>
        <div><small>v2 · LLAMADAS LOCALES</small><strong>{{comparison.v2.toolCalls}}</strong></div>
      </div>
      <div class="smallstats">
        <span>v1 {{ms(comparison.v1.observedLocalDurationMs)}} · v2 {{ms(comparison.v2.observedLocalDurationMs)}}</span>
        <span v-if="regressed !== null">4/4 Guardianes MAF · calidad de v2 antes {{pct(comparison.v2.qualityScore*100)}}, después {{pct(regressed*100)}}</span>
        <span v-else>4/4 Guardianes MAF · calidad {{pct(comparison.v2.qualityScore*100)}}</span>
      </div>
      <div class="decision" :class="{ blocked: comparison.technicalDecision === 'DENY' }" role="group" tabindex="0" data-key-scope aria-label="Decisión técnica">
        <div v-if="comparison.rollback" class="recovery" role="group" aria-label="Vuelta atrás local">
          <p><strong>{{comparison.technicalDecision}} · {{comparison.outcome}}</strong>
            <template v-if="regressed !== null"> · la calidad de v2 cae a <b>{{pct(regressed*100)}}</b>: vuelve v1</template></p>
          <p>SHA-256 esperado <code>{{fingerprint(comparison.rollback.expectedSha256)}}</code> · activo <code>{{fingerprint(comparison.rollback.actualSha256)}}</code>
            · <b>{{comparison.rollback.verified ? 'coinciden' : 'NO COINCIDEN'}}</b></p>
        </div>
        <strong v-if="!comparison.rollback">{{comparison.technicalDecision}} · {{comparison.outcome}}</strong>
        <!-- The governance line comes right after the verdict so it is never below the fold; only the details scroll. -->
        <p v-if="!comparison.rollback && comparison.technicalDecision==='PASS'">
          La evaluación técnica NO constituye autorización. Estado humano: {{comparison.humanApproval}}.
        </p>
        <p v-if="!comparison.rollback">{{comparison.decisionReason}} · {{comparison.proposedChange}}</p>
      </div>
      <ol class="audit" aria-label="Trazabilidad y eventos del workflow" tabindex="0" data-key-scope>
        <li v-for="e in comparison.audit" :key="e.sequence">{{e.sequence}} · {{e.kind}}</li>
      </ol>
      <div class="footnote">Trace: {{comparison.id.slice(0,12)}}… · tiempo local medido sobre herramientas sintéticas · sin Foundry en esta ejecución · sin cambios cloud</div>
    </div>

    <div v-else class="intro">
      <strong>¿Puede MerlinOps mejorar su propia forma de resolver incidencias?</strong>
      <p>Misma incidencia, mismas pruebas. v1 repite diagnósticos; v2 reutiliza las evidencias con una versión predefinida del workflow. Quien propone la mejora no la aprueba.</p>
      <div class="baseline">v1 · 9 llamadas <span aria-hidden="true">→</span><span class="nc-sr-only">frente a</span> v2 · 4 llamadas</div>
      <p class="hint">{{localhost ? 'Ejecuta el workflow local .NET + MAF para obtener evidencias.' : 'Vista pública de respaldo: la ejecución requiere Slidev y API locales.'}}</p>
    </div>
    <p v-if="error" role="alert" class="error">{{error}} Puedes reintentarlo o usar el Replay sintético de Mission Control.</p>
    <footer>.NET evalúa las políticas · sin modificación autónoma ni cambios cloud</footer>
  </section>
</template>

<style scoped>
.incident{height:410px;display:flex;flex-direction:column;gap:6px;padding:12px 16px;border-radius:18px;background:linear-gradient(130deg,#140a48,#22186e);border:1px solid #7a62d6;color:#e6f4ff;font-size:12px;box-shadow:0 15px 40px #0b04286e;overflow:hidden}
.heading{display:flex;justify-content:space-between;align-items:center;gap:12px}.heading strong{display:block;color:#8be7ed;font-size:14px;letter-spacing:.04em}.heading small{display:block;color:#b3cee3;font-size:11px;line-height:1.3}.provenance{font-size:11px;font-weight:700;border:1px solid #8a6d44;color:#ffe0b3;border-radius:18px;padding:5px 10px;white-space:nowrap}
.pipeline{display:grid;grid-template-columns:repeat(3,1fr);gap:7px;margin:0;padding:0;list-style:none}.pipeline li{margin:0;border-radius:7px;background:#2a1e74;padding:5px 7px;text-align:center;font-size:11px}.pipeline b{display:block;font-size:11px;margin-top:2px;color:#ffd69b}.pipeline li:nth-child(2) b{color:#91f4d2}
.controls{display:flex;align-items:center;gap:8px;flex-wrap:wrap}.controls--projection{min-height:33px}.controls--projection span{font-size:11px;color:#a9c1d9}.controls--projection strong{color:#fff;font-weight:600}.controls--projection .running{color:#ffe0ab;font-weight:700}.controls label{font-size:11px;color:#a9c1d9}.controls select,.controls button{font:inherit;background:#2c2080;border:1px solid #6a58c0;color:#fff;border-radius:7px;padding:7px 9px}.controls select{max-width:240px}.controls button{font-weight:700;cursor:pointer}.controls button:disabled{opacity:.5;cursor:not-allowed}.controls button:focus-visible,.controls select:focus-visible,.decision:focus-visible,.audit:focus-visible{outline:2px solid white;outline-offset:2px}
.results{display:flex;flex-direction:column;gap:6px;min-height:0;flex:1}.stats{display:grid;grid-template-columns:1fr 1.1fr 1fr;gap:8px}.stats>div{background:#2a1e74;border:1px solid #5a4ab0;border-radius:9px;text-align:center;padding:7px}.stats small{display:block;font-size:11px;line-height:1.2;color:#b7d0df}.stats strong{display:block;font-size:30px;line-height:1.05}.stats .highlight{background:#104c4e;border-color:#37918a}.stats .highlight strong{color:#9af4d5}.smallstats{display:flex;justify-content:space-between;gap:5px;font-size:11px;color:#bde3f3}.decision{background:#134a44;border-left:3px solid #42bda5;padding:6px 8px;max-height:105px;overflow:auto;overflow-wrap:anywhere}.decision.blocked{background:#542636;border-color:#f67f89}.decision strong{font-size:13px}.decision p{font-size:12px;margin:4px 0}.decision:has(.recovery){flex:none;max-height:none;padding:5px 8px}.recovery p{font-size:13px;margin:0;line-height:1.4}.recovery b{color:#9af4d5}.recovery code{font-size:13px;color:#fff;background:#0b2f2b;padding:0 4px;border-radius:4px}.audit{flex:none;display:flex;gap:5px;overflow:auto;white-space:nowrap;margin:0;padding:0 0 2px;list-style:none}.audit li{margin:0;flex:none;padding:5px 7px;border:1px solid #5a4ab0;border-radius:6px;background:#2a1e74;font-size:11px}.footnote{font-size:11px;color:#bdcfe2}
.intro{flex:1;display:flex;flex-direction:column;justify-content:center;gap:10px;text-align:center;padding:14px;background:#241a6c;border-radius:12px}.intro strong{font-size:20px}.intro p{max-width:560px;margin:0 auto;font-size:12px}.baseline{font-size:17px;font-weight:700;color:#a1f4df}.baseline span[aria-hidden]{padding:0 12px;color:#fff}.intro .hint{font-size:11px;color:#f5d4a7}
.error{color:#ffb8bd;margin:0}.incident footer{border-top:1px solid #5a46b0;padding-top:5px;text-align:center;color:#b7d4e2;font-size:11px}
@media (prefers-reduced-motion:reduce){*{animation:none!important;transition:none!important}}
/* Portrait reading mode on phones (see styles/reading.css): one column, 44 px
   controls, and the audit trail wraps instead of scrolling sideways. */
@media (orientation:portrait) and (max-width:640px){
  .incident{height:auto;gap:12px;padding:14px;font-size:14px}
  .heading{flex-direction:column;align-items:flex-start;gap:8px}.heading strong{font-size:14px}.heading small{font-size:12px;margin-top:2px}.provenance{font-size:11px}
  .pipeline{grid-template-columns:minmax(0,1fr);gap:6px}
  .pipeline li{display:flex;justify-content:space-between;align-items:center;gap:12px;padding:9px 12px;text-align:left;font-size:14px}
  .pipeline b{display:inline;margin:0;font-size:11px;text-align:right}
  .controls{display:grid;grid-template-columns:minmax(0,1fr);gap:8px}
  .controls label{font-size:11px}
  .controls select,.controls button{min-height:44px;max-width:none;font-size:15px}
  .stats small{font-size:11px}.stats strong{font-size:28px}
  .smallstats{flex-direction:column;gap:4px;font-size:12px}
  .decision{max-height:none;padding:10px 12px}.decision strong{font-size:14px}.decision p{font-size:13px}
  .audit{flex-wrap:wrap;white-space:normal;overflow:visible}.audit li{font-size:12px}
  .footnote{font-size:11px}
  .intro{padding:18px 14px}.intro strong{font-size:19px}.intro p{font-size:14px}.baseline{font-size:16px}.intro .hint{font-size:12px}
  .error{font-size:13px}
  .incident footer{font-size:12px;padding-top:8px}
}
</style>
