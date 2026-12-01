<script setup>
import { computed, ref } from 'vue'

const props = defineProps({
  who: { type: String, required: true, validator: (v) => ['erika', 'david'].includes(v) },
  size: { type: Number, default: 56 },
})

// Portraits are local-only files in public/conference/; initials render when absent.
const people = {
  erika: { name: 'Érika Cepeda', initials: 'ÉC', file: 'erika.webp' },
  david: { name: 'David Oliva', initials: 'DO', file: 'david.webp' },
}
const person = computed(() => people[props.who])
const src = computed(() => import.meta.env.BASE_URL + 'conference/' + person.value.file)
const box = computed(() => ({ width: props.size + 'px', height: props.size + 'px', fontSize: Math.round(props.size * .32) + 'px' }))
const missing = ref(false)
</script>

<template>
  <img v-if="!missing" class="nc-avatar" :src="src" :alt="person.name" :style="box" @error="missing = true" />
  <span v-else class="nc-avatar nc-avatar--fallback" role="img" :aria-label="person.name" :style="box">{{ person.initials }}</span>
</template>
