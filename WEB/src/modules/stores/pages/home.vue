<template>
  <q-page v-if="!loaded" class="app-page">
    <q-inner-loading showing color="primary" />
  </q-page>
  <StoreInformation v-else-if="singleStore" />
  <StoreList v-else />
</template>

<script setup>
/*
 * /stores: single-store mode (the default, PHP parity) shows the Store Information page; multi-store mode shows
 * the Stores list. Switching the mode on Store Information updates the shared store-mode cache, so this swaps view.
 */
import { useStoreMode } from 'composables/useStoreMode'
import StoreInformation from 'modules/stores/pages/store-information.vue'
import StoreList from 'modules/stores/pages/index.vue'

const { loaded, singleStore } = useStoreMode()
</script>
