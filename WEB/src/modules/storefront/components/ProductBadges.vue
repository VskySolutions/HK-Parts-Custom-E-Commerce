<template>
  <span v-if="product.onSale" class="sf-badge sf-badge--sale">{{ saleLabel }}</span>
  <span v-if="product.condition" class="sf-badge sf-badge--condition" :class="isNew ? 'sf-badge--new' : 'sf-badge--out'">{{ product.condition }}</span>
</template>

<script setup>
/*
 * The PHP site's product badges: "Sale" while a sale price is running, and the product's Condition attribute
 * (New, New Old Stock, Used…). Anything starting with "New" gets the blue badge, the rest grey, as in PHP.
 */
import { computed } from 'vue'

const props = defineProps({
  product: { type: Object, required: true },
  saleLabel: { type: String, default: 'Sale' }
})

const isNew = computed(() => /^new/i.test(props.product.condition || ''))
</script>
