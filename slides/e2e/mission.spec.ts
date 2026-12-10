import { expect, test, type Locator } from '@playwright/test'

// toBeVisible() passes as soon as an <img> has a box (its border is enough), before the
// file has loaded: poll the decoded width instead of reading it once. A slower browser,
// such as Chromium in the dev container, otherwise loses the race every time.
const naturalWidth = (img: Locator) => img.evaluate((el) => (el as HTMLImageElement).naturalWidth)

test('Slidev loads the conference cover', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByText('El aprendiz', { exact: false }).first()).toBeVisible()
  await page.screenshot({ path: 'test-results/cover.png', fullPage: true })
})

test('Mission Control retains truthful synthetic provenance', async ({ page }) => {
  await page.goto('/11')
  const mission = page.getByRole('region', { name: 'Mission Control MerlinOps' })
  await expect(mission).toBeVisible()
  await expect(mission.getByText('REPLAY · SYNTHETIC')).toBeVisible()
  await expect(mission.getByText('LIVE DESHABILITADO', { exact: false })).toBeVisible()
  await mission.getByRole('button', { name: 'Reproducir', exact: true }).click()
  await page.screenshot({ path: 'test-results/mission-control.png', fullPage: true })
})


test('Erika incident improvement stage states actual and pending integrations', async ({ page }) => {
  await page.goto('/12')
  const panel = page.getByRole('region', { name: 'MerlinOps: mejora supervisada de un workflow de incidencias' })
  await expect(panel).toBeVisible()
  await expect(panel.getByText('LOCAL · SIMULATED')).toBeVisible()
  await expect(panel.getByText('REAL · LOCAL')).toBeVisible()
  await expect(panel.getByText('CONECTADO · FUERA DE ESTE PANEL').first()).toBeVisible()
  await expect(panel.getByText('¿Puede MerlinOps mejorar su propia forma de resolver incidencias?')).toBeVisible()
  await expect(panel.getByText('Quien propone la mejora no la aprueba', { exact: false })).toBeVisible()
  // Stage directions are presenter-only: never projected.
  await expect(page.locator('.nc-cue')).toHaveCount(0)
  await expect(panel.getByText('v1').first()).toBeVisible()
  await expect(panel.getByText('v2').first()).toBeVisible()
  await panel.getByLabel('MISIÓN').selectOption('incident-policy-block')
  await expect(panel.getByRole('button', { name: 'Ejecutar v1 vs v2' })).toBeVisible()
  await page.screenshot({ path: 'test-results/erika-incident-v1-v2.png', fullPage: true })
})

test('Editable conference cover shows both MVPs, titles, GitHub link and sponsor stage', async ({ page }) => {
  await page.goto('/1')
  const cover = page.getByRole('region', { name: 'Portada oficial de NetCoreConf Barcelona 2026' })
  await expect(cover.getByText('Érika Cepeda')).toBeVisible()
  await expect(cover.getByText('David Oliva')).toBeVisible()
  await expect(cover.getByText('M365 Copilot Specialist')).toBeVisible()
  await expect(cover.getByText('Microsoft Specialist', { exact: true })).toBeVisible()
  await expect(cover.getByRole('link', { name: /^GitHub Escanea para explorar la demo/ })).toHaveAttribute('href','https://github.com/davidop/netcoreconf-barcelona-2026')
  await expect(cover.getByAltText('Código QR al repositorio de MerlinOps')).toBeVisible()
  await page.goto('/2')
  await expect(page.getByRole('region', { name: 'Patrocinadores oficiales de NetCoreConf Barcelona 2026' })).toBeVisible()
})

test('Dialogue and closing slides identify both speakers with portraits or initials', async ({ page }) => {
  for (const slide of ['/3', '/19']) {
    await page.goto(slide)
    await expect(page.getByRole('img', { name: 'Érika Cepeda' }).first()).toBeVisible()
    await expect(page.getByRole('img', { name: 'David Oliva' }).first()).toBeVisible()
  }
  const thanks = page.getByRole('region', { name: 'Diapositiva de agradecimiento de NetCoreConf Barcelona 2026' })
  await expect(thanks).toBeVisible()
  // The last slide asks for feedback; the repository QR moved to #18.
  const feedback = thanks.getByAltText('Código QR para valorar la sesión')
  await expect(feedback).toBeVisible()
  await expect.poll(() => naturalWidth(feedback)).toBeGreaterThan(0)
  await expect(thanks.getByAltText('Código QR al repositorio de MerlinOps')).toHaveCount(0)
})

test('#18 lists the demos and links the repository with its QR', async ({ page }) => {
  await page.goto('/18')
  const slide = page.locator('.slidev-page-18')
  await expect(slide.getByRole('heading', { level: 1 })).toHaveText('Pruébalo: demos y código')
  await expect(slide.locator('.demo-list > li')).toHaveCount(4)
  const repo = slide.getByRole('link', { name: /github\.com\/davidop\/netcoreconf-barcelona-2026/ })
  await expect(repo).toHaveAttribute('href', 'https://github.com/davidop/netcoreconf-barcelona-2026')
  await expect(repo.getByAltText('Código QR al repositorio de MerlinOps')).toBeVisible()
})


test('Slide 3 keeps Érika proposing and David checking evidence', async ({ page }) => {
  await page.goto('/3')
  await expect(page.getByRole('heading', { name: 'La aprendiz propone. Merlín comprueba.' })).toBeVisible()
  await expect(page.getByText('ÉRIKA · LA APRENDIZ')).toBeVisible()
  await expect(page.getByText('Del caso de uso al valor')).toBeVisible()
  await expect(page.getByText('DAVID · MERLÍN')).toBeVisible()
  await expect(page.getByText('Pruebas, reglas que no se negocian y un camino de vuelta.')).toBeVisible()
  await expect(page.getByText('Yo propongo el hechizo. Merlín pide las pruebas.')).toBeVisible()
  // The audience never sees stage directions.
  await expect(page.locator('.nc-cue')).toHaveCount(0)
  await expect(page.getByText('no Copilot Studio', { exact: false })).toHaveCount(0)
})

test('Stage directions are shown to the presenters in presenter view', async ({ page }) => {
  await page.goto('/presenter/3')
  const cue = page.getByRole('note', { name: 'Reparto de ponentes en esta diapositiva' }).first()
  await expect(cue).toBeVisible()
  await expect(cue).toContainText('propone el caso de uso y los criterios de éxito')
})

test('Deck declares Spanish and names every Mission Control button', async ({ page }) => {
  await page.goto('/11')
  await expect(page.locator('html')).toHaveAttribute('lang', 'es')
  const mission = page.getByRole('region', { name: 'Mission Control MerlinOps' })
  for (const name of ['Reproducir', 'Pausar', 'Evento anterior', 'Evento siguiente', 'Reiniciar el replay'])
    await expect(mission.getByRole('button', { name, exact: true })).toHaveCount(1)
  await expect(mission.getByRole('progressbar', { name: 'Progreso del replay' })).toBeVisible()
})

test('Presenter clicker keeps working after a mouse click on a demo button', async ({ page }) => {
  await page.goto('/11')
  await page.getByRole('button', { name: 'Reproducir', exact: true }).click()
  await page.keyboard.press('ArrowRight')
  await expect(page).toHaveURL(/\/12$/)
  await page.getByRole('button', { name: 'Ejecutar v1 vs v2' }).focus()
  await page.keyboard.press('PageDown')
  await expect(page).toHaveURL(/\/13$/)
})

test('Arrow keys in a scenario select change the option, not the slide', async ({ page }) => {
  await page.goto('/11')
  const select = page.locator('#mission-scenario')
  await select.focus()
  await page.keyboard.press('ArrowDown')
  await expect(select).toHaveValue('1')
  await expect(page).toHaveURL(/\/11$/)
  await page.keyboard.press('Escape')
  await page.keyboard.press('ArrowRight')
  await expect(page).toHaveURL(/\/12$/)
})

test.describe('Phone held upright (reading mode)', () => {
  test.use({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true })

  test('every slide reflows at native size with no sideways scroll', async ({ page }) => {
    for (let n = 1; n <= 19; n++) { // every slide, cover to thanks
      await page.goto(`/${n}`)
      const slide = page.locator(`#slide-content .slidev-page-${n}`)
      await expect(slide).toBeVisible()
      const box = await slide.evaluate(el => ({
        transform: getComputedStyle(document.querySelector('#slide-content')!).transform,
        width: el.clientWidth,
        scrollWidth: el.scrollWidth,
      }))
      expect(box.transform, `slide ${n} keeps the 16:9 transform`).toBe('none')
      expect(box.scrollWidth, `slide ${n} scrolls sideways`).toBeLessThanOrEqual(box.width)
    }
  })

  test('demo consoles offer 44 px touch targets and the replay runs', async ({ page }) => {
    for (const n of [11, 12]) {
      await page.goto(`/${n}`)
      const sizes = await page.locator(`#slide-content .slidev-page-${n} :is(button, select)`).evaluateAll(els =>
        els.map(el => Math.round(Math.min(el.getBoundingClientRect().width, el.getBoundingClientRect().height))))
      expect(Math.min(...sizes), `slide ${n} smallest control`).toBeGreaterThanOrEqual(44)
    }
    await page.goto('/11')
    await page.getByRole('button', { name: 'Reproducir', exact: true }).tap()
    await expect(page.locator('.event-row').first()).toBeVisible({ timeout: 5000 })
  })
})

test('Landscape phones and the projector keep the 16:9 stage', async ({ browser }) => {
  for (const viewport of [{ width: 844, height: 390 }, { width: 1920, height: 1080 }]) {
    const context = await browser.newContext({ viewport })
    const page = await context.newPage()
    await page.goto(`${test.info().project.use.baseURL}/11`)
    await expect(page.locator('#slide-content')).toBeVisible()
    const transform = await page.locator('#slide-content').evaluate(el => getComputedStyle(el).transform)
    expect(transform, `${viewport.width}×${viewport.height}`).not.toBe('none')
    await context.close()
  }
})

test('El ciclo y la vuelta al ciclo se leen y etiquetan las capturas', async ({ page }) => {
  const captureLabel = /CAPTURA PENDIENTE|Captura real · entorno de desarrollo · datos sintéticos/
  await page.goto('/10')
  await expect(page.getByRole('heading', { name: 'El ciclo' })).toBeVisible()
  for (const title of ['Acto 1 Menos vueltas', 'Acto 2 Hasta aquí', 'Acto 3 Vuelta a terreno seguro']) {
    await expect(page.locator('.loop .loop-act').getByText(title)).toBeVisible()
  }
  await expect(page.getByText(captureLabel).first()).toBeVisible()
  const evaluate = page.getByRole('img', { name: /Comparar significado/ })
  await expect(evaluate).toBeVisible()
  await expect.poll(() => naturalWidth(evaluate)).toBeGreaterThan(0)
  const appInsights = page.getByRole('img', { name: /INCIDENT_RETRY_LIMIT/ })
  await expect(appInsights).toBeVisible()
  await expect.poll(() => naturalWidth(appInsights)).toBeGreaterThan(0)
  await page.goto('/15')
  const passReview = page.getByRole('img', { name: /AWAITING_HUMAN_REVIEW/ })
  await expect(passReview).toBeVisible()
  await expect.poll(() => naturalWidth(passReview)).toBeGreaterThan(0)
  const publishGate = page.getByRole('img', { name: /Última publicación/ })
  await expect(publishGate).toBeVisible()
  await expect.poll(() => naturalWidth(publishGate)).toBeGreaterThan(0)
  await expect(page.getByText('Aprobación en Teams con Entra: construida; la API impide aprobar lo propio. Falta probarla con dos cuentas.')).toBeVisible()
  await expect(page.getByText(captureLabel).first()).toBeVisible()
  await page.goto('/17')
  await expect(page.getByRole('heading', { name: 'Qué hacer el lunes' })).toBeVisible()
})

test('Las capturas de #10 y #15 se proyectan a una escala legible', async ({ page }) => {
  // A full-window screenshot shrunk into a half-width column is unreadable from the room.
  // offsetWidth is the layout width on Slidev's canvas, before the viewport transform.
  for (const slide of ['/10', '/15']) {
    await page.goto(slide)
    const images = page.locator('.capture-frame img')
    await expect(images).toHaveCount(2)
    for (const img of await images.all()) {
      await expect(img).toBeVisible()
      await expect.poll(() => naturalWidth(img)).toBeGreaterThan(0)
      const scale = await img.evaluate((el) => {
        const image = el as HTMLImageElement
        return image.offsetWidth / image.naturalWidth
      })
      expect(scale, `${slide} ${await img.getAttribute('src')}`).toBeGreaterThanOrEqual(0.6)
    }
  }
})

test('En #10 y #15 cada clic amplía una captura y el último vuelve a la diapositiva', async ({ page }) => {
  // The evidence must be readable from the back of the room: one click per capture, then back.
  for (const [slide, names] of [
    [10, [/Comparar instrucciones/, /Medir en Application Insights/]],
    [15, [/PASS no es aprobación/, /La puerta real: publicar/]],
  ] as const) {
    await page.goto(`/${slide}`)
    await page.waitForLoadState('networkidle')
    const zoom = page.locator(`.slidev-page-${slide} .evidence-zoom`)
    await expect(zoom).toHaveCount(0)
    for (const name of names) {
      await page.keyboard.press('ArrowRight')
      await expect(page.getByRole('group', { name })).toBeVisible()
      const img = zoom.locator('img')
      await expect.poll(() => naturalWidth(img)).toBeGreaterThan(0)
      // Enlarged: object-fit contain draws the capture at the smaller of the two box ratios.
      const scale = await img.evaluate(el => {
        const i = el as HTMLImageElement
        return Math.min(i.offsetWidth / i.naturalWidth, i.offsetHeight / i.naturalHeight)
      })
      expect(scale, `#${slide} ${name}`).toBeGreaterThan(1.2)
    }
    await page.keyboard.press('ArrowRight')
    await expect(zoom).toHaveCount(0)
    await expect(page).toHaveURL(new RegExp(`/${slide}(\\?|$)`))
  }
})

test('Act 3 on #12 shows the quality drop and both SHA-256 fingerprints, not «calidad 100%»', async ({ page }) => {
  // Synthetic stub of the local API: what the audience must read when v2 regresses and v1 comes back.
  const hash = 'b41e5b70b64a71c0f0b7f9b586ee14aad6ff548a42c25b87247941b09cac96c2'
  const version = (v: string, calls: number) => ({ version: v, toolCalls: calls, observedLocalDurationMs: 60, durationProvenance: 'LOCAL',
    qualityScore: 1, mafGuardiansCompleted: 4, toolTrace: [] })
  const report = {
    id: 'cmp-e2e-regression', caseId: 'incident-regression', incidentId: 'INC-2042', service: 'order-processing',
    mode: 'SIMULATED', evidenceSha256: 'e2e', v1: version('v1', 9), v2: version('v2', 4), toolCallReductionPercent: 55.6,
    technicalDecision: 'PASS', decisionReason: 'POLICY_PASSED_APPROVAL_REQUIRED', proposedChange: 'Sustituir las consultas duplicadas.',
    outcome: 'ROLLED_BACK_LOCAL', humanApproval: 'NOT_REQUESTED', regressionQualityScore: 0.73,
    foundry: { provider: 'none', plannedProject: 'none', status: 'NOT_CONNECTED', inputTokens: null, outputTokens: null },
    rollback: { restoredVersion: 'v1', expectedSha256: hash, actualSha256: hash, verified: true },
    audit: [{ sequence: 1, kind: 'rollback.verified', message: 'e2e', gate: 'PASS', provenance: 'SIMULATED' }],
  }
  await page.route('http://localhost:5080/api/incident/compare', route => route.fulfill({
    status: 200, contentType: 'application/json', headers: { 'Access-Control-Allow-Origin': '*' }, body: JSON.stringify(report),
  }))
  await page.goto('/12')
  await page.waitForLoadState('networkidle')
  const panel = page.getByRole('region', { name: 'MerlinOps: mejora supervisada de un workflow de incidencias' }).first()
  await panel.getByLabel('MISIÓN').selectOption('incident-regression')
  await panel.getByRole('button', { name: 'Ejecutar v1 vs v2' }).click()
  const recovery = panel.getByRole('group', { name: 'Vuelta atrás local' })
  await expect(recovery).toContainText('73%')
  await expect(recovery).toContainText('b41e5b70…96c2')
  await expect(recovery).toContainText('coinciden')
  // 0.99, not 1: the deck is scaled to the window, so sub-pixel rounding reports 0.9999 for a fully visible box.
  await expect(recovery).toBeInViewport({ ratio: 0.99 })
  // The decision box must not need scrolling: on a projector nobody scrolls it.
  const decision = panel.getByLabel('Decisión técnica')
  expect(await decision.evaluate(el => el.scrollHeight - el.clientHeight)).toBeLessThanOrEqual(1)
  await expect(panel.getByText('calidad 100%', { exact: false })).toHaveCount(0)
})
