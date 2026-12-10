import test from 'node:test'
import assert from 'node:assert/strict'
import { existsSync, readFileSync, statSync } from 'node:fs'

const load = (relative) => readFileSync(new URL(relative, import.meta.url), 'utf8')

test('Cada captura declarada es real o está marcada como pendiente', () => {
  const captures = JSON.parse(load('../data/captures.json'))
  assert.deepEqual(captures.map(c => c.id).sort(),
    ['appinsights-deny', 'aspire-trace', 'evaluate-compare', 'mission-pass-review', 'publish-history'])
  for (const c of captures) {
    assert.ok(c.alt.length >= 20, 'Alt demasiado corto: ' + c.id)
    assert.ok(['pending', 'captured'].includes(c.status), 'Estado no válido: ' + c.id)
    if (c.status === 'captured') {
      const file = new URL('../public/' + c.file, import.meta.url)
      assert.ok(existsSync(file) && statSync(file).isFile(), 'Falta ' + c.file)
      const png = readFileSync(file).subarray(0, 8)
      assert.deepEqual([...png], [137, 80, 78, 71, 13, 10, 26, 10], 'No es PNG: ' + c.file)
    }
  }
})

test('CaptureFrame etiqueta las capturas y respeta la base de Pages', async () => {
  const vue = load('../components/CaptureFrame.vue')
  assert.match(vue, /Captura real · entorno de desarrollo · datos sintéticos/)
  assert.match(vue, /CAPTURA PENDIENTE/)
  // A real capture that fails to load is not 'pending': it says so.
  assert.match(vue, /CAPTURA NO DISPONIBLE/)
  // The image URL is built from the Pages base path in code, not mentioned in a comment.
  const code = vue.replace(/\/\/.*$/gm, '').replace(/<!--[\s\S]*?-->/g, '')
  assert.match(code, /captureSrc\(import\.meta\.env\.BASE_URL, capture\.value\.file\)/)
  const { captureSrc } = await import('../components/capture-src.mjs')
  assert.equal(captureSrc('/netcoreconf-barcelona-2026/', 'captures/a.png'), '/netcoreconf-barcelona-2026/captures/a.png')
  assert.equal(captureSrc('/', 'captures/a.png'), '/captures/a.png')
  assert.equal(captureSrc('/base', 'captures/a.png'), '/base/captures/a.png')
})

test('La comparación de Evaluate es una captura real y lo dice', () => {
  const c = JSON.parse(load('../data/captures.json')).find(x => x.id === 'evaluate-compare')
  assert.equal(c.status, 'captured')
  // It compares the agent's instructions; v1 and v2 name the MerlinOps workflow on #12.
  assert.match(c.alt, /comparación de instrucciones/)
  assert.match(c.alt, /instrucciones publicadas/)
  assert.match(c.alt, /instrucciones nuevas/)
  assert.doesNotMatch(c.alt, /\(v1\)|\(v2\)|La v1 |la v2 no/)
  assert.match(c.alt, /Comparar significado/)
  // The crop shows one case per version; the 4-of-5 total is not in the image and the alt says so.
  assert.match(c.alt, /un mismo caso/)
  // Quote the grader's labels exactly as the image shows them, and say both runs used the draft.
  assert.match(c.alt, /«Erróneo»/)
  assert.match(c.alt, /«Aprobado»/)
  assert.match(c.alt, /las dos ejecuciones se hicieron sobre el borrador/)
  assert.match(c.alt, /4 de 5.*no aparece en la imagen/)
})

test('Application Insights y la misión PASS son capturas reales y lo dicen', () => {
  const all = JSON.parse(load('../data/captures.json'))
  const deny = all.find(x => x.id === 'appinsights-deny')
  const pass = all.find(x => x.id === 'mission-pass-review')
  assert.equal(deny.status, 'captured')
  assert.match(deny.alt, /DENY/)
  assert.match(deny.alt, /BLOCKED/)
  assert.match(deny.alt, /LOCAL_SYNTHETIC/)
  assert.match(deny.alt, /INCIDENT_RETRY_LIMIT/)
  // Cropped to the span's Custom Properties: no host rows left to hide.
  assert.match(deny.alt, /propiedades del span merlinops\.mission\.evaluate/)
  assert.doesNotMatch(deny.alt, /ocult/)
  assert.equal(pass.status, 'captured')
  assert.match(pass.alt, /AWAITING_HUMAN_REVIEW/)
  assert.match(pass.alt, /NOT_REQUESTED/)
  assert.match(pass.alt, /generada por el modelo/)
})

test('La traza del dashboard de Aspire es real, local y no presume de rendimiento', () => {
  const c = JSON.parse(load('../data/captures.json')).find(x => x.id === 'aspire-trace')
  assert.equal(c.status, 'captured')
  assert.equal(c.owner, 'david')
  assert.match(c.alt, /dashboard de Aspire/)
  assert.match(c.alt, /incident-guardians-v1/)
  assert.match(c.alt, /incident-guardians-v2/)
  assert.match(c.alt, /datos sintéticos/)
  assert.match(c.alt, /en local/)
  // Durations are warm-up and local process time, never an improvement claim.
  assert.match(c.alt, /duraciones no son una mejora/)
  assert.doesNotMatch(c.alt, /más rápid|ahorr|reducci/)
})

test('La puerta de publicación es una captura real y no presume de historial', () => {
  const c = JSON.parse(load('../data/captures.json')).find(x => x.id === 'publish-history')
  assert.equal(c.status, 'captured')
  assert.match(c.alt, /Última publicación: 17:25/)
  assert.match(c.alt, /Último guardado: 19:40/)
  // The alt describes the image only; the missing version list is an observation in the notes.
  assert.doesNotMatch(c.alt, /lista de versiones/)
})
