<template>
  <LatestMedia v-if="entries.length" :widget="{ heading: 'Related Media', entries }" class="cms-page-media" />
</template>

<script setup>
/*
 * Layout → Media entries linked to what is being viewed, as Media Center cards after the content: a CMS page
 * (entry → Page Assn.), or a catalog category or product (entry → Catalog Assn.). Pass exactly one of the props.
 * In PHP they only showed through a "Latest Media" widget placed on the page; here linking the page is enough.
 * When that widget is on the page it already shows the linked entries, so nothing is added here.
 */
import { ref, watch } from 'vue'
import { layoutApi } from 'modules/storefront/layout-api'
import { fetchPageWidgets } from 'modules/storefront/composables/usePageWidgets'
import LatestMedia from './widgets/LatestMedia.vue'

const props = defineProps({
  pageSlug: { type: String, default: '' },
  productCategoryId: { type: String, default: null },
  productId: { type: String, default: null }
})
const entries = ref([])

let request = 0
watch(() => [props.pageSlug, props.productCategoryId, props.productId], async ([pageSlug, productCategoryId, productId]) => {
  const current = ++request
  entries.value = []
  const params = pageSlug ? { pageSlug } : productCategoryId ? { productCategoryId } : productId ? { productId } : null
  if (!params) return
  try {
    const [rows, widgets] = await Promise.all([
      layoutApi.entries('media', params),
      fetchPageWidgets(pageSlug)
    ])
    if (current !== request || widgets.some((w) => w.template === 'latest-media')) return
    entries.value = Array.isArray(rows) ? rows : []
  } catch { /* nothing to show */ }
}, { immediate: true })
</script>
