<script setup>
import { onMounted, ref } from 'vue'
import SpeakerAvatar from './SpeakerAvatar.vue'
const image = import.meta.env.BASE_URL + 'conference/official-thanks.webp'
// Session feedback QR downloaded from the event's speaker portal; the repo QR lives on the previous slide.
const feedback = import.meta.env.BASE_URL + 'conference/feedback-qr.png'
const feedbackMissing = ref(false)
// The official artwork carries the "GRACIAS" lettering; render it as text when the local asset is absent.
const missing = ref(false)
onMounted(() => { const probe = new Image(); probe.onerror = () => { missing.value = true }; probe.src = image })
</script>
<template>
  <section class="nc-thanks" aria-label="Diapositiva de agradecimiento de NetCoreConf Barcelona 2026">
    <div class="nc-thanks__art" :style="{ backgroundImage: 'url(' + image + '), var(--nc-fallback-art)' }" aria-hidden="true" />
    <h1 v-if="missing" class="nc-thanks__fallback">GRACIAS</h1>
    <div class="nc-thanks__links">
      <span class="nc-thanks__speaker"><SpeakerAvatar who="erika" :size="40" />Érika Cepeda</span>
      <span class="nc-thanks__speaker"><SpeakerAvatar who="david" :size="40" />David Oliva</span>
      <div class="nc-thanks__repo nc-thanks__feedback">
        <span class="nc-thanks__repo-label"><b>Tu opinión cuenta</b><small>Escanea para valorar la sesión</small></span>
        <img v-if="!feedbackMissing" class="nc-feedback-qr" :src="feedback" alt="Código QR para valorar la sesión" width="110" height="110" @error="feedbackMissing = true" />
        <span v-else class="nc-repo-qr nc-repo-qr--fallback">Valora la sesión en la app del evento</span>
      </div>
    </div>
    <p class="nc-thanks__legal" lang="en">Microsoft is a registered trademark of Microsoft Corporation in the United States and/or other countries.</p>
  </section>
</template>
