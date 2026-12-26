<template>
  <section v-if="products.length" class="sf-section">
    <div class="sf-container">
      <h2 v-if="block.subtitle || widget.heading" class="cms-w-heading">{{ block.subtitle || widget.heading }}</h2>
      <div class="row q-col-gutter-md q-mt-sm">
        <div v-for="p in products" :key="p.id" class="col-6 col-sm-4 col-md-3">
          <ProductCard :product="p" />
        </div>
      </div>
    </div>
  </section>
</template>

<script setup>
/* Widget template "page-related-products" (PHP components/Widgets/page-related-products): the first
   Product Block entry attached to this page, its published products as a grid under the block title. */
import { ref, computed, watch } from 'vue'
import { storefrontApi } from 'modules/storefront/api'
import ProductCard from 'modules/storefront/components/ProductCard.vue'

const props = defineProps({ widget: { type: Object, required: true } })
const block = computed(() => props.widget.entries[0] || {})
const products = ref([])

watch(() => (block.value.products || []).map((p) => p.id).join(','), async (ids) => {
  products.value = []
  if (!ids) return
  try {
    const rows = await storefrontApi.recentlyViewed(ids.split(','))
    products.value = Array.isArray(rows) ? rows : []
  } catch { /* render nothing, like PHP when the products are gone */ }
}, { immediate: true })
</script>
