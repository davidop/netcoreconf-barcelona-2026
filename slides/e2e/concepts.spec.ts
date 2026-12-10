import { expect, test } from '@playwright/test'

// #5 architecture and the Q&A appendix (#14–#16): official icons load, the
// diagrams keep their text alternative and the appendix does not move the talk.

async function brokenIcons(page, slide: number) {
  return page.locator(`.slidev-page-${slide} img.nc-product-icon`).evaluateAll(imgs =>
    imgs.filter(img => !(img as HTMLImageElement).complete || (img as HTMLImageElement).naturalWidth === 0)
      .map(img => (img as HTMLImageElement).src))
}

test('#5 draws the layered architecture with official icons and a text alternative', async ({ page }) => {
  await page.goto('/5')
  const slide = page.locator('.slidev-page-5')
  await expect(slide.getByRole('heading', { level: 1 })).toHaveText('La arquitectura detrás del hechizo')
  const figure = slide.locator('figure.ad')
  await expect(figure.locator('figcaption')).toContainText('no está implementada')
  await expect(figure.locator('img.nc-product-icon')).toHaveCount(7)
  await expect.poll(() => brokenIcons(page, 5)).toEqual([])
  // The "reason or workflow?" box stays on #5.
  await expect(slide.getByRole('heading', { name: '¿Razonar o workflow?' })).toBeVisible()
})

test('Appendix slides follow the thanks slide and read in flow order', async ({ page }) => {
  await page.goto('/14')
  const flow = page.locator('.slidev-page-14 ol.uc > li')
  await expect(flow).toHaveCount(4)
  await expect(flow.nth(0)).toContainText('Petición')
  await expect(flow.nth(3)).toContainText('Respuesta')
  await expect.poll(() => brokenIcons(page, 14)).toEqual([])

  await page.goto('/15')
  const rows = page.locator('.slidev-page-15 table.nc-table tbody tr')
  await expect(rows).toHaveCount(4)
  await expect(rows.nth(1)).toContainText('DENY → BLOCKED')

  await page.goto('/16')
  await expect(page.locator('.slidev-page-16 table.nc-table thead')).toContainText('Consecuencia')
})
