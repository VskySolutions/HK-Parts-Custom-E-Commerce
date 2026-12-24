<template>
  <q-page class="app-page">
    <AppListHeader
      title="Data Pump"
      subtitle="Bulk import and export of products, inventory, group pricing and images, plus the Google Shopping feed."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Tools' }, { label: 'Data Pump' }]"
    >
      <template #actions v-if="tab === 'status'">
        <q-input v-model="search" dense outlined debounce="300" placeholder="Search fields" style="min-width: 240px" @update:model-value="onBatchSearch">
          <template #prepend><q-icon name="o_search" /></template>
          <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''; onBatchSearch()" /></template>
        </q-input>
      </template>
    </AppListHeader>

    <q-tabs v-model="tab" dense align="left" class="text-grey-7 q-mb-md" active-color="primary" indicator-color="primary" narrow-indicator>
      <q-tab name="import" icon="o_upload" label="Import" no-caps />
      <q-tab name="export" icon="o_download" label="Export" no-caps />
      <q-tab name="google" icon="o_shopping_bag" label="Google Shopping" no-caps />
      <q-tab name="status" icon="o_history" label="Status" no-caps />
    </q-tabs>

    <q-tab-panels v-model="tab" animated keep-alive>
      <!-- Import -->
      <q-tab-panel name="import" class="q-pa-none">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-6">
            <AppSection title="Import Products" subtitle="CSV with Name, ProductType, TaxCategory (+ Sku, Price, Msrp …). All rows must pass or nothing is saved.">
              <q-file v-model="files.products" dense outlined accept=".csv" label="Products CSV" clearable :disable="!canWrite" />
              <div class="row justify-end q-mt-sm">
                <q-btn unelevated color="primary" no-caps icon="o_upload" label="Import products" :disable="!files.products || !canWrite" :loading="busy === 'products'" @click="importProducts" />
              </div>
              <div v-if="productResult" class="q-mt-sm text-caption">
                <span v-if="productResult.success" class="text-positive">{{ productResult.created }} created, {{ productResult.updated }} updated.</span>
                <template v-else>
                  <div class="text-negative">Nothing was saved. Fix these rows and try again:</div>
                  <div v-for="(e, i) in productResult.errors.slice(0, 20)" :key="i">Row {{ e.row }} · {{ e.field }}: {{ e.message }}</div>
                </template>
              </div>
            </AppSection>
          </div>

          <div class="col-12 col-md-6">
            <AppSection title="Import Inventory" subtitle="CSV: sku, qty_in_stock, stock_status (1 in stock, 0 out of stock, 2 backordered). Quantities are set, not added.">
              <!-- For Multiple Stores 
              <AppSelect v-model="inventoryStore" label="Store (when the row has no store column)" :options="storeOptions" :disable="!canWrite" /> -->
              <q-file v-model="files.inventory" dense outlined accept=".csv" label="Inventory CSV" clearable class="q-mt-sm" :disable="!canWrite" />
              <div class="row justify-end q-mt-sm">
                <q-btn unelevated color="primary" no-caps icon="o_upload" label="Import inventory" :disable="!files.inventory || !inventoryStore || !canWrite" :loading="busy === 'inventory'" @click="run('inventory', () => dataPumpApi.importInventory(files.inventory, inventoryStore))" />
              </div>
            </AppSection>
          </div>

          <div class="col-12 col-md-6">
            <AppSection title="Import Group Pricing" subtitle="CSV: sku, then one column per customer group named exactly like the group. Empty cell = remove that group's price.">
              <q-file v-model="files.prices" dense outlined accept=".csv" label="Group prices CSV" clearable :disable="!canWrite" />
              <div class="row justify-end q-mt-sm">
                <q-btn unelevated color="primary" no-caps icon="o_upload" label="Import group pricing" :disable="!files.prices || !canWrite" :loading="busy === 'prices'" @click="run('prices', () => dataPumpApi.importGroupPrices(files.prices))" />
              </div>
            </AppSection>
          </div>

          <div class="col-12 col-md-6">
            <AppSection title="Import Images" subtitle="CSV: sku, image1, image2 … naming files in a ZIP. Each image is added to the Media library and the product's pictures.">
              <q-file v-model="files.imageCsv" dense outlined accept=".csv" label="Images CSV" clearable :disable="!canWrite" />
              <q-file v-model="files.imageZip" dense outlined accept=".zip" label="Images ZIP (up to 500 MB)" clearable class="q-mt-sm" :disable="!canWrite" />
              <q-toggle v-model="removeExisting" label="Remove each product's current pictures first" :disable="!canWrite" />
              <div class="row justify-end q-mt-sm">
                <q-btn unelevated color="primary" no-caps icon="o_upload" label="Import images" :disable="!files.imageCsv || !files.imageZip || !canWrite" :loading="busy === 'images'" @click="run('images', () => dataPumpApi.importImages(files.imageCsv, files.imageZip, removeExisting))" />
              </div>
            </AppSection>
          </div>
        </div>
        <q-banner v-if="lastBatch" rounded :class="lastBatch.status === 'Failed' ? 'bg-red-1 text-negative' : 'bg-green-1 text-positive'" class="q-mt-md">
          {{ batchTypeLabels[lastBatch.type] || lastBatch.type }}: {{ lastBatch.summary }}
          <template #action>
            <q-btn v-if="lastBatch.errorCount" flat no-caps label="View errors" @click="openErrors(lastBatch)" />
          </template>
        </q-banner>
      </q-tab-panel>

      <!-- Export -->
      <q-tab-panel name="export" class="q-pa-none">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-4">
            <AppSection title="Export Products" subtitle="Full product catalog as CSV (same columns as the import).">
              <q-btn outline color="primary" no-caps icon="o_download" label="Download products.csv" :loading="busy === 'x-products'" @click="run('x-products', () => dataPumpApi.exportProducts(), true)" />
            </AppSection>
          </div>
          <div class="col-12 col-md-4">
            <AppSection title="Export Inventory" subtitle="One row per product, in the Import Inventory format.">

              <!-- For Multiple Stores 
              <AppSelect v-model="exportStore" label="Store" :options="[{ label: 'All stores', value: null }, ...storeOptions]" /> -->
              <q-btn outline color="primary" no-caps icon="o_download" label="Download inventory.csv" class="q-mt-sm" :loading="busy === 'x-inventory'" @click="run('x-inventory', () => dataPumpApi.exportInventory(exportStore), true)" />
            </AppSection>
          </div>
          <div class="col-12 col-md-4">
            <AppSection title="Export Group Pricing" subtitle="sku, name, price and a column per customer group — edit and re-import.">
              <AppSelect v-model="exportGroup" label="Customer group" :options="[{ label: 'All groups', value: null }, ...groupOptions]" />
              <q-btn outline color="primary" no-caps icon="o_download" label="Download group-prices.csv" class="q-mt-sm" :loading="busy === 'x-prices'" @click="run('x-prices', () => dataPumpApi.exportGroupPrices(exportGroup), true)" />
            </AppSection>
          </div>
        </div>
      </q-tab-panel>

      <!-- Google Shopping -->
      <q-tab-panel name="google" class="q-pa-none">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-7">
            <AppSection title="Feed settings">
              <q-toggle v-model="gs.enabled" label="Enabled" color="primary" :disable="!canWrite" />
              <AppTextField v-model="gs.feedTitle" label="Feed title" :disable="!canWrite" />
              <AppTextField v-model="gs.fileName" label="Filename" hint="Ends in .xml; part of the feed URL" :disable="!canWrite" />
              <AppTextField v-model="gs.description" label="Description" type="textarea" autogrow :disable="!canWrite" />
              <div class="row q-col-gutter-sm">
                <div class="col-6"><AppSelect v-model="gs.itemIdField" label="Item ID field" :options="[{ label: 'SKU', value: 'SKU' }, { label: 'Product ID', value: 'ID' }]" :disable="!canWrite" /></div>
                <div class="col-6"><AppSelect v-model="gs.condition" label="Condition" :options="[{ label: 'new', value: 'new' }, { label: 'refurbished', value: 'refurbished' }, { label: 'used', value: 'used' }]" :disable="!canWrite" /></div>
              </div>
              <q-toggle v-model="gs.sendWeight" label="Send shipping weight (lb)" :disable="!canWrite" />
              <AppTextField v-model="gs.googleCategory" label="Global product category (numeric)" hint="Google product taxonomy id applied to every item, e.g. 632" :disable="!canWrite" />
              <div v-if="canWrite" class="row justify-end q-mt-sm">
                <q-btn unelevated color="primary" no-caps icon="o_save" label="Save" :loading="busy === 'gs-save'" @click="saveGoogle" />
              </div>
            </AppSection>
          </div>
          <div class="col-12 col-md-5">
            <AppSection title="Feed">
              <div class="text-caption text-grey-7">Feed URL (give this to Google Merchant Center):</div>
              <div class="q-mb-sm" style="word-break: break-all"><a :href="feedUrl" target="_blank">{{ feedUrl }}</a></div>
              <div class="text-caption">Last generated: {{ gsSaved.lastGeneratedUtc ? formatDateTime(gsSaved.lastGeneratedUtc) : 'never' }}<span v-if="gsSaved.lastItemCount != null"> · {{ gsSaved.lastItemCount }} items</span></div>
              <div class="text-caption text-grey-6 q-mb-sm">Includes published simple products priced above zero. Rebuilt at most hourly when Google fetches it.</div>
              <q-btn outline color="primary" no-caps icon="o_play_arrow" label="Generate now" :disable="!gsSaved.enabled" :loading="busy === 'gs-run'" @click="runGoogle" />
            </AppSection>
          </div>
        </div>
      </q-tab-panel>

      <!-- Status -->
      <q-tab-panel name="status" class="q-pa-none">
        <AppDataTable
          page-key="tools-data-batches"
          row-key="id"
          title="Data Pump runs"
          :rows="batches"
          :columns="batchColumns"
          :loading="batchLoading"
          :pagination="batchPagination"
          show-actions
          @request="(p) => loadBatches(p)"
          @refresh="loadBatches()"
        >
          <template #body-cell-type="cell"><q-td :props="cell">{{ batchTypeLabels[cell.row.type] || cell.row.type }}</q-td></template>
          <template #body-cell-startedOnUtc="cell"><q-td :props="cell">{{ formatDateTime(cell.row.startedOnUtc) }}</q-td></template>
          <template #body-cell-status="cell">
            <q-td :props="cell"><q-badge :color="cell.row.status === 'Failed' ? 'negative' : cell.row.status === 'Running' ? 'blue' : 'positive'" :label="cell.row.status" /></q-td>
          </template>
          <template #actions="{ row }">
            <q-btn v-if="row.errorCount" flat dense no-caps color="negative" :label="`${row.errorCount} errors`" @click="openErrors(row)" />
            <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="removeBatch(row)"><q-tooltip>Delete</q-tooltip></q-btn>
          </template>
        </AppDataTable>
      </q-tab-panel>
    </q-tab-panels>

    <q-dialog v-model="errorsOpen">
      <q-card style="min-width: 480px; max-width: 760px">
        <q-card-section class="row items-center">
          <div class="text-h6">Row errors</div>
          <q-space />
          <q-btn flat round dense icon="o_close" v-close-popup />
        </q-card-section>
        <q-card-section style="max-height: 60vh; overflow: auto">
          <q-markup-table flat dense bordered>
            <thead><tr><th class="text-left">Row</th><th class="text-left">SKU</th><th class="text-left">Problem</th></tr></thead>
            <tbody>
              <tr v-for="(e, i) in errors" :key="i"><td>{{ e.row }}</td><td>{{ e.sku }}</td><td style="white-space: normal">{{ e.message }}</td></tr>
            </tbody>
          </q-markup-table>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup>
/* Tools → Data Pump (PHP /echo/data/*): imports, exports, Google Shopping feed and run status. */
import { ref, reactive, computed, onMounted } from 'vue'
import { dataPumpApi, batchTypeLabels, storeOptionsApi, customerGroupOptionsApi, formatDateTime, itemsOf } from 'modules/tools/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))
const tab = ref('import')
const busy = ref(null)

const files = reactive({ products: null, inventory: null, prices: null, imageCsv: null, imageZip: null })
const removeExisting = ref(false)
const lastBatch = ref(null)
const productResult = ref(null)

const storeOptions = ref([])
const groupOptions = ref([])
const inventoryStore = ref(null)
const exportStore = ref(null)
const exportGroup = ref(null)

async function run (key, fn, isDownload = false) {
  busy.value = key
  try {
    const res = await fn()
    if (!isDownload) {
      lastBatch.value = res
      if (res.status === 'Failed') notify.error(res.summary || 'Import failed')
      else notify.success(res.summary || 'Done')
      files[{ inventory: 'inventory', prices: 'prices', images: 'imageCsv' }[key]] = null
      if (key === 'images') files.imageZip = null
    }
    loadBatches()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy.value = null
  }
}

async function importProducts () {
  busy.value = 'products'
  try {
    productResult.value = await dataPumpApi.importProducts(files.products)
    if (productResult.value.success) { notify.success('Products imported'); files.products = null } else notify.error('Import rejected — see the row errors')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}

// ---- Google Shopping ----
const gs = reactive({ enabled: false, fileName: 'google-shopping.xml', feedTitle: '', description: '', itemIdField: 'SKU', sendWeight: false, condition: 'new', googleCategory: '' })
const gsSaved = ref({})
const apiBase = (process.env.API_BASE_URL || '').replace(/\/$/, '')
const feedUrl = computed(() => `${apiBase}/api/storefront/feeds/${gsSaved.value.fileName || gs.fileName}`)

function hydrateGoogle (s) {
  gsSaved.value = s
  Object.assign(gs, { enabled: s.enabled, fileName: s.fileName, feedTitle: s.feedTitle || '', description: s.description || '', itemIdField: s.itemIdField, sendWeight: s.sendWeight, condition: s.condition, googleCategory: s.googleCategory || '' })
}
async function saveGoogle () {
  busy.value = 'gs-save'
  try { hydrateGoogle(await dataPumpApi.saveGoogleShopping({ ...gs })); notify.success('Google Shopping settings saved') } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}
async function runGoogle () {
  busy.value = 'gs-run'
  try {
    const res = await dataPumpApi.runGoogleShopping()
    notify.success(`Feed generated with ${res.itemCount} items`)
    hydrateGoogle(await dataPumpApi.googleShopping())
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}

// ---- Status ----
const search = ref('')
const batchColumns = [
  { name: 'startedOnUtc', label: 'Started', field: 'startedOnUtc', align: 'left', sortable: true },
  { name: 'type', label: 'Type', field: 'type', align: 'left', sortable: true },
  { name: 'fileName', label: 'File', field: 'fileName', align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'status', align: 'center', sortable: true },
  { name: 'processed', label: 'Rows', field: 'processed', align: 'right', sortable: true },
  { name: 'updated', label: 'Updated', field: 'updated', align: 'right', sortable: true },
  { name: 'startedBy', label: 'By', field: 'startedBy', align: 'left', sortable: true }
]
const batches = ref([])
const batchLoading = ref(false)
const batchPagination = ref({ page: 1, rowsPerPage: 20, rowsNumber: 0 })

function onBatchSearch () { loadBatches({ pagination: {...batchPagination.value, page: 1 }}) }

async function loadBatches (props) {
  const p = props?.pagination || batchPagination.value
  batchLoading.value = true
  try {
    const res = await dataPumpApi.batches({
      page: p.page,
      pageSize: p.rowsPerPage,
      search: search.value.trim() || undefined,
      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    batches.value = itemsOf(res)
    batchPagination.value = { ...p, rowsNumber: res?.totalCount ?? batches.value.length }
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { batchLoading.value = false }
}

const errorsOpen = ref(false)
const errors = ref([])
async function openErrors (row) {
  errors.value = []
  errorsOpen.value = true
  try { errors.value = await dataPumpApi.batchErrors(row.id) } catch (err) { notify.error(getApiErrorMessage(err)) }
}
async function removeBatch (row) {
  if (!(await deleteConfirmation('this run and its errors'))) return
  try { await dataPumpApi.removeBatch(row.id); loadBatches() } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(async () => {
  loadBatches()
  try {
    const [stores, groups, google] = await Promise.all([storeOptionsApi.list(), customerGroupOptionsApi.list(), dataPumpApi.googleShopping()])
    storeOptions.value = itemsOf(stores).map((s) => ({ label: s.name, value: s.id }))
    groupOptions.value = itemsOf(groups).map((g) => ({ label: g.name, value: g.id }))
    if (!inventoryStore.value && storeOptions.value.length) inventoryStore.value = storeOptions.value[0].value
    hydrateGoogle(google)
  } catch (err) { notify.error(getApiErrorMessage(err)) }
})
</script>
