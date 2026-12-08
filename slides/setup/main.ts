import { defineAppSetup } from '@slidev/types'

/*
 * Presenter keys vs. interactive slides.
 *
 * Slidev switches its navigation shortcuts off while a BUTTON or A has focus, and
 * does not treat a focused SELECT as an input, so an arrow key both changes the
 * option and the slide. On stage that meant a clicker stopped working after a
 * mouse click on a demo button, and choosing a scenario with the keyboard jumped
 * to the next slide.
 *
 * Rules, applied to every control inside a slide:
 * - PageUp / PageDown (what presentation clickers send) always drive the deck.
 * - A mouse click on a button or link, or a mouse choice in a select, releases
 *   focus afterwards. Keyboard users keep their focus.
 * - Inside a select or a [data-key-scope] region (scrollable logs), arrows,
 *   Home/End, Space and Enter stay with the control instead of changing slide.
 * - Escape hands the keyboard back to the deck from any control.
 */
const CONTROL = 'button, a[href], select, [data-key-scope]'
const DECK_KEYS = new Set(['PageUp', 'PageDown'])
const CONTAINED_KEYS = new Set(['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', ' ', 'Enter'])

function slideControl(target: EventTarget | null): HTMLElement | null {
  if (!(target instanceof HTMLElement) || !target.closest('.slidev-layout')) return null
  return target.closest<HTMLElement>(CONTROL)
}

export default defineAppSetup(() => {
  if (typeof document === 'undefined') return
  let modality: 'pointer' | 'keyboard' = 'keyboard'

  document.addEventListener('pointerdown', () => { modality = 'pointer' }, true)
  document.addEventListener('keydown', () => { modality = 'keyboard' }, true)

  document.addEventListener('keydown', (event) => {
    const control = slideControl(event.target)
    if (!control) return
    if (event.key === 'Escape') {
      control.blur()
      event.stopPropagation()
      return
    }
    if (DECK_KEYS.has(event.key)) {
      // Keep the option unchanged, give focus back, let Slidev see the key.
      if (control instanceof HTMLSelectElement) event.preventDefault()
      control.blur()
      return
    }
    if (control.matches('select, [data-key-scope]') && CONTAINED_KEYS.has(event.key))
      event.stopPropagation()
  })

  document.addEventListener('click', (event) => {
    // detail is 0 when Enter/Space activated the control from the keyboard.
    if (event.detail === 0) return
    const control = slideControl(event.target)
    if (control?.matches('button, a[href]')) control.blur()
  })

  document.addEventListener('change', (event) => {
    const control = slideControl(event.target)
    if (control instanceof HTMLSelectElement && modality === 'pointer') control.blur()
  })
})
