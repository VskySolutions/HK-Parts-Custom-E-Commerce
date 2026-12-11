<template>
  <q-page class="app-page">
    <AppListHeader
      title="Catalog Config"
      subtitle="Inventory, backorder, review, search and admin product-list settings."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Settings' }, { label: 'Catalog Config' }]"
    >
      <template #actions>
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_save" label="Save" :loading="saving" :disable="loading" @click="save" />
      </template>
    </AppListHeader>

    <q-inner-loading :showing="loading" color="primary" />

    <div v-if="!loading" class="row q-col-gutter-md">
      <div class="col-12 col-md-6">
        <AppSection title="General catalog settings">
          <q-toggle v-model="f.useInventory" label="Enable inventory tracking" :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mb-sm">Off: checkout never blocks for stock. Same switch as Checkout Settings → Inventory.</div>
          <q-toggle v-model="f.showOutOfStock" label="Show out of stock products on the storefront" :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mb-sm">Off: category pages and search hide products a shopper cannot buy.</div>
          <q-toggle v-model="f.lowStockNotify" label="Send low stock notifications" :disable="!canWrite" />
          <AppTextField v-if="f.lowStockNotify" v-model="f.lowStockEmail" label="Low stock notification email" hint="Comma separate several addresses. Sent when a store's stock reaches its threshold." :error="!!errors.LowStockEmail" :error-message="errors.LowStockEmail" :disable="!canWrite" />
          <q-toggle v-model="f.showYouMayAlsoLike" label='Show "You May Also Like" on category and product pages' :disable="!canWrite" />
          <q-toggle v-model="f.allowBackorders" label="Enable backorders (every product)" :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mb-sm">On: products may be bought with no stock unless marked Out of stock.</div>
          <AppTextField v-model="f.backorderMessage" label="Global backorder message" type="textarea" autogrow :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mt-sm">Back in stock emails ("Notify Me") are switched on or off with the "Back In Stock" template on <router-link to="/email-templates">Email Templates</router-link>.</div>
          <q-separator class="q-my-md" />
          <div class="text-caption text-orange-9 q-mb-xs">Saved now; the storefront does not use these yet:</div>
          <q-toggle v-model="f.brandPages" label="Enable brand landing pages" :disable="!canWrite" />
          <AppTextField v-model="f.cartExpirationMinutes" type="number" label="Cart expiration time (minutes)" :disable="!canWrite" />
          <q-toggle v-model="f.removeCartOnLogout" label="Remove cart on logout" :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mt-sm">"Enable E-Commerce" is managed on <router-link to="/settings/commerce">Commerce Mode</router-link>.</div>
        </AppSection>

        <AppSection title="Admin product list">
          <div class="row q-col-gutter-sm">
            <div class="col-7"><AppSelect v-model="f.adminDefaultSort" label="Default listing sort" :options="sortOptions" :disable="!canWrite" /></div>
            <div class="col-5"><AppSelect v-model="f.adminDefaultSortDir" label="Direction" :options="[{ label: 'Ascending', value: 'asc' }, { label: 'Descending', value: 'desc' }]" :disable="!canWrite" /></div>
          </div>
          <AppSelect v-model="f.adminGridFields" label="Listing grid fields" :options="gridOptions" multiple use-chips hint="Saved for the product grid's default columns." :disable="!canWrite" />
        </AppSection>
      </div>

      <div class="col-12 col-md-6">
        <AppSection title="Review settings">
          <q-toggle v-model="f.reviewRequireApproval" label="Require approval for reviews" :disable="!canWrite" />
          <div class="text-caption text-grey-6 q-mb-sm">Off: new reviews are published at once.</div>
          <q-toggle v-model="f.reviewNotify" label="Send new review notifications" :disable="!canWrite" />
          <AppTextField v-if="f.reviewNotify" v-model="f.reviewNotifyEmail" label="New review notification email" hint="Comma separate several addresses." :error="!!errors.ReviewNotifyEmail" :error-message="errors.ReviewNotifyEmail" :disable="!canWrite" />
          <div class="text-caption text-orange-9 q-mt-sm q-mb-xs">Saved now; review uploads are not built yet:</div>
          <q-toggle v-model="f.reviewAllowImages" label="Allow user images" :disable="!canWrite" />
          <q-toggle v-model="f.reviewAllowVideo" label="Allow user video" :disable="!canWrite" />
        </AppSection>

        <AppSection title="Yotpo">
          <div class="text-caption text-orange-9 q-mb-xs">Saved now; the Yotpo integration is not built yet.</div>
          <q-toggle v-model="f.yotpoEnabled" label="Enable Yotpo" :disable="!canWrite" />
          <AppTextField v-model="f.yotpoStartingOrderId" label="Starting Yotpo order ID" :disable="!canWrite" />
          <AppTextField v-model="f.yotpoApiKey" label="Yotpo API key" :placeholder="saved.hasYotpoApiKey ? 'Saved — leave blank to keep' : ''" :disable="!canWrite" />
          <AppTextField v-model="f.yotpoApiSecret" label="Yotpo API secret" type="password" :placeholder="saved.hasYotpoApiSecret ? 'Saved — leave blank to keep' : ''" :disable="!canWrite" />
        </AppSection>

        <AppSection title="Search settings">
          <div class="text-caption text-orange-9 q-mb-xs">Saved now; storefront search does not use these yet.</div>
          <AppSelect v-model="f.searchType" label="Search type" :options="[{ label: 'Standard', value: 'standard' }, { label: 'Fuzzy', value: 'fuzzy' }]" :disable="!canWrite" />
          <AppTextField v-if="f.searchType === 'fuzzy'" v-model="f.searchFuzziness" type="number" label="Fuzzy distance (0–5)" :disable="!canWrite" />
          <AppTextField v-model="f.searchFields" label="Search fields / weights" type="textarea" autogrow hint="e.g. name^3, sku^2, description" :disable="!canWrite" />
          <AppTextField v-model="f.searchMaxResults" type="number" label="Max search results" :disable="!canWrite" />
        </AppSection>
      </div>
    </div>
  </q-page>
</template>

<script setup>
/* Settings → Catalog → Catalog Config (PHP /echo/settings/catalog). */
import { ref, reactive, computed, onMounted } from 'vue'
import { catalogSettingsApi } from 'modules/tools/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Settings.Write'))

const sortOptions = ['name', 'sku', 'price', 'stock', 'created', 'updated'].map((v) => ({ label: v[0].toUpperCase() + v.slice(1), value: v }))
const gridOptions = ['sku', 'name', 'stock', 'ebay', 'type', 'status', 'images', 'variants', 'attachments', 'created', 'updated', 'link']
  .map((v) => ({ label: v[0].toUpperCase() + v.slice(1), value: v }))

const f = reactive({})
const saved = ref({})
const errors = reactive({})
const loading = ref(true)
const saving = ref(false)

function hydrate (s) {
  saved.value = s
  Object.assign(f, s, { yotpoApiKey: '', yotpoApiSecret: '' })
}

async function save () {
  for (const k of Object.keys(errors)) delete errors[k]
  saving.value = true
  const num = (v) => (v === '' || v === null || v === undefined ? null : Number(v))
  try {
    hydrate(await catalogSettingsApi.save({
      ...f,
      cartExpirationMinutes: num(f.cartExpirationMinutes),
      searchFuzziness: num(f.searchFuzziness),
      searchMaxResults: num(f.searchMaxResults),
      yotpoApiKey: f.yotpoApiKey ? f.yotpoApiKey : null,
      yotpoApiSecret: f.yotpoApiSecret ? f.yotpoApiSecret : null
    }))
    notify.success('Catalog settings updated successfully')
  } catch (err) {
    for (const [k, v] of Object.entries(err?.response?.data?.errors || {})) errors[k] = Array.isArray(v) ? v[0] : String(v)
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

onMounted(async () => {
  try { hydrate(await catalogSettingsApi.get()) } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
})
</script>
