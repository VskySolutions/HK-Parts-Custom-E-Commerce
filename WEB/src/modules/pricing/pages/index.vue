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
          <q-tab v-for="t in visibleTabs" :key="t.name" :name="t.name" :label="t.label" :icon="t.icon" />
        </q-tabs>

        <div class="app-tabs-toolbar__actions">
          <q-input v-model="search" dense outlined debounce="400" :placeholder="searchPlaceholder" style="min-width: 220px">
            <template #prepend><q-icon name="o_search" /></template>
            <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''" /></template>
          </q-input>
          <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" @click="panelRef?.openFilters()">
            <q-badge v-if="filterCount" color="red" floating>{{ filterCount }}</q-badge>
          </q-btn>
          <q-btn v-if="canAdd" color="primary" unelevated no-caps icon="o_add" :label="addLabel" @click="panelRef?.onAdd()" />
        </div>
      </div>
    </q-card>

    <component :is="activeComponent" ref="panelRef" :search="search" @filter-count="filterCount = $event" />
  </q-page>
</template>

<script setup>
/* Promotions admin (WO-115): Coupons / Discounts / Coupon Codes / Gift Certificates (merged in 2026-12-11) sub-tabs in a bordered card, with a shared
 * toolbar next to the tabs driving the active panel (dynamic component). */
import { ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { usePermissions } from 'composables/usePermissions'
import AppListHeader from 'components/common/AppListHeader.vue'
import DiscountsPanel from 'modules/pricing/components/DiscountsPanel.vue'
import CouponsPanel from 'modules/pricing/components/CouponsPanel.vue'
import PromotionsPanel from 'modules/pricing/components/PromotionsPanel.vue'
import GiftCertificatesPanel from 'modules/gift-certificates/components/GiftCertificatesPanel.vue'

const route = useRoute()
const router = useRouter()
const { has } = usePermissions()

// "Coupons" = the PHP site's coupon screen (one form per coupon); "Discounts" are automatic rules and
// "Coupon Codes" lists every code, including extra codes bound to a discount.
const TABS = {
  promotions: { label: 'Coupons', icon: 'o_sell', component: PromotionsPanel, placeholder: 'Search name or code', add: 'Add New Coupon', view: 'Catalog.Read', write: 'Catalog.Write' },
  discounts: { label: 'Discounts', icon: 'o_local_offer', component: DiscountsPanel, placeholder: 'Search discounts', add: 'New discount', view: 'Catalog.Read', write: 'Catalog.Write' },
  coupons: { label: 'Coupon Codes', icon: 'o_confirmation_number', component: CouponsPanel, placeholder: 'Search codes', add: 'New code', view: 'Catalog.Read', write: 'Catalog.Write' },
  'gift-certificates': { label: 'Gift Certificates', icon: 'o_redeem', component: GiftCertificatesPanel, placeholder: 'Code, recipient or purchaser', add: 'Create Gift Certificate', view: 'GiftCertificates.Manage', write: 'GiftCertificates.Manage' }
}

// Each user sees only the tabs their permissions allow; an unknown or forbidden ?tab= opens the first one.
const visibleTabs = computed(() => Object.entries(TABS).filter(([, t]) => has(t.view)).map(([name, t]) => ({ name, ...t })))
const tabAllowed = (name) => !!TABS[name] && has(TABS[name].view)
const tab = ref(tabAllowed(route.query.tab) ? route.query.tab : (visibleTabs.value[0]?.name || 'promotions'))
const search = ref('')
const filterCount = ref(0)
const panelRef = ref(null)

const activeComponent = computed(() => TABS[tab.value].component)
const searchPlaceholder = computed(() => TABS[tab.value].placeholder)
const addLabel = computed(() => TABS[tab.value].add)
// Add button: Catalog.Write for coupons/discounts, GiftCertificates.Manage for gift certificates.
const canAdd = computed(() => has(TABS[tab.value].write))

function onTab (value) {
  search.value = ''
  filterCount.value = 0
  router.replace({ query: { ...route.query, tab: value } })
}
</script>
