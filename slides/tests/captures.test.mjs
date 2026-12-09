import test from 'node:test'
import assert from 'node:assert/strict'
import { existsSync, readFileSync } from 'node:fs'

const load = (relative) => readFileSync(new URL(relative, import.meta.url), 'utf8')

test('Cada captura declarada es real o está marcada como pendiente', () => {
  const captures = JSON.parse(load('../data/captures.json'))
  assert.deepEqual(captures.map(c => c.id).sort(),
    ['appinsights-deny', 'evaluate-compare', 'mission-pass-review', 'publish-history'])
  for (const c of captures) {
    assert.ok(c.alt.length >= 20, 'Alt demasiado corto: ' + c.id)
    assert.ok(['pending', 'captured'].includes(c.status), 'Estado no válido: ' + c.id)
    if (c.status === 'captured') {
      assert.ok(existsSync(new URL('../public/' + c.file, import.meta.url)), 'Falta ' + c.file)
    }
  }
})

test('CaptureFrame etiqueta las capturas y respeta la base de Pages', () => {
  const vue = load('../components/CaptureFrame.vue')
  assert.match(vue, /Captura real · entorno de desarrollo · datos sintéticos/)
  assert.match(vue, /CAPTURA PENDIENTE/)
  assert.match(vue, /import\.meta\.env\.BASE_URL/)
})
