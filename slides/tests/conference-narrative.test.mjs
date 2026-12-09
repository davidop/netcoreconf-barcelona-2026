import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'

const load = (relative) => readFileSync(new URL(relative, import.meta.url), 'utf8')

test('La narrativa respeta las diez decisiones y el perfil público de Érika', () => {
  const mode = load('../../docs/conference-mode.md')
  const slides = load('../slides.md')
  const report = load('../components/IncidentImprovement.vue')
  assert.match(mode, /«El aprendiz de agente: magia, telemetría y gobernanza bajo control/)
  assert.match(mode, /Érika es experta en Copilot Studio/)
  assert.match(mode, /Érika ejecuta la demo en Slidev/)
  assert.match(mode, /David interpreta a Merlín/)
  assert.match(mode, /Aún no implementado/)
  assert.match(mode, /NO CONECTADO actualmente/)
  assert.match(mode, /Sinopsis publicada en Sessionize/)
  assert.match(mode, /Intermedio/)
  assert.match(slides, /ÉRIKA · LA APRENDIZ/)
  assert.match(slides, /especialista M365 Copilot/)
  assert.match(slides, /Érika propone la mejora y la ejecuta/)
  assert.match(report, /Érika ejecuta la misión/)
  assert.match(report, /Érika no aprueba su propia propuesta/)
  assert.match(report, /LOCAL · SIMULATED/)
  assert.match(report, /NO CONECTADO/)
})

// Pins the slide count: inserting a slide would renumber /7, /8, /9 and /13.
const LAYOUT_SEPARATORS_BEFORE_CHANGE = 26

test('Las slides siguen el ciclo de gobernanza de la sinopsis', () => {
  const slides = load('../slides.md')
  assert.match(slides, /# El ciclo/)
  assert.match(slides, /¿Razonar o workflow\?/)
  assert.match(slides, /<CaptureFrame id="evaluate-compare"/)
  assert.match(slides, /<CaptureFrame id="appinsights-deny"/)
  assert.match(slides, /<CaptureFrame id="mission-pass-review"/)
  assert.match(slides, /<CaptureFrame id="publish-history"/)
  assert.match(slides, /En vuestra empresa: aprobación en Teams o Power Automate con Entra\. Aquí no está construido\./)
  assert.match(slides, /# Qué hacer el lunes/)
  assert.doesNotMatch(slides, /GitHub Policy-as-Code/)
  assert.doesNotMatch(slides, /REST protegido \(PENDIENTE\)/)
  // v1 is a fixed synthetic sequence: no agent chooses its steps.
  assert.match(slides, /ilustrativo/i)
  assert.doesNotMatch(slides, /el agente decide cada paso/)
  // Approval is not built: never script a performed decision.
  assert.doesNotMatch(slides, /decide en voz alta/)
  assert.doesNotMatch(slides, /Explica en local/)
  assert.doesNotMatch(slides, /la app alojada no tiene el rol/)
  assert.equal((slides.match(/^---$/gm) || []).length, LAYOUT_SEPARATORS_BEFORE_CHANGE)
})

test('El runbook cubre mejora, DENY, reversión local y el Replay de contingencia', () => {
  const script = load('../../docs/demo-runbook.md')
  for (const id of ['incident-improvement','incident-policy-block','incident-regression']) {
    assert.ok(script.includes(id), 'Falta el escenario ' + id)
  }
  assert.match(script, /#7/)
  assert.match(script, /#8/)
  assert.match(script, /SHA-256/)
  assert.match(script, /Application Insights/)
  assert.match(script, /traceId/)
  assert.match(script, /403/)
  assert.match(script, /429/)
  assert.match(script, /GetMission/)
  assert.match(script, /cinco minutos/)
  assert.match(script, /A parcial/)
  assert.doesNotMatch(script, /consola de operador por/)
  assert.doesNotMatch(script, /Solo en el modo A parcial \(1–2 min\)/)
  assert.match(script, /pantalla completa/)
  assert.doesNotMatch(script, /en los tres actos/)
  assert.doesNotMatch(script, /decide en voz alta/)
  assert.doesNotMatch(script, /v1 deja que el agente decida/)
  assert.match(load('../../docs/conference-mode.md'), /A parcial/)
  assert.doesNotMatch(load('../../docs/conference-mode.md'), /los actos 1 y 2 empiezan en el agente/)
  assert.match(script, /no conectado|no presenta|no est[aá]|No es rollback de Azure/i)
})
