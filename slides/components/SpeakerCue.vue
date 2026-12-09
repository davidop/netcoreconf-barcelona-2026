<script setup>
import { computed } from 'vue'
import { useSlideContext } from '@slidev/client'
import SpeakerAvatar from './SpeakerAvatar.vue'

// Who does what on this slide, taken from the stage pacing in docs/demo-runbook.md.
// Stage directions are for the presenters only: the cue renders in Slidev's
// presenter view and never on the projected slide, the overview or an export.
defineProps({
  erika: { type: String, required: true },
  david: { type: String, required: true },
})

const { $renderContext } = useSlideContext()
const visible = computed(() => $renderContext.value === 'presenter')
</script>

<template>
  <div v-if="visible" class="nc-cue" role="note" aria-label="Reparto de ponentes en esta diapositiva">
    <span class="nc-cue__who"><SpeakerAvatar who="erika" :size="20" /><b>Érika</b>&nbsp;· {{ erika }}</span>
    <span class="nc-cue__sep" aria-hidden="true">✦</span>
    <span class="nc-cue__who"><SpeakerAvatar who="david" :size="20" /><b>David</b>&nbsp;· {{ david }}</span>
  </div>
</template>
