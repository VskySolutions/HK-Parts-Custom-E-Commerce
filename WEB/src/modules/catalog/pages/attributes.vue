<template>
  <q-page class="app-page">
    <AppListHeader
      title="Attributes"
      subtitle="Manage the global attribute library used for variants and storefront filters."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Catalog' }, { label: 'Attributes' }]"
      :show-add="false"
      show-back
      @back="router.push('/dashboard')"
    />

    <q-card flat bordered class="app-tabs-toolbar q-mb-md">
      <div class="app-tabs-toolbar__body">
        <q-tabs
          v-model="tab"
          dense
          no-caps
          align="left"
          active-color="primary"
          indicator-color="primary"
          class="text-grey-7"
          @update:model-value="onTab"
        >
          <q-tab name="product" label="Product Attributes" icon="o_palette" />
          <q-tab name="specification" label="Specification Attributes" icon="o_tune" />
        </q-tabs>

        <div class="app-tabs-toolbar__actions">
          <q-input v-model="search" dense outlined debounce="400" placeholder="Search attributes" style="min-width: 220px">
            <template #prepend><q-icon name="o_search" /></template>
            <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''" /></template>
          </q-input>
          <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" @click="panelRef?.openFilters()">
            <q-badge v-if="filterCount" color="red" floating>{{ filterCount }}</q-badge>
          </q-btn>
          <q-btn v-if="canWrite" color="primary" unelevated no-caps icon="o_add" :label="tab === 'specification' ? 'Add specification attribute' : 'Add product attribute'" @click="panelRef?.onAdd()" />
        </div>
      </div>
    </q-card>

    <!-- Which kind to create: the two tabs feed different parts of the product page. -->
    <q-banner dense class="bg-blue-1 text-grey-9 rounded-borders q-mb-md">
      <template #avatar><q-icon name="o_info" color="primary" /></template>
      <template v-if="tab === 'product'">
        <b>Product attributes</b> are options the <b>shopper</b> picks or types when buying (Size, Color, engraving text).
        They are <b>not</b> shown on every product's General tab — assign them per product (Variants tab, or Organization tab → Custom input fields).
        <div class="q-mt-xs">
          Need a field on every product's <b>General tab</b>? Use a
          <a class="text-primary cursor-pointer text-weight-medium" @click="switchTab('specification')">Specification attribute</a> (pick from a list, e.g. Condition) or a
          <router-link class="text-primary text-weight-medium" :to="{ name: 'catalog-custom-fields' }">Custom field</router-link> (free text, e.g. Caliber).
        </div>
      </template>
      <template v-else>
        <b>Specification attributes</b> describe the product with a fixed list of values (Condition: New / Used). Each one shows on every
        product's <b>General tab → Product specifications</b> once it has at least one option, and filterable ones become category filters.
        For free-text values use a <router-link class="text-primary text-weight-medium" :to="{ name: 'catalog-custom-fields' }">Custom field</router-link> instead.
      </template>
    </q-banner>

    <component :is="activeComponent" ref="panelRef" :search="search" @filter-count="filterCount = $event" />
  </q-page>
</template>

<script setup>
/*
 * Catalog → Attributes (WO-15): the global attribute library admin screen, with two
 * sub-tabs — Product Attributes (variant-driving) and Specification Attributes (facets).
 * The tabs sit on the left of a bordered card, the active panel's search/filter/add toolbar on
 * the right of the same row; only the active panel is mounted (dynamic component), which drives the
 * shared toolbar via an exposed onAdd/openFilters + a filter-count event. Deep-linkable via ?tab=.
 */
import { ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { usePermissions } from 'composables/usePermissions'
import AppListHeader from 'components/common/AppListHeader.vue'
import ProductAttributesPanel from 'modules/catalog/components/ProductAttributesPanel.vue'
import SpecificationAttributesPanel from 'modules/catalog/components/SpecificationAttributesPanel.vue'

const route = useRoute()
const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))

const tab = ref(route.query.tab === 'specification' ? 'specification' : 'product')
const search = ref('')
const filterCount = ref(0)
const panelRef = ref(null)

const activeComponent = computed(() =>
  tab.value === 'specification' ? SpecificationAttributesPanel : ProductAttributesPanel
)

function switchTab (value) {
  tab.value = value
  onTab(value)
}

function onTab (value) {
  search.value = ''
  filterCount.value = 0
  router.replace({ query: { ...route.query, tab: value } })
}
</script>
