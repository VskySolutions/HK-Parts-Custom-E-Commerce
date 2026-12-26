<template>
  <div v-if="blocks.length" class="cms-page-product-blocks">
    <PageRelatedProducts v-for="b in blocks" :key="b.id" :widget="{ entries: [b], heading: '' }" />
  </div>
</template>

<script setup>
/*
 * Layout → Product Blocks linked to a page (entry → Page Assn.): each block's products as a grid under the
 * block subtitle, after the page content. In PHP a block only showed through a "Related Products" widget
 * (template page-related-products) placed on the page; here linking the page is enough. When that widget is
 * on the page it already shows the first linked block, so that one is skipped to avoid showing it twice.
 */
import { ref, watch } from 'vue'
import { layoutApi } from 'modules/storefront/layout-api'
import { fetchPageWidgets } from 'modules/storefront/composables/usePageWidgets'
import PageRelatedProducts from './widgets/PageRelatedProducts.vue'

const props = defineProps({ pageSlug: { type: String, default: '' } })
const blocks = ref([])

watch(() => props.pageSlug, async (slug) => {
  blocks.value = []
  if (!slug) return
  try {
    const [rows, widgets] = await Promise.all([
      layoutApi.entries('featured-products', { pageSlug: slug }),
      fetchPageWidgets(slug)
    ])
    if (slug !== props.pageSlug) return
    let list = Array.isArray(rows) ? rows : (rows?.items || [])
    // The widget renders the first linked block (whether or not it has products): skip exactly that one.
    if (widgets.some((w) => w.template === 'page-related-products')) list = list.slice(1)
    blocks.value = list.filter((e) => (e.products || []).length)
  } catch {
    blocks.value = []
  }
}, { immediate: true })
</script>
