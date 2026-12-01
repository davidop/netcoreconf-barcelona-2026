<script setup>
import { computed } from 'vue'

// Official Microsoft product icons, unmodified (see assets/brand/README.md for source and terms).
// Terms require the full product name next to the icon, so the icon itself is decorative.
const props = defineProps({
  name: { type: String, required: true, validator: (v) => ['microsoft-copilot-studio', 'microsoft-foundry'].includes(v) },
  size: { type: Number, default: 20 },
})
const src = computed(() => import.meta.env.BASE_URL + 'brand/' + props.name + '.svg')
</script>

<template>
  <img class="nc-product-icon" :src="src" alt="" aria-hidden="true" :width="size" :height="size" :style="{ width: size + 'px', height: size + 'px' }" />
</template>
