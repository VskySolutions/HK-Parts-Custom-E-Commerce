<template>
  <q-page class="app-page">
    <AppListHeader
      title="Products"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Products' }]"
      :show-add="canWrite"
      add-label="New product"
      @add="onAdd"
    >
      <template #actions>
        <q-input
          v-model="search"
          dense
          outlined
          debounce="400"
          placeholder="Quick search by name or SKU"
          class="admin-search-input"
          style="min-width: 240px"
          @update:model-value="reload"
        >
          <template #prepend><q-icon name="o_search" /></template>
          <template v-if="search" #append>
            <q-icon name="o_close" class="cursor-pointer" @click="search = ''; reload()" />
          </template>
        </q-input>
        <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" class="q-mr-sm" @click="filtersOpen = true">
          <q-badge v-if="activeFilterCount" color="red" floating>{{ activeFilterCount }}</q-badge>
        </q-btn>
        <q-btn v-if="canWrite" outline color="primary" no-caps icon="o_swap_vert" label="Import / Export" @click="goImportExport" />
      </template>
    </AppListHeader>

    <AppFilterDrawer v-model="filtersOpen" title="Filter products" :clear-disabled="activeFilterCount === 0" @clear="clearFilters">
      <AppSelect
        v-model="typeFilter"
        label="Product type"
        clearable
        placeholder="Any type"
        :options="productTypeOptions"
        @update:model-value="reload"
      />
      <AppSelect
        v-model="publishedFilter"
        label="Status"
        :options="publishedOptions"
        @update:model-value="reload"
      />
      <AppSelect
        v-model="featuredFilter"
        label="Featured"
        :options="featuredOptions"
        @update:model-value="reload"
      />
      <!-- Category filter -->
      <AppSelect
        v-model="categoryFilter"
        label="Category"
        clearable
        placeholder="Any category"
        :options="categoryOptions"
        @update:model-value="reload"
      />

      <!-- Brand / Manufacturer filter -->
      <AppSelect
        v-model="manufacturerFilter"
        label="Brand"
        clearable
        placeholder="Any brand"
        :options="manufacturerOptions"
        @update:model-value="reload"
      />

      <!-- Stock status filter -->
      <AppSelect
        v-model="stockStatusFilter"
        label="Stock status"
        :options="stockStatusOptions"
        @update:model-value="reload"
      />

      <!-- Price range filters (Min / Max) -->
      <div class="row q-col-gutter-sm">
        <div class="col-6">
          <AppFieldLabel label="Min Price" />
          <q-input
            v-model.number="minPriceFilter"
            type="number"
            dense
            outlined
            clearable
            debounce="400"
           
            @update:model-value="reload"
          />
        </div>
        <div class="col-6">
          <AppFieldLabel label="Max Price" />
          <q-input
            v-model.number="maxPriceFilter"
            type="number"
            dense
            outlined
            clearable
            debounce="400"
            
            @update:model-value="reload"
          />
        </div>
      </div>
      
    </AppFilterDrawer>

    <!-- Bulk selection bar: shown while products are ticked (the header checkbox ticks the current page). -->
    <q-banner v-if="canWrite && selected.length" dense class="bg-blue-1 text-blue-10 rounded-borders q-mb-md">
      <div class="row items-center q-gutter-x-sm">
        <span class="text-weight-medium">{{ selected.length }} product{{ selected.length === 1 ? '' : 's' }} selected.</span>
        <q-btn flat dense no-caps color="grey-8" label="Clear selection" :disable="!!bulkBusy" @click="selected = []" />
        <q-space />
        <q-btn
          outline no-caps color="positive" icon="o_check_circle" label="Mark Active"
          :loading="bulkBusy === 'active'" :disable="!!bulkBusy" @click="onBulkPublished(true)"
        >
          <q-tooltip>Publish — shown on the storefront</q-tooltip>
        </q-btn>
        <q-btn
          outline no-caps color="grey-8" icon="o_unpublished" label="Mark Inactive"
          :loading="bulkBusy === 'inactive'" :disable="!!bulkBusy" @click="onBulkPublished(false)"
        >
          <q-tooltip>Unpublish — hidden from the storefront (Draft)</q-tooltip>
        </q-btn>
        <q-btn
          unelevated no-caps color="negative" icon="o_delete" :label="`Delete ${selected.length}`"
          :loading="bulkBusy === 'delete'" :disable="!!bulkBusy" @click="onBulkDelete"
        />
      </div>
    </q-banner>

    <AppDataTable
      v-model:selected="selected"
      page-key="catalog-products"
      row-key="id"
      title="All products"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      :selectable="canWrite"
      show-actions
      @request="onRequest"
      @refresh="reload"
    >
      <template #body-cell-image="cell">
        <q-td :props="cell">
          <q-avatar rounded size="36px" class="bg-grey-2">
            <img v-if="cell.row.imageUrl" :src="$media(cell.row.imageUrl)" :alt="cell.row.name" class="image-fit-contain" />
            <q-icon v-else name="o_image" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>

      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="onManage(cell.row)">{{ cell.row.name }}</a>
          <q-badge v-if="cell.row.channelEbay" color="indigo-7" label="eBay" class="q-ml-xs"><q-tooltip>Listed on eBay</q-tooltip></q-badge>
        </q-td>
      </template>


      <template #body-cell-price="cell">
        <q-td :props="cell">{{ formatPrice(cell.row.price) }}</q-td>
      </template>

      <template #body-cell-isPublished="cell">
        <q-td :props="cell">
          <q-badge
            :color="cell.row.isPublished ? 'positive' : 'grey'"
            :label="cell.row.isPublished ? 'Published' : 'Draft'"
          />
        </q-td>
      </template>


      <template #actions="{ row }">
        <q-btn v-if="canWrite" flat round dense icon="o_content_copy" color="primary" :loading="copyingId === row.id" @click="onCopy(row)">
          <q-tooltip>Copy — creates an unpublished duplicate</q-tooltip>
        </q-btn>
        <q-btn
          flat
          round
          dense
          icon="o_visibility"
          color="primary"
          type="a"
          :href="storePreviewUrl(row)"
          target="_blank"
          rel="noopener"
          @click.stop
        >
          <q-tooltip>Preview in store (new tab)</q-tooltip>
        </q-btn>
        <q-btn flat round dense icon="o_tune" @click="onManage(row)">
          <q-tooltip>Manage</q-tooltip>
        </q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)">
          <q-tooltip>Delete</q-tooltip>
        </q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/*
 * Products list page (WO-15; standardized; PHP-parity image + Images/Options count columns + Copy action). AppListHeader toolbar (search + type + published filters)
 * + AppDataTable (server pagination, card title + refresh). Create and edit both use the full-page
 * product create/detail page (`catalog-product-new` / `catalog-product-detail`) — no drawer.
 */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getApiErrorMessage } from 'services/api'
// import { productApi, productTypeOptions } from 'modules/catalog/api'
import { catalogSettingsApi } from 'modules/tools/api'
import { usePermissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { confirmation } from 'dialogs/confirmation'
import { productApi, productTypeOptions, categoryApi, manufacturerApi } from 'modules/catalog/api'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))

const columns = [
  { name: 'image', label: 'Image', field: 'imageUrl', align: 'left', style: 'width: 56px' },
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'sku', label: 'SKU', field: 'sku', align: 'left', sortable: true },
  { name: 'price', label: 'Price', field: 'price', align: 'right', sortable: true },
  { name: 'stockQuantity', label: 'Qty in stock', field: 'stockQuantity', align: 'right' },
  // PHP-parity counter.
  { name: 'imageCount', label: 'Images', field: 'imageCount', align: 'center' },
  { name: 'isPublished', label: 'Published', field: 'isPublished', align: 'center', sortable: true }
]

const publishedOptions = [
  { label: 'All', value: null },
  { label: 'Published', value: true },
  { label: 'Draft', value: false }
]

const featuredOptions = [
  { label: 'All', value: null },
  { label: 'Featured', value: true },
  { label: 'Not featured', value: false }
]

// Options for stock status filter dropdown
const stockStatusOptions = [
  { label: 'All', value: null },
  { label: 'In stock', value: 'in_stock' },
  { label: 'Out of stock', value: 'out_of_stock' },
  { label: 'Low stock', value: 'low_stock' }
]

// Dynamic options loaded from API
const categoryOptions = ref([])
const manufacturerOptions = ref([])

const rows = ref([])
const loading = ref(false)
const search = ref('')
const typeFilter = ref(null)
const publishedFilter = ref(null)
const featuredFilter = ref(null)

// New advanced filter states
const categoryFilter = ref(null)
const manufacturerFilter = ref(null)
const stockStatusFilter = ref(null)
const minPriceFilter = ref(null)
const maxPriceFilter = ref(null)

const filtersOpen = ref(false)
const copyingId = ref(null)
const pagination = ref({ page: 1, rowsPerPage: 10, rowsNumber: 0 })
// Ticked rows (kept across pages) and the bulk action in flight: 'active' | 'inactive' | 'delete' | null.
const selected = ref([])
const bulkBusy = ref(null)

// Count of active advanced filters (drives the "Advanced" button badge).
const activeFilterCount = computed(() =>
  (typeFilter.value ? 1 : 0) + (publishedFilter.value !== null ? 1 : 0) + (featuredFilter.value !== null ? 1 : 0)+
  (categoryFilter.value ? 1 : 0) +
  (manufacturerFilter.value ? 1 : 0) +
  (stockStatusFilter.value ? 1 : 0) +
  (minPriceFilter.value !== null && minPriceFilter.value !== '' ? 1 : 0) +
  (maxPriceFilter.value !== null && maxPriceFilter.value !== '' ? 1 : 0)
)

function clearFilters () {
  typeFilter.value = null
  publishedFilter.value = null
  featuredFilter.value = null
  categoryFilter.value = null
  manufacturerFilter.value = null
  stockStatusFilter.value = null
  minPriceFilter.value = null
  maxPriceFilter.value = null
  reload()
}

function formatPrice (value) {
  if (value === null || value === undefined) return '—'
  return Number(value).toFixed(2)
}

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await productApi.list({
      page: p.page,
      pageSize: p.rowsPerPage,
      search: search.value || undefined,
      type: typeFilter.value || undefined,
      isPublished: publishedFilter.value === null ? undefined : publishedFilter.value,
      isFeatured: featuredFilter.value === null ? undefined : featuredFilter.value,

      // New advanced filter query parameters
      categoryId: categoryFilter.value || undefined,
      manufacturerId: manufacturerFilter.value || undefined,
      stockStatus: stockStatusFilter.value || undefined,
      minPrice: minPriceFilter.value !== null && minPriceFilter.value !== '' ? minPriceFilter.value : undefined,
      maxPrice: maxPriceFilter.value !== null && maxPriceFilter.value !== '' ? maxPriceFilter.value : undefined,

      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    const items = Array.isArray(result) ? result : result?.items || []
    const total = Array.isArray(result) ? result.length : result?.totalCount ?? items.length
    rows.value = items
    pagination.value = { ...p, rowsNumber: total }
  } catch (err) {
    rows.value = []
    pagination.value = { ...p, rowsNumber: 0 }
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function onRequest (props) {
  fetch(props)
}

// A new search / filter changes what is listed, so it starts a fresh selection.
function reload () {
  selected.value = []
  fetch({ pagination: { ...pagination.value, page: 1 } })
}

function onAdd () {
  router.push({ name: 'catalog-product-new' })
}

function goImportExport () {
  router.push({ name: 'catalog-product-import-export' })
}

function onManage (row) {
  router.push({ name: 'catalog-product-detail', params: { id: row.id } })
}

// Storefront product URL (slug preferred, id fallback) for the "Preview in store" action — opened in a
// new tab so the admin keeps their place in the list.
function storePreviewUrl (row) {
  return router.resolve({ name: 'shop-product', params: { idOrSlug: row.slug || row.id }, query: { preview: '1' } }).href
}

// PHP "Copy": duplicate the product server-side (unpublished, "(Copy)" name, "-COPY" SKU, no stock),
// then open the copy so the merchant can adjust it straight away.
async function onCopy (row) {
  if (copyingId.value) return
  copyingId.value = row.id
  try {
    const copy = await productApi.copy(row.id)
    notify.success('Copied "' + row.name + '" — the copy is unpublished')
    router.push({ name: 'catalog-product-detail', params: { id: copy.id } })
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    copyingId.value = null
  }
}

async function onDelete (row) {
  if (!(await deleteConfirmation(`the product "${row.name}"`))) return
  try {
    await productApi.remove(row.id)
    notify.success('Product deleted')
    reload()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

async function onBulkPublished (isPublished) {
  if (bulkBusy.value || !selected.value.length) return
  const count = selected.value.length
  const what = `${count} product${count === 1 ? '' : 's'}`
  const ok = await confirmation({
    title: isPublished ? 'Mark Active' : 'Mark Inactive',
    message: isPublished
      ? `Publish ${what}? They will be shown on the storefront.`
      : `Unpublish ${what}? They will be hidden from the storefront.`,
    okLabel: isPublished ? 'Mark Active' : 'Mark Inactive'
  })
  if (!ok) return
  bulkBusy.value = isPublished ? 'active' : 'inactive'
  try {
    const result = await productApi.bulkSetPublished(selected.value.map((r) => r.id), isPublished)
    const n = result?.affected ?? 0
    notify.success(n
      ? `${n} product${n === 1 ? '' : 's'} marked ${isPublished ? 'Active' : 'Inactive'}`
      : `The selected products were already ${isPublished ? 'Active' : 'Inactive'}`)
    selected.value = []
    fetch()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    bulkBusy.value = null
  }
}

async function onBulkDelete () {
  if (bulkBusy.value || !selected.value.length) return
  const count = selected.value.length
  if (!(await deleteConfirmation(`${count} selected product${count === 1 ? '' : 's'}`))) return
  bulkBusy.value = 'delete'
  try {
    const result = await productApi.bulkDelete(selected.value.map((r) => r.id))
    const n = result?.affected ?? 0
    notify.success(`${n} product${n === 1 ? '' : 's'} deleted`)
    reload()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    bulkBusy.value = null
  }
}

// Load categories and manufacturers for filter dropdowns
async function loadFilterOptions () {
  try {
    const [cats, mfrs] = await Promise.all([
      categoryApi.list({ page: 1, pageSize: 200 }),
      manufacturerApi.list({ page: 1, pageSize: 200 })
    ])
    const catItems = Array.isArray(cats) ? cats : cats?.items || []
    const mfrItems = Array.isArray(mfrs) ? mfrs : mfrs?.items || []

    categoryOptions.value = catItems.map((c) => ({ label: c.name, value: c.id }))
    manufacturerOptions.value = mfrItems.map((m) => ({ label: m.name, value: m.id }))
  } catch {
    // Keep dropdowns empty if lookup fails so the product list still loads
  }
}

onMounted(async () => {
  loadFilterOptions()
  try {
    const s = await catalogSettingsApi.productList()
    if (s?.defaultSort && s.defaultSort !== 'stock') {
      pagination.value = { ...pagination.value, sortBy: s.defaultSort, descending: s.defaultSortDir === 'desc' }
    }
  } catch { /* defaults stay */ }
  fetch()
})

// Catalog Config "Default Listing Sort" sets the grid's starting order (stock sort is not supported server-side).
// onMounted(async () => {
//   try {
//     const s = await catalogSettingsApi.productList()
//     if (s?.defaultSort && s.defaultSort !== 'stock') {
//       pagination.value = { ...pagination.value, sortBy: s.defaultSort, descending: s.defaultSortDir === 'desc' }
//     }
//   } catch { /* defaults stay */ }
//   fetch()
// })
</script>
