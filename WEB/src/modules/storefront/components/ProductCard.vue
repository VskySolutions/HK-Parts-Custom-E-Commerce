<template>
  <StorefrontProductCard :product="product" :show-compare="showCompare" />
</template>

<script setup>
/*
 * Storefront product card (WO-19). Renders the shared StorefrontProductCard so
 * every product grid and row has the same design and behaviour.
 */
import StorefrontProductCard from 'modules/storefront/components/StorefrontProductCard.vue'

defineProps({
  product: { type: Object, required: true },
  showCompare: { type: Boolean, default: true }
})
</script>
