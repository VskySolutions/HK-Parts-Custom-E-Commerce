<template>
  <!-- ShareThis inline share buttons (PHP parity: theme detail.blade "Share:" row). ShareThis renders the
       network buttons and the "N Shares" total configured on the ShareThis dashboard for this property. -->
  <div ref="el" :key="url" class="sharethis-inline-share-buttons" :data-url="url" :data-title="title" />
</template>

<script setup>
/*
 * ShareThis inline share buttons with the share count, the same property as the old PHP site, so the
 * buttons and the count look as they did there. sharethis.js scans the page once when it loads; this SPA
 * re-runs that scan whenever the product (url) changes, so the buttons follow client-side navigation.
 * Counts are kept by ShareThis per shared URL.
 */
import { ref, watch, onMounted, nextTick } from 'vue'

// ShareThis property of the PHP site (resources/views/themes/base/Ecommerce/detail.blade.php).
const PROPERTY_ID = '5e8c80e60a49ff0014a35c72'
const SCRIPT_ID = 'sharethis-js'

const props = defineProps({
  url: { type: String, required: true },
  title: { type: String, default: '' }
})

const el = ref(null)

function loadScript () {
  if (typeof document === 'undefined' || document.getElementById(SCRIPT_ID)) return
  const s = document.createElement('script')
  s.id = SCRIPT_ID
  s.async = true
  s.src = `https://platform-api.sharethis.com/js/sharethis.js#property=${PROPERTY_ID}&product=inline-share-buttons&cms=sop`
  document.head.appendChild(s)
}

// After the first load, ask ShareThis to render the (re-created) container again.
function render () {
  const st = typeof window !== 'undefined' ? window.__sharethis__ : null
  if (st && typeof st.initialize === 'function') st.initialize()
}

onMounted(() => {
  if (document.getElementById(SCRIPT_ID)) render()
  else loadScript()
})

watch(() => props.url, async () => {
  await nextTick()
  render()
})
</script>
