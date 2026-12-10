import AxeBuilder from '@axe-core/playwright'
import { expect, test } from '@playwright/test'

// Automated accessibility checks over the built deck (issue #26).
// axe covers only part of WCAG 2.2 AA; manual keyboard and screen-reader
// review is still required (docs/accessibility-audit.md).
// All 19 slides of the talk, from the cover to the thanks slide.
const SLIDES = Array.from({ length: 19 }, (_, i) => i + 1)
const TAGS = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa']

test.describe('axe on every projected slide (reduced motion)', () => {
  test.use({ colorScheme: 'dark' })

  for (const n of SLIDES) {
    test(`slide ${n} has no axe violations`, async ({ page }, testInfo) => {
      await page.emulateMedia({ reducedMotion: 'reduce' })
      await page.goto(`/${n}`)
      await page.waitForLoadState('networkidle')
      const results = await new AxeBuilder({ page })
        .withTags(TAGS)
        // Only audit the active slide, not the hidden neighbours Slidev keeps mounted.
        .include('.slidev-page-' + n)
        .analyze()
      await testInfo.attach(`axe-slide-${n}.json`, {
        body: JSON.stringify(results.violations, null, 2),
        contentType: 'application/json',
      })
      const summary = results.violations.map(v => `${v.id} (${v.impact}): ${v.nodes.length} node(s) — ${v.nodes.slice(0, 3).map(n => n.target.join(' ')).join(' | ')}`)
      expect(summary, summary.join('\n')).toEqual([])
    })
  }
})

async function axeViolations(page, slide: number) {
  const results = await new AxeBuilder({ page }).withTags(TAGS).include('.slidev-page-' + slide).analyze()
  return results.violations.map(v => `${v.id} (${v.impact}): ${v.nodes.map(n => n.target.join(' ')).join(' | ')}`)
}

test('Mission Control stays accessible while a synthetic replay plays (#11)', async ({ page }) => {
  await page.goto('/11')
  const mission = page.getByRole('region', { name: 'Mission Control MerlinOps' })
  await mission.getByRole('button', { name: 'Reproducir', exact: true }).click()
  await expect(mission.getByRole('button', { name: 'Pausar', exact: true })).toBeEnabled()
  // Provenance is announced through a status region, not colour alone.
  await expect(mission.getByRole('status').first()).toContainText('SYNTHETIC')
  expect(await axeViolations(page, 11)).toEqual([])
})

test('Mission panel controls are keyboard operable with a visible focus ring (#12)', async ({ page }) => {
  await page.goto('/12')
  const panel = page.getByRole('region', { name: 'MerlinOps: mejora supervisada de un workflow de incidencias' })
  const select = panel.getByLabel('MISIÓN')
  await select.focus()
  await page.keyboard.press('Tab')
  const run = panel.getByRole('button', { name: 'Ejecutar v1 vs v2' })
  await expect(run).toBeFocused()
  const outline = await run.evaluate(el => getComputedStyle(el).outlineStyle)
  expect(outline).not.toBe('none')
  // Without a local API the panel must fail visibly and announce it (role=alert), still axe-clean.
  if (await run.isEnabled()) {
    await page.keyboard.press('Enter')
    await expect(panel.getByRole('alert')).toBeVisible({ timeout: 15000 })
  }
  expect(await axeViolations(page, 12)).toEqual([])
})

test('Reduced motion swaps the 3D wizard for a named static image (#6)', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' })
  await page.goto('/6')
  const wizard = page.getByRole('img', { name: /^MerlinOps, mago tecnológico\. Estado:/ })
  await expect(wizard).toBeVisible()
  await expect(wizard.locator('svg.merlin-fallback')).toBeVisible()
  await expect(wizard.locator('canvas')).toHaveCount(0)
})

test('An enlarged capture on #10 and #15 has no axe violations', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' })
  for (const slide of [10, 15]) {
    await page.goto(`/${slide}`)
    await page.waitForLoadState('networkidle')
    await page.keyboard.press('ArrowRight')
    await expect(page.locator(`.slidev-page-${slide} .evidence-zoom`)).toBeVisible()
    expect(await axeViolations(page, slide)).toEqual([])
  }
})
