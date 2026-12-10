import { expect, test } from '@playwright/test'

// The storytelling thread: Érika's cases (#4) and the three questions they share (#5),
// the architecture (#7) with official icons and a text alternative, the why (#8),
// the end-to-end use case (#9) and each case answered after the demo (#16).

async function brokenIcons(page, slide: number) {
  return page.locator(`.slidev-page-${slide} img.nc-product-icon`).evaluateAll(imgs =>
    imgs.filter(img => !(img as HTMLImageElement).complete || (img as HTMLImageElement).naturalWidth === 0)
      .map(img => (img as HTMLImageElement).src))
}

test('#4 and #5 open with Érika\'s cases and the three questions they share', async ({ page }) => {
  await page.goto('/4')
  const cases = page.locator('.slidev-page-4 ol.cases > li')
  await expect(cases).toHaveCount(5)
  await expect(cases.nth(0)).toContainText('Copilot Studio lo resuelve solo')
  await page.goto('/5')
  await expect(page.locator('.slidev-page-5 .gap')).toHaveCount(3)
  await expect(page.locator('.slidev-page-5')).toContainText('es arquitectura')
})

test('#7 draws the layered architecture with official icons and a text alternative', async ({ page }) => {
  await page.goto('/7')
  const slide = page.locator('.slidev-page-7')
  await expect(slide.getByRole('heading', { level: 1 })).toHaveText('La arquitectura detrás del hechizo')
  const figure = slide.locator('figure.ad')
  await expect(figure.locator('figcaption')).toContainText('nadie puede aprobar su propia propuesta')
  await expect(figure.locator('img.nc-product-icon')).toHaveCount(7)
  await expect.poll(() => brokenIcons(page, 7)).toEqual([])
  // The "reason or workflow?" box stays on the architecture slide.
  await expect(slide.getByRole('heading', { name: '¿Razonar o workflow?' })).toBeVisible()
})

test('The why, the use case and the answers read in flow order before the thanks slide', async ({ page }) => {
  await page.goto('/8')
  await expect(page.locator('.slidev-page-8 table.nc-table thead')).toContainText('Consecuencia')

  await page.goto('/9')
  const flow = page.locator('.slidev-page-9 ol.uc > li')
  await expect(flow).toHaveCount(4)
  await expect(flow.nth(0)).toContainText('Petición')
  await expect(flow.nth(3)).toContainText('Respuesta')
  await expect.poll(() => brokenIcons(page, 9)).toEqual([])

  await page.goto('/16')
  const rows = page.locator('.slidev-page-16 table.nc-table tbody tr')
  await expect(rows).toHaveCount(4)
  await expect(rows.nth(0)).toContainText('1 · Da vueltas')
  await expect(rows.nth(1)).toContainText('DENY → BLOCKED')
})
