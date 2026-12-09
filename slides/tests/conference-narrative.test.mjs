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
  assert.match(slides, /ÉRIKA · LA APRENDIZ/)
  assert.match(slides, /especialista M365 Copilot/)
  assert.match(slides, /Érika propone la mejora y la ejecuta/)
  assert.match(report, /Érika ejecuta la misión/)
  assert.match(report, /Érika no aprueba su propia propuesta/)
  assert.match(report, /LOCAL · SIMULATED/)
  assert.match(report, /NO CONECTADO/)
})

test('El runbook cubre mejora, DENY, reversión local y el Replay de contingencia', () => {
  const script = load('../../docs/demo-runbook.md')
  for (const id of ['incident-improvement','incident-policy-block','incident-regression']) {
    assert.ok(script.includes(id), 'Falta el escenario ' + id)
  }
  assert.match(script, /#7/)
  assert.match(script, /#8/)
  assert.match(script, /SHA-256/)
  assert.match(script, /no conectado|no presenta|no est[aá]|No es rollback de Azure/i)
})
