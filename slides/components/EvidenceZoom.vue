<script setup>
// Enlarges the real captures of a slide, one per click, so the evidence can be
// read from the back of the room. Click k shows items[k - 1]; the click after
// the last one returns to the slide as designed, so give the slide
// `clicks: items.length + 1` in its frontmatter.
// Slidev's clicks are shared by the presenter view and the projector, so both
// show the same capture. Overview, print and export always show the slide as
// designed: the enlarged copy only exists while presenting.
import { computed } from 'vue'
import { useSlideContext } from '@slidev/client'
import CaptureFrame from './CaptureFrame.vue'

const props = defineProps({
  // [{ id: capture id from data/captures.json, label: what the audience reads it for }]
  items: { type: Array, required: true },
})

const { $clicks, $renderContext } = useSlideContext()
const presenting = computed(() => ['slide', 'presenter', 'previewNext'].includes($renderContext.value))
const current = computed(() => presenting.value ? props.items[$clicks.value - 1] ?? null : null)
</script>

<template>
  <div v-if="current" class="evidence-zoom" role="group" :aria-label="'Captura ampliada: ' + current.label">
    <b class="evidence-zoom__label">{{ current.label }}</b>
    <CaptureFrame :id="current.id" />
  </div>
</template>

<style scoped>
.evidence-zoom {
  position: absolute;
  /* Top edge below the event logo of the official artwork (it ends at y = 75 canvas px), so the
     enlarged capture never covers the organiser's branding. */
  inset: 5.2rem 2.2rem 1.1rem;
  z-index: 20;
  display: flex;
  flex-direction: column;
  gap: .45rem;
  padding: .6rem 1rem .45rem;
  border: 1px solid var(--nc-warm, #ffd69b);
  border-radius: 14px;
  /* Opaque: the slide underneath must not show through the enlarged capture. */
  background: #140a48;
  box-shadow: 0 18px 50px #0b042899;
}
.evidence-zoom__label { font-size: 1.05rem; color: var(--nc-warm, #ffd69b); }
/* The capture fills the panel; object-fit keeps its proportions, so a small
   capture is scaled up instead of staying at its native size. */
.evidence-zoom :deep(.capture-frame) { flex: 1; min-height: 0; }
.evidence-zoom :deep(.capture-frame img) {
  flex: 1;
  min-height: 0;
  width: 100%;
  height: 100%;
  max-height: none;
  align-self: stretch;
  object-fit: contain;
  border: 0;
  border-radius: 0;
}
.evidence-zoom :deep(.capture-frame figcaption) { font-size: .8rem; }
@media (prefers-reduced-motion: no-preference) {
  .evidence-zoom { animation: evidence-zoom-in .18s ease-out; }
  @keyframes evidence-zoom-in { from { opacity: 0; transform: scale(.97); } }
}
</style>

<style>
/* While a capture is enlarged, the slide underneath is hidden (the title stays): the panel starts
   below the event logo, and without this the content behind it shows through the gap. */
.slidev-layout:has(> .evidence-zoom) > :not(h1, .evidence-zoom) { visibility: hidden; }
</style>
