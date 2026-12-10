<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import replay from '../data/replay.json'
import MerlinOps3D from './MerlinOps3D.vue'
import { useStageSync } from '../composables/useStageSync'

type Event = { sequence:number, kind:string, agent:string, message:string, gate:string, metric?:number, traceId:string }
/** sseScenario: the API simulation run by the developer-only SIMULATED SSE button (an older story than the acts). */
type Scenario = { id:string, name:string, status:string, sseScenario?:string, events:Event[] }
const API = 'http://localhost:5080'
const REQUEST_TIMEOUT_MS = 8000
/** EventSource reconnects by itself and sends Last-Event-ID; after this many drops without progress, give up. */
const MAX_RECONNECTS = 5
const scenarios = replay.scenarios as Scenario[]
const selected = ref(0)
const position = ref(0)
const running = ref(false)
const connecting = ref(false)
const provenance = ref<'REPLAY'|'SIMULATED'>('REPLAY')
const currentEvents = ref<Event[]>(scenarios[0].events)
const error = ref('')
const reconnecting = ref(false)
let reconnects = 0
let lastSequence = 0
let ticker:ReturnType<typeof setInterval>|undefined
let stream:EventSource|undefined
let request:AbortController|undefined

const visible = computed(() => currentEvents.value.slice(0,position.value))
const last = computed(() => visible.value.at(-1))
const gate = computed(() => [...visible.value].reverse().find(x => x.gate !== 'NONE'))
/** Hue carries state only (DESIGN.md, State-Only Colour Rule): unknown or absent gates read as waiting, never as PASS. */
const gateState = computed(() => ({ PASS:'pass', DENY:'deny', PENDING:'pending' } as Record<string,string>)[gate.value?.gate ?? ''] ?? 'waiting')
const percent = computed(() => currentEvents.value.length ? Math.round(position.value/currentEvents.value.length*100) : 0)
const visualState = computed(() => {
  const event = last.value
  if (event?.kind === 'mission.recovered' || event?.kind.includes('rollback')) return 'rollback'
  if (event?.kind === 'mission.blocked' || event?.gate === 'DENY') return 'blocked'
  if (event?.kind === 'mission.completed') return 'success'
  if (event?.kind.startsWith('approval')) return 'approval'
  return 'planning'
})
const localApiEnabled = computed(() => typeof location !== 'undefined' && ['localhost','127.0.0.1'].includes(location.hostname))
// Off on stage: the SSE simulation tells an older story than the three acts. Developers open #11 with ?sse.
const sseEnabled = computed(() => localApiEnabled.value && new URLSearchParams(location.search).has('sse'))
const reconnectNotice = computed(() => reconnecting.value
  ? `Reconectando con la API local… se reanuda tras el evento ${shownLastSequence.value}, sin repetir eventos.` : '')
const resetLabel = computed(() => provenance.value === 'REPLAY' ? 'Reiniciar el replay' : 'Volver al replay sintético')

function isMissionEvent(value: unknown): value is Event {
  const e = value as Event
  return !!e && typeof e.sequence === 'number' && typeof e.kind === 'string'
    && typeof e.agent === 'string' && typeof e.message === 'string' && typeof e.gate === 'string'
}
function stop() {
  if (ticker) clearInterval(ticker)
  ticker = undefined
  running.value = false
  reconnecting.value = false
  stream?.close()
  stream = undefined
}
function changeScenario(index:number) {
  stop()
  request?.abort()
  connecting.value = false
  selected.value = index
  provenance.value = 'REPLAY'
  currentEvents.value = scenarios[index].events
  position.value = 0
  error.value = ''
}
/** Discards whatever the SIMULATED run produced and puts the versioned replay back. */
function fallBackToReplay(message:string) {
  changeScenario(selected.value)
  error.value = message
}
function next() {
  if(position.value < currentEvents.value.length) position.value++
  else stop()
}
function previous() { position.value = Math.max(0,position.value-1) }
function play() {
  stop()
  if(position.value >= currentEvents.value.length) position.value = 0
  running.value = true
  ticker = setInterval(next, 900)
}
function reset() { changeScenario(selected.value) }

async function simulateViaSse() {
  if(!sseEnabled.value || connecting.value) return
  stop()
  request?.abort()
  request = new AbortController()
  const timeout = setTimeout(() => request?.abort('timeout'), REQUEST_TIMEOUT_MS)
  error.value = ''
  connecting.value = true
  try {
    const response = await fetch(API+'/api/runs/maf-stream', {
      method:'POST',headers:{'Content-Type':'application/json'},
      body:JSON.stringify({scenario:scenarios[selected.value].sseScenario ?? scenarios[selected.value].id}),
      signal:request.signal,
    })
    if(!response.ok) throw new Error(`La API local ha rechazado el escenario (HTTP ${response.status}).`)
    const run = await response.json().catch(() => null) as { id?:string } | null
    if(!run?.id) throw new Error('La API local no ha devuelto un identificador de ejecución.')
    currentEvents.value = []
    position.value = 0
    provenance.value = 'SIMULATED'
    reconnects = 0
    lastSequence = 0
    stream = new EventSource(API+'/api/runs/'+encodeURIComponent(run.id)+'/stream')
    stream.addEventListener('mission',(evt:MessageEvent) => {
      let message: { mode?:string, missionEvent?:unknown } | null = null
      try { message = JSON.parse(evt.data) } catch { message = null }
      if(message?.mode !== 'SIMULATED' || !isMissionEvent(message.missionEvent)) {
        fallBackToReplay('Evento con procedencia no válida: descartado. Replay sintético restaurado.')
        return
      }
      // After a reconnect the API resumes from Last-Event-ID; never show an event twice or out of order.
      if(message.missionEvent.sequence <= lastSequence) return
      lastSequence = message.missionEvent.sequence
      reconnects = 0
      reconnecting.value = false
      currentEvents.value = [...currentEvents.value,message.missionEvent]
      position.value = currentEvents.value.length
    })
    stream.addEventListener('complete',()=>{reconnecting.value=false;stream?.close();stream=undefined})
    stream.onerror = () => {
      const received = currentEvents.value.length
      // CONNECTING: the browser is already retrying with Last-Event-ID. CLOSED: fatal (404, wrong type).
      // With no event yet there is nothing to resume, so fall back at once, as on stage before.
      if(received > 0 && stream?.readyState === EventSource.CONNECTING && reconnects < MAX_RECONNECTS) {
        reconnects++
        reconnecting.value = true
        return
      }
      reconnecting.value = false
      stream?.close();stream=undefined
      if(received === 0) fallBackToReplay('El stream SIMULATED no ha enviado eventos. Replay sintético restaurado.')
      else error.value = `Stream SIMULATED cortado tras ${received} eventos. ↺ vuelve al replay sintético.`
    }
  } catch(e) {
    if(request?.signal.aborted && request.signal.reason !== 'timeout') return
    const message = request?.signal.reason === 'timeout'
      ? `La API local no ha respondido en ${REQUEST_TIMEOUT_MS/1000} s.`
      : e instanceof TypeError
        ? 'Sin conexión con la API local (:5080; el deck debe servirse en :3030).'
        : e instanceof Error ? e.message : 'Error desconocido en la API local.'
    fallBackToReplay(message+' Replay sintético restaurado.')
  } finally {
    clearTimeout(timeout)
    connecting.value = false
  }
}
onBeforeUnmount(() => { stop(); request?.abort() })

// With Slidev's presenter view open, the projected panel mirrors the presenter's panel and shows no controls.
type StageState = { selected:number, position:number, provenance:'REPLAY'|'SIMULATED', events:Event[]|null,
  error:string, reconnecting:boolean, lastSequence:number, running:boolean, connecting:boolean }
const mirroredLastSequence = ref(0)
const isCount = (value: unknown) => typeof value === 'number' && Number.isFinite(value) && value >= 0
function isStageState(value: unknown): value is StageState {
  const s = value as StageState
  return !!s && Number.isInteger(s.selected) && s.selected >= 0 && s.selected < scenarios.length
    && (s.provenance === 'REPLAY' || s.provenance === 'SIMULATED')
    // SIMULATED events travel; REPLAY events come from the projected deck itself.
    && (s.provenance === 'SIMULATED'
      ? Array.isArray(s.events) && s.events.every(isMissionEvent)
      : s.events === null)
    && isCount(s.position) && isCount(s.lastSequence)
    && typeof s.error === 'string' && typeof s.reconnecting === 'boolean'
    && typeof s.running === 'boolean' && typeof s.connecting === 'boolean'
}
const { readOnly } = useStageSync<StageState>('mission-control', () => ({
  selected:selected.value, position:position.value, provenance:provenance.value,
  // Replay events are already in the projected deck; only SIMULATED events travel.
  events:provenance.value === 'SIMULATED' ? currentEvents.value : null,
  error:error.value, reconnecting:reconnecting.value, lastSequence, running:running.value, connecting:connecting.value,
}), state => {
  // Fail closed, like a direct API call: an unexpected payload shows no events and says so.
  if(!isStageState(state)) {
    provenance.value = 'REPLAY'
    currentEvents.value = []
    position.value = 0
    reconnecting.value = false
    running.value = false
    connecting.value = false
    error.value = 'Estado recibido de la vista de presentador con formato inesperado; no se muestra nada.'
    return
  }
  selected.value = state.selected
  provenance.value = state.provenance
  currentEvents.value = state.events ?? scenarios[state.selected]?.events ?? []
  position.value = Math.min(state.position, currentEvents.value.length)
  error.value = state.error
  reconnecting.value = state.reconnecting
  mirroredLastSequence.value = state.lastSequence
  running.value = state.running
  connecting.value = state.connecting
})
// A mirror never runs anything of its own.
watch(readOnly, mirror => { if(mirror) { stop(); request?.abort() } })
const shownLastSequence = computed(() => readOnly.value ? mirroredLastSequence.value : lastSequence)
</script>

<template>
  <section class="mission" aria-label="Mission Control MerlinOps">
    <header class="mission-header">
      <div class="mission-title"><span class="signal" aria-hidden="true"></span><strong>MERLINOPS</strong><span>MISSION CONTROL</span></div>
      <div class="mode" role="status"><span class="nc-sr-only">Origen de datos: </span>{{ provenance }} · SYNTHETIC</div>
    </header>

    <div v-if="readOnly" class="mission-commands mission-commands--projection">
      <span>ESCENARIO</span><strong>{{ scenarios[selected]?.name }}</strong>
    </div>
    <div v-else class="mission-commands">
      <label for="mission-scenario">ESCENARIO</label>
      <select id="mission-scenario" :value="selected" @change="changeScenario(Number(($event.target as HTMLSelectElement).value))">
        <option v-for="(scene,index) in scenarios" :key="scene.id" :value="index">{{scene.name}}</option>
      </select>
      <button type="button" @click="play" :disabled="provenance!=='REPLAY'"><span aria-hidden="true">▶ </span>Reproducir</button>
      <button type="button" @click="stop" :disabled="!running"><span aria-hidden="true">Ⅱ </span>Pausar</button>
      <button type="button" @click="previous" :disabled="provenance!=='REPLAY' || position===0" aria-label="Evento anterior" title="Evento anterior">‹</button>
      <button type="button" @click="next" :disabled="provenance!=='REPLAY' || position>=currentEvents.length" aria-label="Evento siguiente" title="Evento siguiente">›</button>
      <button type="button" @click="reset" :aria-label="resetLabel" :title="resetLabel">↺</button>
      <button v-if="sseEnabled" type="button" class="simulate" @click="simulateViaSse" :disabled="connecting" :aria-busy="connecting">
        {{ connecting ? 'Conectando…' : 'SIMULATED SSE' }}
      </button>
    </div>

    <div class="mission-body">
      <div class="agent-focus">
        <MerlinOps3D :status="visualState" />
        <div class="agent-label"><strong>MerlinOps</strong><small>Supervisor multiagente</small></div>
        <ul class="guardian-chips" aria-label="Guardianes"><li>Telemetry</li><li>FinOps</li><li>Quality</li><li>Governance</li></ul>
      </div>
      <div class="telemetry">
        <div class="metric-row">
          <div><small>EVENTOS</small><strong>{{position}} / {{currentEvents.length}}</strong></div>
          <div><small>QUALITY GATE</small><strong :class="['gate-value',gateState]">{{gate?.gate || 'WAITING'}}</strong></div>
          <div><small>PROGRESO</small><strong>{{percent}}%</strong></div>
        </div>
        <div class="track" role="progressbar" aria-label="Progreso del replay" :aria-valuenow="percent" aria-valuemin="0" aria-valuemax="100"><span :style="{width:percent+'%'}"></span></div>
        <div class="timeline" role="log" aria-label="Decisiones de los Guardianes" aria-relevant="additions" tabindex="0" data-key-scope>
          <div v-for="event in [...visible].reverse()" :key="event.sequence" class="event-row">
            <span class="sequence">{{String(event.sequence).padStart(2,'0')}}</span>
            <div><b>{{event.agent}}</b><p>{{event.message}}</p></div>
            <span v-if="event.gate!=='NONE'" :class="['gate',event.gate.toLowerCase()]">{{event.gate}}</span>
          </div>
          <p v-if="!visible.length" class="empty">Pulsa Reproducir para seguir las decisiones de los Guardianes.</p>
        </div>
      </div>
    </div>
    <footer class="mission-footer">
      <span class="nc-sr-only" role="status">{{ reconnectNotice }}</span>
      <span v-if="error" role="alert" class="mission-error" :title="error">{{error}}</span>
      <span v-else-if="reconnecting" class="mission-reconnecting" aria-hidden="true">RECONECTANDO · TRAS EL EVENTO {{ shownLastSequence }}</span>
      <span v-else>{{last?.kind ?? 'READY'}}</span>
      <span class="mission-truth">DATOS FICTICIOS · SIN CAMBIOS AZURE · LIVE DESHABILITADO</span>
    </footer>
  </section>
</template>

<style scoped>
.mission{height:424px;display:flex;flex-direction:column;background:linear-gradient(135deg,#170c4f,#22186e);border:1px solid #7a62d6;border-radius:18px;overflow:hidden;box-shadow:0 25px 50px #0b04288f;color:#e6f3ff;font-size:13px}
.mission-header{display:flex;justify-content:space-between;align-items:center;padding:11px 18px;background:#2a1d78;border-bottom:1px solid #5a46b0}
.mission-title{display:flex;gap:12px;align-items:center;letter-spacing:.07em}.mission-title>strong{color:#78e7f7;letter-spacing:.14em}.mission-title>span:last-child{font-size:11px;color:#a6beda}
.signal{width:8px;height:8px;border-radius:50%;background:#6fe6cd;box-shadow:0 0 10px #50ddb8}
.mode{font-size:11px;color:#ffe0ab;font-weight:700;border:1px solid #b48354;padding:5px 9px;border-radius:18px}
.mission-commands{display:flex;gap:7px;align-items:center;padding:8px 15px;flex-wrap:wrap}
.mission-commands label{color:#a0b7d3;font-size:11px}
.mission-commands--projection{min-height:39px}.mission-commands--projection span{color:#a0b7d3;font-size:11px}.mission-commands--projection strong{color:#e7f4ff;font-weight:600}
.mission-commands select,.mission-commands button{font:inherit;color:#e7f4ff;border:1px solid #6a58c0;background:#2c2080;border-radius:7px;padding:5px 9px;cursor:pointer}
.mission-commands select{max-width:280px}.mission-commands button:disabled{opacity:.43;cursor:not-allowed}.mission-commands .simulate{border-color:#698de4;color:#cbd4ff}
.mission-commands button:focus-visible,.mission-commands select:focus-visible,.timeline:focus-visible{outline:2px solid #9bf6ff;outline-offset:2px}
.mission-body{display:grid;grid-template-columns:36% 64%;grid-template-rows:minmax(0,1fr);flex:1;min-height:0}
.agent-focus{border-right:1px solid #4a3a9e;display:flex;flex-direction:column;justify-content:center;align-items:center;padding:7px;min-height:0;overflow:hidden}.agent-label{text-align:center}.agent-label strong{display:block;font-size:18px}.agent-label small{color:#a3bfd9;font-size:11px}.guardian-chips{display:flex;justify-content:center;flex-wrap:wrap;gap:5px;margin:8px 0 0;padding:0;list-style:none}.guardian-chips li{margin:0;font-size:11px;border:1px solid #2f7390;border-radius:12px;padding:3px 5px;color:#a8dbe9}
.telemetry{padding:10px 15px;min-height:0;display:flex;flex-direction:column}.metric-row{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.metric-row>div{background:#2a1e74;border:1px solid #5a4ab0;padding:6px 8px;border-radius:8px}.metric-row small{display:block;color:#92b4c9;font-size:11px}.metric-row strong{font-size:15px;color:#e6f3ff}.gate-value.pass{color:#7cebcf}.gate-value.deny{color:#ffb1bb}.gate-value.pending{color:#ffe4a8}.gate-value.waiting{color:#d6dce5}.track{height:5px;margin:8px 0;border-radius:10px;background:#3a2c88;overflow:hidden}.track span{display:block;background:#71decf;height:100%;transition:width .2s}
.timeline{flex:1;overflow:auto;min-height:0;scrollbar-color:#497fa4 transparent;border-radius:4px}.event-row{display:flex;gap:9px;align-items:start;border-bottom:1px solid #3b2f80;padding:5px 0;font-size:11px}.sequence{color:#68bce7;font-weight:700;font-family:monospace}.event-row>div{flex:1;min-width:0;overflow-wrap:anywhere}.event-row b{color:#e2f2ff}.event-row p{margin:1px 0;color:#b7cce1;font-size:11px}.gate{font-size:11px;font-weight:700;padding:2px 5px;border-radius:5px;color:#d6dce5;background:#304a6c}.gate.pass{background:#13493f;color:#7cebcf}.gate.deny{background:#5e2534;color:#ffb1bb}.gate.pending{background:#675424;color:#ffe4a8}.empty{color:#8fa8c9;margin:35px 0;text-align:center}
.mission-footer{display:flex;flex-wrap:wrap;justify-content:space-between;align-items:center;gap:2px 12px;background:#1e1460;border-top:1px solid #5a46b0;padding:7px 14px;font-size:11px;letter-spacing:.04em;color:#afcce1}.mission-truth{flex:none}
.mission-reconnecting{flex:1;min-width:0;color:#ffe0ab;font-weight:700}
/* An error wraps onto its own row instead of being cut off; the body above gives up the height. */
.mission-error{flex:1 1 auto;min-width:0;color:#ffb4c1;font-size:11px;font-weight:700;letter-spacing:0}
/* Fit the 3D mascot, label and Guardian chips inside the shorter template body. The mascot is the
   part that gives way when a two-row footer error takes height from the body; label and chips do not. */
.agent-focus :deep(.merlin){height:auto;flex:0 1 192px;min-height:0}
@media (prefers-reduced-motion:reduce){.track span{transition:none}}
/* Portrait reading mode on phones (see styles/reading.css): the console reflows
   to one column, controls become 44 px touch targets and the log grows with the
   page instead of scrolling inside it. */
@media (orientation:portrait) and (max-width:640px){
  .mission{height:auto;font-size:14px}
  .mission-header{flex-wrap:wrap;gap:8px;padding:12px 14px}
  .mission-title{gap:10px}.mission-title>span:last-child{font-size:11px}
  .mode{font-size:11px}
  .mission-commands{display:grid;grid-template-columns:repeat(6,1fr);gap:8px;padding:12px 14px}
  .mission-commands label{grid-column:1/-1;font-size:11px}
  .mission-commands select,.mission-commands button{min-height:44px;padding:8px 10px}
  .mission-commands select{grid-column:1/-1;max-width:none}
  .mission-commands button{grid-column:span 2;font-size:15px}
  .mission-commands button:nth-of-type(1),.mission-commands button:nth-of-type(2){grid-column:span 3}
  .mission-commands .simulate{grid-column:1/-1;font-size:13px}
  .mission-body{grid-template-columns:minmax(0,1fr);grid-template-rows:none;flex:none}
  /* What Reproducir changes (metrics and log) sits right under the controls; the mascot follows. */
  .telemetry{order:-1;padding:12px 14px}
  .agent-focus{border-right:0;border-top:1px solid #4a3a9e;padding:4px 12px 14px;overflow:visible}
  .agent-focus :deep(.merlin){flex:0 0 150px}
  .guardian-chips li{font-size:11px;padding:4px 8px}
  .metric-row small{font-size:11px}.metric-row strong{font-size:16px}
  .timeline{overflow:visible}
  .event-row{font-size:13px;padding:8px 0}.event-row p{font-size:12px}.gate{font-size:11px}
  .empty{margin:20px 0}
  .mission-footer{flex-direction:column;align-items:flex-start;gap:6px;font-size:11px}
  .mission-truth{flex:initial}
  .mission-error{white-space:normal;font-size:12px}
}
</style>
