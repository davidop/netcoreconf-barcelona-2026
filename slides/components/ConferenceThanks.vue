<script setup>
import { onMounted, ref } from 'vue'
import SpeakerAvatar from './SpeakerAvatar.vue'
import RepoQr from './RepoQr.vue'
const repo = 'https://github.com/davidop/netcoreconf-barcelona-2026'
const image = import.meta.env.BASE_URL + 'conference/official-thanks.webp'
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
      <a class="nc-thanks__repo" :href="repo" target="_blank" rel="noopener noreferrer" aria-label="Abrir repositorio público MerlinOps en GitHub">
        <span class="nc-thanks__repo-label"><b>GitHub</b><small>Escanea para explorar la demo</small><span>github.com/davidop/netcoreconf-barcelona-2026</span></span>
        <RepoQr :size="92" />
      </a>
    </div>
    <p class="nc-thanks__legal" lang="en">Microsoft is a registered trademark of Microsoft Corporation in the United States and/or other countries.</p>
  </section>
</template>
