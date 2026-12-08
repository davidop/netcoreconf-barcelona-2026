<script setup>
import SpeakerAvatar from './SpeakerAvatar.vue'

// Who does what on this slide, taken from the stage pacing in docs/demo-runbook.md.
defineProps({
  erika: { type: String, required: true },
  david: { type: String, required: true },
})
</script>

<template>
  <div class="nc-cue" role="note" aria-label="Reparto de ponentes en esta diapositiva">
    <span class="nc-cue__who"><SpeakerAvatar who="erika" :size="20" /><b>Érika</b>&nbsp;· {{ erika }}</span>
    <span class="nc-cue__sep" aria-hidden="true">✦</span>
    <span class="nc-cue__who"><SpeakerAvatar who="david" :size="20" /><b>David</b>&nbsp;· {{ david }}</span>
  </div>
</template>
