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
  assert.match(slides, /# La aprendiz propone\. Merlín comprueba\./)
  assert.match(slides, /Del caso de uso al valor/)
  assert.match(slides, /Yo propongo el hechizo\. Merlín pide las pruebas\./)
  assert.match(slides, /aprendiz.*motor de ingeniería de MerlinOps; Érika es experta en M365 Copilot y Copilot Studio/)
  assert.match(slides, /Telemetría.*«Enséñame las trazas»/)
  assert.match(slides, /FinOps.*«¿Cuánto cuesta\?»/)
  assert.match(slides, /Calidad.*«¿Sigue funcionando\?»/)
  assert.match(slides, /Gobernanza.*«¿Quién lo autoriza\?»/)
  assert.match(slides, /Propone, mide y explica\. <strong>Las políticas ponen los límites\.<\/strong>/)
  assert.match(slides, /Nota para ponentes:.*El personaje representa eventos técnicos, no una IA infalible/)
  assert.doesNotMatch(slides, /<div class="tag-line">EL PERSONAJE REPRESENTA/)
  assert.match(slides, /01 · Menos vueltas/)
  assert.match(slides, /02 · Hasta aquí/)
  assert.match(slides, /03 · Vuelta a terreno seguro/)
  assert.match(slides, /Evidencias sintéticas; comparación y restauración en local/)
  assert.match(slides, /MAF LOCAL.*DENY EN \.NET.*ROLLBACK LOCAL/s)
  assert.match(slides, /ÉRIKA pulsa ▶ en cada acto/)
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
  assert.match(script, /Anticipo hipotético antes de pulsar ▶ \(borrador; aún no se ha ejecutado la comparación ni se conoce el resultado\)/)
  assert.match(script, /«He reducido las llamadas\. ¿Ya puedo presumir\?»/)
  assert.match(script, /«Primero, las evidencias»/)
  assert.match(script, /«Merlín no firma ni un hechizo sin documentación»/)
})
