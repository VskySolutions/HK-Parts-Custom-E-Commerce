<template>
  <q-page class="app-page">
    <AppListHeader
      title="Promotions"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Promotions' }]"
      :show-add="false"
      show-back
      @back="router.push('/dashboard')"
    />
    <q-card flat bordered class="app-tabs-toolbar q-mb-md">
      <div class="app-tabs-toolbar__body">
        <q-tabs v-model="tab" dense no-caps align="left" active-color="primary" indicator-color="primary" class="text-grey-7" @update:model-value="onTab">
          <q-tab name="promotions" label="Coupons" icon="o_sell" />
          <q-tab name="discounts" label="Discounts" icon="o_local_offer" />
          <q-tab name="coupons" label="Coupon Codes" icon="o_confirmation_number" />
        </q-tabs>

        <div class="app-tabs-toolbar__actions">
          <q-input v-model="search" dense outlined debounce="400" :placeholder="searchPlaceholder" style="min-width: 220px">
            <template #prepend><q-icon name="o_search" /></template>
            <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''" /></template>
          </q-input>
          <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" @click="panelRef?.openFilters()">
            <q-badge v-if="filterCount" color="red" floating>{{ filterCount }}</q-badge>
          </q-btn>
          <q-btn v-if="canWrite" color="primary" unelevated no-caps icon="o_add" :label="addLabel" @click="panelRef?.onAdd()" />
        </div>
      </div>
    </q-card>

    <component :is="activeComponent" ref="panelRef" :search="search" @filter-count="filterCount = $event" />
  </q-page>
</template>

<script setup>
/* Promotions admin (WO-115): Discounts + Coupon Codes sub-tabs in a bordered card, with a shared
 * toolbar next to the tabs driving the active panel (dynamic component). */
import { ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { usePermissions } from 'composables/usePermissions'
import AppListHeader from 'components/common/AppListHeader.vue'
import DiscountsPanel from 'modules/pricing/components/DiscountsPanel.vue'
import CouponsPanel from 'modules/pricing/components/CouponsPanel.vue'
import PromotionsPanel from 'modules/pricing/components/PromotionsPanel.vue'

const route = useRoute()
const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))

// "Coupons" = the PHP site's coupon screen (one form per coupon); "Discounts" are automatic rules and
// "Coupon Codes" lists every code, including extra codes bound to a discount.
const TABS = {
  promotions: { component: PromotionsPanel, placeholder: 'Search name or code', add: 'Add New Coupon' },
  discounts: { component: DiscountsPanel, placeholder: 'Search discounts', add: 'New discount' },
  coupons: { component: CouponsPanel, placeholder: 'Search codes', add: 'New code' }
}

const tab = ref(TABS[route.query.tab] ? route.query.tab : 'promotions')
const search = ref('')
const filterCount = ref(0)
const panelRef = ref(null)

const activeComponent = computed(() => TABS[tab.value].component)
const searchPlaceholder = computed(() => TABS[tab.value].placeholder)
const addLabel = computed(() => TABS[tab.value].add)

function onTab (value) {
  search.value = ''
  filterCount.value = 0
  router.replace({ query: { ...route.query, tab: value } })
}
</script>
