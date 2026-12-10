import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'

// Read-only projection (issue #22): with Slidev's presenter view open, the projected demo panels mirror the
// presenter's panel and show no controls. Without a presenter view nothing changes.
// The local API is stubbed with synthetic data; nothing leaves the browser.
const API = 'http://localhost:5080'
const MISSION = 'Mission Control MerlinOps'
const INCIDENT = 'MerlinOps: mejora supervisada de un workflow de incidencias'

// slideOf() walks the deck from #1; with the storytelling order the panels sit at #11 and #12,
// so two page scans can take most of the default 30 s.
test.describe.configure({ timeout: 60_000 })

/** Slide numbers move when slides are added, so tests find the panel instead of hard-coding #11 or #12. */
async function slideOf(page: Page, region: string) {
  for (let n = 1; n <= 30; n++) {
    await page.goto(`/${n}`)
    await page.waitForLoadState('networkidle')
    if (await page.locator(`.slidev-page-${n}`).getByRole('region', { name: region }).count()) return n
  }
  throw new Error(`No slide contains the region «${region}»`)
}

const report = {
  id: 'cmp-e2e-0001', caseId: 'incident-improvement', incidentId: 'INC-2042', service: 'order-processing',
  mode: 'SIMULATED', evidenceSha256: 'e2e',
  v1: { version: 'v1', toolCalls: 9, observedLocalDurationMs: 40, durationProvenance: 'LOCAL', qualityScore: 0.9, mafGuardiansCompleted: 4, toolTrace: [] },
  v2: { version: 'v2', toolCalls: 4, observedLocalDurationMs: 20, durationProvenance: 'LOCAL', qualityScore: 0.92, mafGuardiansCompleted: 4, toolTrace: [] },
  toolCallReductionPercent: 55.6, technicalDecision: 'PASS', decisionReason: 'Synthetic e2e fixture.',
  proposedChange: 'Synthetic change.', outcome: 'AWAITING_HUMAN_REVIEW', humanApproval: 'NOT_REQUESTED',
  foundry: { provider: 'none', plannedProject: 'none', status: 'NOT_CONNECTED', inputTokens: null, outputTokens: null },
  rollback: null,
  audit: [{ sequence: 1, kind: 'mission.started', message: 'e2e', gate: 'NONE', provenance: 'SYNTHETIC' }],
}

test('Projected v1/v2 panel mirrors the presenter view and has no controls', async ({ context }) => {
  await context.route(`${API}/api/incident/compare`, route => route.fulfill({
    status: 200, contentType: 'application/json', headers: { 'Access-Control-Allow-Origin': '*' }, body: JSON.stringify(report),
  }))
  const projection = await context.newPage()
  const n = await slideOf(projection, INCIDENT)
  const presenter = await context.newPage()
  await presenter.goto(`/presenter/${n}`)

  const projected = projection.locator(`.slidev-page-${n}`).getByRole('region', { name: INCIDENT })
  await expect(projected.getByRole('button')).toHaveCount(0)
  await expect(projected.getByRole('combobox')).toHaveCount(0)
  await expect(projected.getByText('01 · Optimización supervisada')).toBeVisible()

  const control = presenter.getByRole('region', { name: INCIDENT }).first()
  await control.getByLabel('MISIÓN').selectOption('incident-policy-block')
  await expect(projected.getByText('02 · Merlín bloquea un riesgo')).toBeVisible()
  await control.getByLabel('MISIÓN').selectOption('incident-improvement')
  await control.getByRole('button', { name: 'Ejecutar v1 vs v2' }).click()

  await expect(projected.getByText('55,6%')).toBeVisible()
  await expect(projected.getByText('AWAITING_HUMAN_REVIEW', { exact: false }).first()).toBeVisible()
  await expect(projected.getByRole('button')).toHaveCount(0)
  const axe = await new AxeBuilder({ page: projection })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']).include(`.slidev-page-${n}`).analyze()
  expect(axe.violations.map(v => `${v.id}: ${v.nodes.map(x => x.target.join(' ')).join(' | ')}`)).toEqual([])

  // Closing the presenter view gives the projected panel its controls back.
  await presenter.close()
  await expect(projected.getByRole('button', { name: 'Ejecutar v1 vs v2' })).toBeVisible({ timeout: 6000 })
})

test('Projected Mission Control follows the presenter replay without controls', async ({ context }) => {
  const projection = await context.newPage()
  const n = await slideOf(projection, MISSION)
  const presenter = await context.newPage()
  await presenter.goto(`/presenter/${n}`)

  const projected = projection.locator(`.slidev-page-${n}`).getByRole('region', { name: MISSION })
  await expect(projected.getByRole('button')).toHaveCount(0)
  await expect(projected.getByRole('combobox')).toHaveCount(0)

  const control = presenter.getByRole('region', { name: MISSION }).first()
  await control.getByRole('button', { name: 'Evento siguiente' }).click()
  await control.getByRole('button', { name: 'Evento siguiente' }).click()
  await expect(projected.getByText(/^2 \/ \d+$/)).toBeVisible()
  await expect(projected.getByText('REPLAY · SYNTHETIC')).toBeVisible()
})

test('Without a presenter view the projected panels keep their controls', async ({ page }) => {
  const n = await slideOf(page, INCIDENT)
  const panel = page.locator(`.slidev-page-${n}`).getByRole('region', { name: INCIDENT })
  await page.waitForTimeout(1500)
  await expect(panel.getByRole('button', { name: 'Ejecutar v1 vs v2' })).toBeVisible()
  await expect(panel.getByLabel('MISIÓN')).toBeVisible()
})

test('Projected panels show nothing when the presenter state is malformed', async ({ context }) => {
  const projection = await context.newPage()
  const mission = await slideOf(projection, MISSION)
  const forger = await context.newPage()
  await forger.goto('/1')
  // Same origin can post on the channel; the projection must still refuse a state it cannot trust.
  const forge = (key: string, state: unknown) => forger.evaluate(([k, st]) => {
    const channel = new BroadcastChannel('merlinops-stage')
    channel.postMessage({ type: 'presenter-alive', key: k })
    channel.postMessage({ type: 'state', key: k, state: st })
    channel.close()
  }, [key, state] as const)

  await forge('mission-control', {
    selected: 0, position: 1, provenance: 'LIVE', lastSequence: 1, error: '', reconnecting: false, running: false, connecting: false,
    events: [{ sequence: 1, kind: 'mission.completed', agent: 'x', message: 'forged', gate: 'PASS', traceId: 't' }],
  })
  const projected = projection.locator(`.slidev-page-${mission}`).getByRole('region', { name: MISSION })
  await expect(projected.getByRole('alert')).toContainText('formato inesperado')
  await expect(projected.getByText('forged')).toHaveCount(0)
  // The provenance label never takes the forged value.
  await expect(projected.getByText('REPLAY · SYNTHETIC')).toBeVisible()
  await expect(projected.getByRole('button')).toHaveCount(0)

  const incident = await slideOf(projection, INCIDENT)
  await forge('incident-improvement', {
    scenario: 'incident-improvement', processing: false, error: '',
    comparison: { ...report, mode: 'LIVE' },
  })
  const panel = projection.locator(`.slidev-page-${incident}`).getByRole('region', { name: INCIDENT })
  await expect(panel.getByRole('alert')).toContainText('formato inesperado')
  await expect(panel.getByText('55,6%')).toHaveCount(0)
})
