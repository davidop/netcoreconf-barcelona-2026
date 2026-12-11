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
  assert.match(slides, /# La aprendiz propone\. Merlín comprueba\./)
  assert.match(slides, /Del caso de uso al valor/)
  assert.match(slides, /Yo propongo el hechizo\. Merlín pide las pruebas\./)
  assert.match(slides, /«Aprendiz» se refiere al motor de ingeniería de MerlinOps; Érika es experta en M365 Copilot y Copilot Studio/)
  assert.match(slides, /Telemetría.*«Enséñame las trazas»/)
  assert.match(slides, /FinOps.*«¿Cuánto cuesta\?»/)
  assert.match(slides, /Calidad.*«¿Sigue funcionando\?»/)
  assert.match(slides, /Gobernanza.*«¿Quién lo autoriza\?»/)
  assert.match(slides, /Propone, mide y explica\. <strong>Las políticas ponen los límites\.<\/strong>/)
  assert.match(slides, /Nota para ponentes:.*El personaje representa eventos técnicos, no una IA infalible/)
  assert.doesNotMatch(slides, /<div class="tag-line">EL PERSONAJE REPRESENTA/)
  // #10 is the governance cycle; Érika names the three acts over it (runbook).
  assert.match(slides, /Menos vueltas · Hasta aquí · Vuelta a terreno seguro/)
  assert.match(report, /Quien propone la mejora no la aprueba/)
  assert.match(report, /LOCAL · SIMULATED/)
  // The panel runs on the local API: it must not claim Copilot Studio or Foundry
  // took part, nor call them pending now that they are connected (docs/status.md).
  assert.match(report, /FUERA DE ESTE PANEL/)
  assert.doesNotMatch(report, /PENDIENTE|NO CONECTADO/)
})

test('Las aclaraciones internas van en las notas, no en pantalla', () => {
  const slides = load('../slides.md')
  const report = load('../components/IncidentImprovement.vue')
  const cue = load('../components/SpeakerCue.vue')
  // Notes are HTML comments; everything else is projected.
  const onScreen = slides.replace(/<!--[\s\S]*?-->/g, '')
  assert.doesNotMatch(onScreen, /no Copilot Studio/)
  assert.doesNotMatch(onScreen, /NO UNA IA INFALIBLE/)
  assert.doesNotMatch(onScreen, /solo cuenta como verificado/)
  assert.doesNotMatch(onScreen, /Seleccionad un escenario/)
  assert.doesNotMatch(report, /Érika ejecuta la misión|Merlín \(David\) comprueba/)
  assert.match(slides, /«Aprendiz» se refiere al motor de ingeniería de MerlinOps/)
  // Stage directions render only in Slidev's presenter view.
  assert.match(cue, /\$renderContext\.value === 'presenter'/)
  assert.match(cue, /v-if="visible"/)
  // Synthetic data stays visibly labelled.
  assert.match(onScreen, /datos sintéticos/)
  // Stable gaps stay on screen; Érika's connection is a day-of fact, so it lives in the notes.
  assert.match(onScreen, /Pendiente:<\/b> medición de coste · eventos en directo\./)
  // Merged only after the joint test passed with both accounts: the two-account approval is no longer pending.
  assert.doesNotMatch(onScreen, /probar la aprobación con dos cuentas/)
  assert.doesNotMatch(onScreen, /conexión de Érika/)
  // #11 replays a fixture written for the talk, never a recorded run (replay.json: SYNTHETIC_FIXTURE).
  assert.doesNotMatch(onScreen, /ejecución grabada/)
  assert.match(onScreen, /Repetición de un escenario sintético preparado · no es una ejecución actual\./)
  // Érika's three act titles label the act steps of the cycle on #10.
  assert.match(onScreen, /<span>Acto 1 <span class="loop-act-title">Menos vueltas<\/span><\/span>Evaluar/)
  assert.match(onScreen, /<span>Acto 2 <span class="loop-act-title">Hasta aquí<\/span><\/span>Reglas/)
  assert.match(onScreen, /<span>Acto 3 <span class="loop-act-title">Vuelta a terreno seguro<\/span><\/span>Volver atrás/)
})

// Pins the slide count: inserting a slide renumbers the runbook, the e2e specs and Érika's notes.
// 38 separators for 19 slides (storytelling order, PR #83): problem (Érika's cases) →
// solution → demo → each case answered → demos and repo → thanks with the feedback QR.
const LAYOUT_SEPARATORS_BEFORE_CHANGE = 38

// Splits slides.md at each per-slide frontmatter block; index 0 is the cover (#1).
const pagesOf = (slides) => slides.split(/^---\r?\n(?:[\w-]+:.*\r?\n)+---\r?$/m)

test('El hilo de la charla: problema → solución → demo → cada caso → demos → gracias', () => {
  const pages = pagesOf(load('../slides.md'))
  assert.equal(pages.length, 19)
  assert.match(pages[3], /# Lo que me encuentro, de menos a más/)
  assert.match(pages[4], /# Tres preguntas que el agente no responde solo/)
  assert.match(pages[5], /# Presentamos a MerlinOps/)
  assert.match(pages[6], /# La arquitectura detrás del hechizo/)
  assert.match(pages[7], /# El modelo explica, la política decide/)
  assert.match(pages[8], /# Una incidencia, de Teams a la traza/)
  assert.match(pages[9], /# El ciclo/)
  assert.match(pages[10], /# Mission Control/)
  assert.match(pages[11], /<IncidentImprovement/)
  assert.match(pages[12], /# El escudo de la gobernanza/)
  assert.match(pages[15], /# Cada caso, su respuesta/)
  assert.match(pages[16], /# Qué hacer el lunes/)
  assert.match(pages[17], /# Pruébalo: demos y código/)
  assert.match(pages[18], /<ConferenceThanks/)
  // Nothing is left behind the thanks slide.
  assert.doesNotMatch(load('../slides.md'), /# Anexo · /)
})

test('Dos comparaciones distintas: instrucciones en #10, workflow en #12; «¿ha mejorado?», no «¿ha aprendido?»', () => {
  const slides = load('../slides.md')
  const pages = pagesOf(slides)
  const report = load('../components/IncidentImprovement.vue')
  const onScreen = (page) => page.replace(/<!--[\s\S]*?-->/g, '')
  // #10: Evaluate compares the agent's instructions (published text vs new draft).
  assert.match(onScreen(pages[9]), /Comparar instrucciones · Evaluate en Copilot Studio/)
  assert.doesNotMatch(onScreen(pages[9]), /v1|v2/)
  // #12: the MerlinOps workflow, v1 against v2.
  assert.match(onScreen(pages[11]), /# Merlín: ¿de verdad ha mejorado MerlinOps\?/)
  assert.match(onScreen(pages[11]), /<b>Comparar el workflow<\/b>, no las instrucciones/)
  assert.match(report, /COMPARAR EL WORKFLOW · INC-2042/)
  // The agent learns nothing on its own: the question is whether the new version is better.
  for (const doc of [slides, load('../../docs/demo-runbook.md'), load('../../docs/conference-mode.md'),
    load('../../docs/storytelling-borrador.md'), load('../../docs/erika-first-slice.md')]) {
    assert.doesNotMatch(doc, /ha aprendido/i)
  }
})

test('Las capturas que se leen en proyección se amplían con un clic, sincronizado con el presentador', () => {
  const pages = pagesOf(load('../slides.md'))
  const zoom = load('../components/EvidenceZoom.vue')
  // One click per capture plus one to return: the last click shows the slide as designed.
  for (const [page, ids] of [[9, ['evaluate-compare', 'appinsights-deny']], [14, ['mission-pass-review', 'publish-history']]]) {
    assert.match(pages[page], /<EvidenceZoom :items="\[/)
    for (const id of ids) assert.match(pages[page], new RegExp(`id: '${id}'`))
  }
  const frontmatter = load('../slides.md').match(/^---\r?\n(?:[\w-]+:.*\r?\n)+---\r?$/gm)
  assert.equal(frontmatter.filter(f => /clicks: 3/.test(f)).length, 2)
  // Slidev's own clicks drive it, so presenter view and projector agree; print and overview never enlarge.
  assert.match(zoom, /useSlideContext/)
  assert.match(zoom, /\['slide', 'presenter', 'previewNext'\]\.includes\(\$renderContext\.value\)/)
  assert.match(zoom, /<CaptureFrame :id="current\.id" \/>/)
})

test('Los casos de Érika son borrador hasta que ella los valide y cada uno tiene respuesta', () => {
  const pages = pagesOf(load('../slides.md'))
  const onScreen = (page) => page.replace(/<!--[\s\S]*?-->/g, '')
  // Draft cases: flagged in the notes, framed as typical cases on screen, never as named customers.
  assert.match(pages[3], /<!-- BORRADOR \(docs\/storytelling-borrador\.md\)/)
  assert.match(onScreen(pages[3]), /Casos tipo · en la demo, con datos sintéticos/)
  assert.match(onScreen(pages[3]), /Copilot Studio lo resuelve solo/)
  for (const n of [1, 2, 3, 4]) assert.match(pages[15], new RegExp(`<th scope="row">${n} · `), `El caso ${n} no tiene respuesta`)
  for (const result of ['PASS → espera revisión', 'DENY → BLOCKED', 'Vuelta a v1 · LOCAL']) {
    assert.ok(pages[15].includes(result), 'Falta el resultado ' + result)
  }
  assert.match(pages[15], /Ningún rollback en Azure/)
  assert.match(onScreen(pages[15]), /datos sintéticos/)
})

test('Un solo hilo: los casos 1–4 son la misma incidencia INC-2042 y la pantalla no afirma identidades sin verificar', () => {
  const pages = pagesOf(load('../slides.md'))
  const flow = load('../components/UseCaseFlow.vue')
  const onScreen = (page) => page.replace(/<!--[\s\S]*?-->/g, '')
  const flowScreen = flow.replace(/<script[\s\S]*?<\/script>/, '')
  // The thread: the business problem behind INC-2042 is visible where the cases start and in the request.
  assert.match(onScreen(pages[3]), /INC-2042, pedidos que fallan a ratos \(503\)/)
  assert.match(flowScreen, /Los pedidos fallan a ratos \(503\)/)
  // Since 2026-12-10 the evaluation goes over A2A with one presenter's connection; whose identity it
  // carries is unverified (docs/status.md), so the slide must not claim the token is the requester's.
  assert.doesNotMatch(flowScreen, /token de quien pide/)
  assert.doesNotMatch(flowScreen, />conector REST</)
  // Case C: the real Evaluate finding (instructions that sent missions nobody asked for) is told on #10.
  assert.match(onScreen(pages[9]), /enviaba misiones que nadie le había pedido/)
  // #13 explains why eight retries is a bad idea and that the rule, not the model, decides.
  assert.match(onScreen(pages[12]), /503/)
  assert.match(onScreen(pages[12]), /no el agente ni el modelo/)
  assert.match(pages[12], /Retry Storm antipattern/)
})

test('Demos y repositorio antes de «Gracias»; «Gracias» lleva el QR de valoración', () => {
  const pages = pagesOf(load('../slides.md'))
  const thanks = load('../components/ConferenceThanks.vue')
  assert.match(pages[17], /<RepoQr /)
  assert.match(pages[17], /href="https:\/\/github\.com\/davidop\/netcoreconf-barcelona-2026"/)
  assert.match(thanks, /conference\/feedback-qr\.png/)
  assert.match(thanks, /alt="Código QR para valorar la sesión"/)
  assert.doesNotMatch(thanks, /RepoQr/)
  assert.ok(readFileSync(new URL('../public/conference/feedback-qr.png', import.meta.url)).length > 0)
})

test('#7 y la solución explican caso de uso, escenarios y porqué con iconos oficiales', () => {
  const slides = load('../slides.md')
  const pages = pagesOf(slides)
  const arch = load('../components/ArchDiagram.vue')
  const flow = load('../components/UseCaseFlow.vue')
  const icon = load('../components/ProductIcon.vue')
  const brand = load('../../assets/brand/README.md')
  assert.match(pages[6], /<ArchDiagram><template #local>/)
  assert.match(pages[8], /<UseCaseFlow \/>/)
  assert.match(pages[15], /incident|INC-2042/)
  assert.match(pages[7], /Problema.*Decisión.*Consecuencia/s)
  // Each icon used is allowed by ProductIcon and has its provenance recorded.
  const used = new Set([...(arch + flow).matchAll(/ProductIcon name="([a-z-]+)"/g)].map(m => m[1]))
  for (const name of used) {
    assert.ok(icon.includes(`'${name}'`), 'ProductIcon no admite ' + name)
    assert.ok(brand.includes(`slides/public/brand/${name}.svg`) || brand.includes(`\`${name}.svg\``), 'Sin procedencia: ' + name)
  }
  // Text alternative and honest status: the review is built (2026-12-10) and the API decides it.
  assert.match(arch, /<figcaption class="nc-sr-only">/)
  assert.match(arch, /revisión en Teams · la API decide/)
  assert.match(arch, /nadie puede aprobar su propia propuesta/)
  assert.doesNotMatch(arch, /aprobación · NO IMPLEMENTADO/)
  assert.match(arch, /explica, no decide/)
  assert.match(flow, /<ol class="uc"/)
  assert.match(flow, /Datos sintéticos/)
  // No emoji stands in for a product icon any more.
  assert.doesNotMatch(pages[6], /📈|💶|🧪|🛡️/)
})

test('Las slides siguen el ciclo de gobernanza de la sinopsis', () => {
  const slides = load('../slides.md')
  assert.match(slides, /# El ciclo/)
  assert.match(slides, /¿Razonar o workflow\?/)
  assert.match(slides, /<CaptureFrame id="evaluate-compare"/)
  assert.match(slides, /<CaptureFrame id="appinsights-deny"/)
  assert.match(slides, /<CaptureFrame id="mission-pass-review"/)
  assert.match(slides, /<CaptureFrame id="publish-history"/)
  assert.match(slides, /Quien propone no aprueba: Érika recibe un 403\. David sí puede aprobar, y aprobar no despliega nada\./)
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
  assert.match(script, /#11/)
  assert.match(script, /#12/)
  assert.match(script, /SHA-256/)
  assert.match(script, /Application Insights/)
  assert.match(script, /traceId/)
  // The live search must not project the API or Foundry host names the capture hides:
  // a saved Logs query that projects mission fields only, never the end-to-end transaction view.
  assert.match(script, /customDimensions\[\"merlinops\.decision\"\]/)
  assert.match(script, /no abrir «Transacción completa»/)
  assert.match(script, /403/)
  assert.match(script, /429/)
  assert.match(script, /GetMission/)
  assert.match(script, /cinco minutos/)
  assert.match(script, /A parcial/)
  assert.doesNotMatch(script, /B\+/)
  assert.doesNotMatch(script, /consola de operador por/)
  assert.doesNotMatch(script, /Solo en el modo A parcial \(1–2 min\)/)
  assert.match(script, /pantalla completa/)
  assert.doesNotMatch(script, /en los tres actos/)
  assert.doesNotMatch(script, /decide en voz alta/)
  assert.doesNotMatch(script, /v1 deja que el agente decida/)
  assert.match(load('../../docs/conference-mode.md'), /A parcial/)
  assert.doesNotMatch(load('../../docs/conference-mode.md'), /B\+/)
  assert.doesNotMatch(load('../../docs/conference-mode.md'), /los actos 1 y 2 empiezan en el agente/)
  assert.match(script, /no conectado|no presenta|no est[aá]|No es rollback de Azure/i)
  assert.match(script, /Érika, presentación de los tres actos en #10/)
  assert.match(script, /Anticipo hipotético antes de pulsar ▶ \(borrador; aún no se ha ejecutado la comparación ni se conoce el resultado\)/)
  assert.match(script, /«He reducido las llamadas\. ¿Ya puedo presumir\?»/)
  assert.match(script, /«Primero, las evidencias»/)
  assert.match(script, /«Merlín no firma ni un hechizo sin documentación»/)
})

test('Seguimiento de la revisión final: textos coherentes con lo verificado', () => {
  const slides = load('../slides.md')
  const onScreen = slides.replace(/<!--[\s\S]*?-->/g, '')
  const script = load('../../docs/demo-runbook.md')
  const mode = load('../../docs/conference-mode.md')
  const readme = load('../../README.md')
  // Both Evaluate runs used the draft (v1 text restored, then v2): no "against the published version".
  assert.doesNotMatch(script, /contra la versión publicada y contra el borrador/)
  assert.match(script, /con las instrucciones publicadas y con las del borrador/)
  // A version list we could not find is an observation in the notes, never a product claim.
  assert.doesNotMatch(script, /no muestra una lista de versiones/)
  assert.match(slides, /No hemos encontrado una lista de versiones publicadas/)
  // Approval wording follows the spec and David's spoken line.
  assert.match(onScreen, /Quien propone no aprueba: Érika recibe un 403\. David sí puede aprobar, y aprobar no despliega nada\./)
  assert.doesNotMatch(onScreen, /No incluida en esta demo/)
  // The approval is built and published (2026-12-10): never claim it is missing again.
  assert.doesNotMatch(onScreen, /Aquí no está construido/)
  // Mission Control reads local events or the replay, not Application Insights.
  assert.doesNotMatch(onScreen, /↓ trazas en Application Insights/)
  assert.match(onScreen, /↓ eventos de la API local o Replay/)
  assert.match(onScreen, /trazas en Application Insights \(API desplegada\)/)
  // Synopsis point 1 is covered on screen, as conference-mode.md says.
  assert.match(onScreen, /inspirada en self-learning/)
  assert.match(mode, /«mejora supervisada inspirada en self-learning»/)
  // #15 search has a path when Act 2 fell back to #12 or the traceId was not noted.
  assert.match(script, /El acto 2 se hizo en #12/)
  assert.match(script, /No se anotó el `traceId`/)
  // «Qué hacer el lunes» (#17) belongs to the closing slot only.
  for (const doc of [script, mode]) {
    assert.doesNotMatch(doc, /\| 33–38 \| #15[,–]? ?#17/)
    assert.doesNotMatch(doc, /\| 33–38 \| #15–#17/)
  }
  assert.doesNotMatch(script, /## Vuelta al ciclo \(33–38 min\) · #15–#17/)
  // The storytelling order is in the runbook: problem, solution, each case answered.
  assert.match(script, /## El problema \(3–8 min\) · #4–#5/)
  assert.match(script, /## La solución \(8–13 min\) · #6–#9/)
  assert.match(script, /## Cada caso, su respuesta \(38–40 min\) · #16/)
  // The README matches docs/status.md: the dev-tenant integrations are connected.
  assert.doesNotMatch(readme, /integraciones cloud están deshabilitadas/)
  assert.doesNotMatch(readme, /\(roadmap\)/)
})

test('#17 «Qué hacer el lunes»: una acción concreta por perfil y lo que no viene de serie, dicho', () => {
  const slides = load('../slides.md')
  const start = slides.indexOf('# Qué hacer el lunes')
  const slide17 = slides.slice(start, slides.indexOf('# Pruébalo: demos y código'))
  // One card per role, each naming the product feature to use on Monday.
  for (const role of ['Si creas el agente', 'Si lo operas', 'Si lo apruebas']) {
    assert.match(slide17, new RegExp(`<h2 id="monday-[a-z]+">${role}</h2>`))
  }
  assert.match(slide17, /<b>Evaluate<\/b>/)
  assert.match(slide17, /<b>Monitor<\/b>/)
  assert.match(slide17, /<b>pipelines de Power Platform<\/b> con aprobación/)
  // Environment-level telemetry is a preview feature: say so on screen.
  assert.match(slide17, /Application Insights \(preview\)/)
  // The operator row is what the repo built, not a product switch.
  assert.match(slide17, /No viene de serie/)
  // Product telemetry records what the agent did, not a policy decision.
  assert.match(slide17, /no decisiones de una política/)
  // The cue matches the runbook: Érika reads her row and closes with the path.
  assert.match(slide17, /erika="lee «si creas el agente» y cierra con el camino"/)
  assert.doesNotMatch(slide17, /usar, delegar, construir y gobernar/)
})
