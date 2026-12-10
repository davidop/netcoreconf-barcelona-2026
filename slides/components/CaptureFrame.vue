<script setup>
// Renders a real development-environment capture declared in data/captures.json.
// Until the file exists and is marked "captured", a visible placeholder is shown,
// so a mockup can never be presented as a capture. A captured file that fails to
// load says CAPTURA NO DISPONIBLE instead of claiming it was never taken.
import { computed, ref } from 'vue'
import captures from '../data/captures.json'
import { captureSrc } from './capture-src.mjs'

const props = defineProps({ id: { type: String, required: true } })
const capture = computed(() => captures.find((c) => c.id === props.id))
const failed = ref(false)
const src = computed(() => capture.value ? captureSrc(import.meta.env.BASE_URL, capture.value.file) : '')
const ready = computed(() => capture.value?.status === 'captured' && !failed.value)
</script>

<template>
  <figure v-if="ready" class="capture-frame">
    <img :src="src" :alt="capture.alt" @error="failed = true" />
    <figcaption>Captura real · entorno de desarrollo · datos sintéticos</figcaption>
  </figure>
  <div v-else class="capture-frame capture-frame--pending" role="note">
    <strong>{{ failed ? 'CAPTURA NO DISPONIBLE' : 'CAPTURA PENDIENTE' }}</strong>
    <span>{{ capture ? capture.alt : id }}</span>
  </div>
</template>

<style scoped>
.capture-frame { margin: 0; display: flex; flex-direction: column; gap: .3rem; }
.capture-frame img { max-width: 100%; max-height: 13rem; object-fit: contain; border: 1px solid currentColor; border-radius: .4rem; }
.capture-frame figcaption { font-size: .7rem; opacity: .85; }
.capture-frame--pending { border: 2px dashed currentColor; border-radius: .4rem; padding: .6rem; font-size: .75rem; }
.capture-frame--pending strong { letter-spacing: .05em; }
</style>
