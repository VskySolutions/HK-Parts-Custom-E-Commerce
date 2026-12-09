<template>
  <q-page class="flex flex-center q-pa-lg">
    <div v-if="notFound" class="text-center">
      <q-icon name="o_error_outline" size="64px" color="grey-7" />
      <div class="text-h4 q-mt-md">404</div>
      <div class="text-subtitle1 text-grey-8 q-mb-md">The page you are looking for does not exist.</div>
      <q-btn unelevated color="primary" label="Back to home" :to="{ name: 'shop-home' }" no-caps />
    </div>
    <q-spinner v-else size="40px" color="primary" />
  </q-page>
</template>

<script setup>
/*
 * Any URL the router has no page for (e.g. PHP-era /stores/cary, /hk-parts/ump-parts, /contact-us/thank-you).
 * Single-segment URLs go through pages/referral.vue first; both end in useLegacyPath, which moves the visitor
 * to the new URL, or this page shows the 404 message.
 */
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useLegacyPath } from 'modules/storefront/composables/useLegacyPath'

const route = useRoute()
const { redirectLegacyPath } = useLegacyPath()
const notFound = ref(false)

watch(() => route.path, async (path) => {
  if (route.name !== 'shop-legacy-path') return // already moved on to the new page
  notFound.value = false
  if (!(await redirectLegacyPath(path))) notFound.value = true
}, { immediate: true })
</script>
