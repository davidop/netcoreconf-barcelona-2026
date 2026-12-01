<script setup>
import { onMounted, ref } from 'vue'
import QRCode from 'qrcode'

// QR to the public repository, generated locally so it works offline at the venue.
const props = defineProps({ size: { type: Number, default: 96 } })
const repo = 'https://github.com/davidop/netcoreconf-barcelona-2026'
const qrData = ref('')
onMounted(async () => {
  try { qrData.value = await QRCode.toDataURL(repo, { margin: 2, width: props.size * 4, errorCorrectionLevel: 'Q' }) }
  catch { qrData.value = '' }
})
</script>

<template>
  <img v-if="qrData" class="nc-repo-qr" :src="qrData" alt="Código QR al repositorio de MerlinOps" :style="{ width: size + 'px', height: size + 'px' }" />
  <span v-else class="nc-repo-qr nc-repo-qr--fallback">github.com/davidop/netcoreconf-barcelona-2026</span>
</template>
