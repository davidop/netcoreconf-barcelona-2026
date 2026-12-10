<script setup>
import { computed } from 'vue'

// Official Microsoft product icons, unmodified (see assets/brand/README.md for source and terms).
// Terms require the full product name next to the icon, so the icon itself is decorative.
// defineProps is hoisted out of setup, so the list stays inline.
const props = defineProps({
  name: {
    type: String,
    required: true,
    validator: (v) => [
      'microsoft-copilot-studio',
      'microsoft-foundry',
      'microsoft-agent-framework',
      'microsoft-entra-id',
      'azure-container-apps',
      'application-insights',
      'microsoft-power-automate',
    ].includes(v),
  },
  size: { type: Number, default: 20 },
})
const src = computed(() => import.meta.env.BASE_URL + 'brand/' + props.name + '.svg')
</script>

<template>
  <img class="nc-product-icon" :src="src" alt="" aria-hidden="true" :width="size" :height="size" :style="{ width: size + 'px', height: size + 'px' }" />
</template>
