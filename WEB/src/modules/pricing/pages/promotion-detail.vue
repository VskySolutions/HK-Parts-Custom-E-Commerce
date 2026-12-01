<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="title"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Promotions', to: { name: 'admin-promotions', query: { tab: 'promotions' } } },
        { label: title }
      ]"
      :status="!isCreate && loaded ? (loaded.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="loaded?.isActive ? 'positive' : 'grey'"
      show-back
      @back="goBack"
    />

    <q-inner-loading :showing="loading" color="primary" />

    <q-banner v-if="!loading && !isCreate && !loaded" class="bg-grey-2 rounded-borders">Coupon not found.</q-banner>

    <q-form v-if="isCreate || loaded" class="q-gutter-y-md" @submit.prevent="save">
      <!-- ============ COUPON INFORMATION ============ -->
      <q-card flat bordered class="app-section">
        <q-card-section class="text-subtitle1 text-weight-medium">Coupon Information</q-card-section>
        <q-separator />
        <q-card-section class="q-gutter-y-xs">
          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-4">
              <AppTextField v-model="form.name" label="Name" required maxlength="150" :v="v$.name" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppTextField v-model="form.couponCode" label="Coupon Code" required maxlength="64" :v="v$.couponCode" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppSelect v-model="form.isActive" label="Status" :options="statusOptions" emit-value map-options :disable="!canWrite" />
            </div>
          </div>

          <AppTextField v-model="form.description" label="Description" type="textarea" autogrow :disable="!canWrite" />

          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-4">
              <AppTextField v-model="form.startDate" label="Start Date" type="datetime-local" stack-label :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppTextField v-model="form.endDate" label="End Date" type="datetime-local" stack-label :v="v$.endDate" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppSelect v-model="form.freeShipping" label="Coupon Activates Free Shipping?" :options="yesNoOptions" emit-value map-options :disable="!canWrite" />
            </div>
          </div>

          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-4">
              <AppTextField v-model.number="form.usesPerCoupon" label="Uses Per Coupon (Global)" type="number" min="1" step="1" hint="Blank = unlimited" :v="v$.usesPerCoupon" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppTextField v-model.number="form.usesPerCustomer" label="Uses Per Customer" type="number" min="1" step="1" hint="Blank = unlimited" :v="v$.usesPerCustomer" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppSelect v-model="form.applyToShipping" label="Apply Discount to Shipping Cost?" :options="yesNoOptions" emit-value map-options :disable="!canWrite" />
            </div>
          </div>

          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-4">
              <AppSelect v-model="form.discountType" label="Discount Type" :options="discountTypes" emit-value map-options :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-4">
              <AppTextField v-model.number="form.discountAmount" label="Discount Amount" type="number" min="0" step="0.01" :v="v$.discountAmount" :disable="!canWrite">
                <template v-if="form.discountType === 'FixedAmount'" #prepend><span class="text-grey-7">$</span></template>
                <template v-else #append><span class="text-grey-7">%</span></template>
              </AppTextField>
            </div>
            <div class="col-12 col-md-4">
              <AppTextField v-model.number="form.minimumAmount" label="Minimum Amount" type="number" min="0" step="0.01" :v="v$.minimumAmount" :disable="!canWrite">
                <template #prepend><span class="text-grey-7">$</span></template>
              </AppTextField>
            </div>
          </div>
        </q-card-section>
      </q-card>

      <!-- ============ COUPON CONDITIONS ============ -->
      <q-card flat bordered class="app-section">
        <q-card-section class="text-subtitle1 text-weight-medium">Coupon Conditions</q-card-section>
        <q-separator />
        <q-card-section class="q-gutter-y-md">
          <div class="text-caption text-grey-7">
            Leave Categories, Brands and Products empty to allow every item. When several are set, an item must match all of them.
          </div>
          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-6">
              <AppSelect
                v-model="form.customerGroupIds"
                label="Allowed For Selected Customer Groups"
                required
                multiple
                use-chips
                emit-value
                map-options
                option-value="id"
                option-label="name"
                :options="groupOptions"
                :v="v$.customerGroupIds"
                :disable="!canWrite"
              />
              <AppSelect
                v-model="form.manufacturerIds"
                class="q-mt-md"
                label="Allowed For Selected Brands"
                multiple
                use-chips
                emit-value
                map-options
                use-input
                input-debounce="0"
                option-value="id"
                option-label="name"
                :options="brandFiltered"
                :disable="!canWrite"
                @filter="filterBrands"
              />
            </div>
            <div class="col-12 col-md-6">
              <AppFieldLabel label="Allowed For Selected Categories" />
              <q-input v-model="treeFilter" dense outlined placeholder="Filter categories" class="q-mb-sm" clearable>
                <template #prepend><q-icon name="o_search" /></template>
              </q-input>
              <div class="tree-box rounded-borders">
                <q-tree
                  v-model:ticked="form.categoryIds"
                  v-model:expanded="expanded"
                  :nodes="categoryTree"
                  node-key="id"
                  label-key="name"
                  children-key="children"
                  tick-strategy="strict"
                  :filter="treeFilter || ''"
                  :disable="!canWrite"
                  dense
                  no-nodes-label="No categories"
                  no-results-label="No matching categories"
                />
              </div>
              <div class="text-caption text-grey-7 q-mt-xs">{{ form.categoryIds.length }} selected</div>
            </div>
          </div>
        </q-card-section>

        <q-separator />
        <q-card-section class="q-gutter-y-sm">
          <AppFieldLabel label="Products" />
          <q-select
            v-if="canWrite"
            v-model="productPick"
            dense
            outlined
            use-input
            hide-selected
            fill-input
            input-debounce="300"
            label="Search products by name or SKU"
            :options="productOptions"
            option-value="id"
            :option-label="(p) => (p.sku ? `${p.sku} — ${p.name}` : p.name)"
            :loading="productSearching"
            @filter="searchProducts"
            @update:model-value="addProduct"
          >
            <template #prepend><q-icon name="o_search" /></template>
            <template #no-option><q-item><q-item-section class="text-grey">No products found</q-item-section></q-item></template>
          </q-select>
          <q-table
            flat
            bordered
            dense
            :rows="form.products"
            :columns="productColumns"
            row-key="id"
            :rows-per-page-options="[0]"
            hide-pagination
            no-data-label="No products selected — the coupon applies to every product that passes the other conditions"
          >
            <template #body-cell-remove="cell">
              <q-td :props="cell" class="text-right">
                <q-btn v-if="canWrite" flat round dense icon="o_close" color="negative" @click="removeProduct(cell.row.id)"><q-tooltip>Remove</q-tooltip></q-btn>
              </q-td>
            </template>
          </q-table>
        </q-card-section>
      </q-card>

      <div class="row items-center q-gutter-sm">
        <div v-if="!isCreate && loaded" class="text-caption text-grey-7">Used {{ loaded.totalUses }} time(s)</div>
        <q-space />
        <q-btn flat no-caps label="Cancel" @click="goBack" />
        <q-btn v-if="canWrite" unelevated no-caps color="primary" icon="o_check" label="Save Coupon" type="submit" :loading="saving" />
      </div>
    </q-form>
  </q-page>
</template>

<script setup>
/*
 * Promotions → Coupon create / edit, laid out like the PHP coupon form (Coupon Information + Coupon Conditions,
 * product picker with a search box and a SKU/Name grid). Dates are entered in local time and sent as UTC.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import useVuelidate from '@vuelidate/core'
import { required, maxLength, helpers } from 'validators'
import { getApiErrorMessage } from 'services/api'
import { promotionApi, RETAIL_GROUP_ID } from 'modules/pricing/api'
import { usePermissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import AppDetailHeader from 'components/common/AppDetailHeader.vue'
import AppFieldLabel from 'components/common/AppFieldLabel.vue'

const route = useRoute()
const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))

const isCreate = computed(() => !route.params.id)
const title = computed(() => (isCreate.value ? 'New coupon' : (loaded.value?.name || 'Coupon')))

const statusOptions = [{ label: 'Active', value: true }, { label: 'Inactive', value: false }]
const yesNoOptions = [{ label: 'No', value: false }, { label: 'Yes', value: true }]
const discountTypes = [{ label: 'Percent', value: 'Percentage' }, { label: 'Dollar', value: 'FixedAmount' }]

const empty = () => ({
  name: '',
  couponCode: '',
  isActive: true,
  description: '',
  startDate: '',
  endDate: '',
  freeShipping: false,
  usesPerCoupon: null,
  usesPerCustomer: null,
  applyToShipping: false,
  discountType: 'Percentage',
  discountAmount: null,
  minimumAmount: null,
  customerGroupIds: [RETAIL_GROUP_ID],
  categoryIds: [],
  manufacturerIds: [],
  products: []
})

const form = reactive(empty())
const loaded = ref(null)
const loading = ref(false)
const saving = ref(false)

const groupOptions = ref([])
const brandOptions = ref([])
const brandFiltered = ref([])
const categoryTree = ref([])
const expanded = ref([])
const treeFilter = ref('')

const productPick = ref(null)
const productOptions = ref([])
const productSearching = ref(false)

// ---- validation -------------------------------------------------------------------------------------
const $externalResults = reactive({})
const blankOr = (fn) => (value) => value === null || value === '' || fn(Number(value))
const rules = {
  name: { required: helpers.withMessage('Name is required', required), maxLength: maxLength(150) },
  couponCode: { required: helpers.withMessage('Coupon code is required', required), maxLength: maxLength(64) },
  endDate: {
    afterStart: helpers.withMessage('End date must be on or after the start date',
      (value) => !value || !form.startDate || value >= form.startDate)
  },
  discountAmount: {
    numeric: helpers.withMessage('Must be 0 or more', blankOr((n) => n >= 0)),
    percentMax: helpers.withMessage('A percent discount cannot exceed 100',
      (value) => form.discountType !== 'Percentage' || value === null || value === '' || Number(value) <= 100)
  },
  minimumAmount: { numeric: helpers.withMessage('Must be 0 or more', blankOr((n) => n >= 0)) },
  usesPerCoupon: { whole: helpers.withMessage('Must be a whole number of 1 or more', blankOr((n) => Number.isInteger(n) && n >= 1)) },
  usesPerCustomer: { whole: helpers.withMessage('Must be a whole number of 1 or more', blankOr((n) => Number.isInteger(n) && n >= 1)) },
  customerGroupIds: {
    atLeastOne: helpers.withMessage('Select at least one customer group', (value) => Array.isArray(value) && value.length > 0)
  }
}
const v$ = useVuelidate(rules, form, { $externalResults })

function applyServerErrors (err) {
  const errors = err?.response?.data?.errors
  if (!errors || typeof errors !== 'object') return false
  let mapped = false
  for (const [key, messages] of Object.entries(errors)) {
    let field = key.charAt(0).toLowerCase() + key.slice(1)
    if (field === 'endDateUtc') field = 'endDate'
    if (field in rules) {
      $externalResults[field] = Array.isArray(messages) ? messages : [String(messages)]
      mapped = true
    }
  }
  return mapped
}

// ---- dates: <input type="datetime-local"> (local) <-> UTC ISO ---------------------------------------
const pad = (n) => String(n).padStart(2, '0')
function toLocalInput (iso) {
  if (!iso) return ''
  const d = new Date(iso)
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
const toUtc = (local) => (local ? new Date(local).toISOString() : null)
const numOrNull = (v) => (v === null || v === '' || v === undefined ? null : Number(v))

function payload () {
  return {
    name: (form.name || '').trim(),
    couponCode: (form.couponCode || '').trim(),
    isActive: form.isActive,
    description: form.description || null,
    startDateUtc: toUtc(form.startDate),
    endDateUtc: toUtc(form.endDate),
    freeShipping: form.freeShipping,
    usesPerCoupon: numOrNull(form.usesPerCoupon),
    usesPerCustomer: numOrNull(form.usesPerCustomer),
    applyToShipping: form.applyToShipping,
    discountType: form.discountType,
    discountAmount: numOrNull(form.discountAmount) ?? 0,
    minimumAmount: numOrNull(form.minimumAmount),
    customerGroupIds: [...form.customerGroupIds],
    categoryIds: [...form.categoryIds],
    manufacturerIds: [...form.manufacturerIds],
    productIds: form.products.map((p) => p.id)
  }
}

// ---- load -------------------------------------------------------------------------------------------
function collectIds (nodes, out = []) {
  for (const n of nodes || []) {
    out.push(n.id)
    collectIds(n.children, out)
  }
  return out
}

function fill (dto) {
  loaded.value = dto
  Object.assign(form, {
    name: dto.name,
    couponCode: dto.couponCode,
    isActive: dto.isActive,
    description: dto.description || '',
    startDate: toLocalInput(dto.startDateUtc),
    endDate: toLocalInput(dto.endDateUtc),
    freeShipping: dto.freeShipping,
    usesPerCoupon: dto.usesPerCoupon,
    usesPerCustomer: dto.usesPerCustomer,
    applyToShipping: dto.applyToShipping,
    discountType: dto.discountType,
    discountAmount: dto.discountAmount,
    minimumAmount: dto.minimumAmount,
    customerGroupIds: dto.customerGroupIds || [],
    categoryIds: dto.categoryIds || [],
    manufacturerIds: dto.manufacturerIds || [],
    products: dto.products || []
  })
}

async function load () {
  loading.value = true
  try {
    const [groups, brands, tree, dto] = await Promise.all([
      promotionApi.customerGroups(),
      promotionApi.brands(),
      promotionApi.categoryTree(),
      isCreate.value ? Promise.resolve(null) : promotionApi.get(route.params.id)
    ])
    groupOptions.value = groups || []
    brandOptions.value = brands || []
    brandFiltered.value = brandOptions.value
    categoryTree.value = tree || []
    expanded.value = collectIds(categoryTree.value)
    if (dto) fill(dto)
    v$.value.$reset()
  } catch (err) {
    loaded.value = null
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

// ---- brands / products ------------------------------------------------------------------------------
function filterBrands (val, update) {
  update(() => {
    const needle = (val || '').toLowerCase()
    brandFiltered.value = needle ? brandOptions.value.filter((b) => b.name.toLowerCase().includes(needle)) : brandOptions.value
  })
}

async function searchProducts (val, update, abort) {
  if (!val || val.length < 2) {
    update(() => { productOptions.value = [] })
    return
  }
  productSearching.value = true
  try {
    const result = await promotionApi.searchProducts(val)
    const chosen = new Set(form.products.map((p) => p.id))
    update(() => {
      productOptions.value = (result?.items || [])
        .filter((p) => !chosen.has(p.id))
        .map((p) => ({ id: p.id, sku: p.sku, name: p.name }))
    })
  } catch (err) {
    abort()
    notify.error(getApiErrorMessage(err))
  } finally {
    productSearching.value = false
  }
}

function addProduct (p) {
  if (p && !form.products.some((x) => x.id === p.id)) form.products.push({ id: p.id, sku: p.sku, name: p.name })
  productPick.value = null
}
function removeProduct (id) {
  form.products = form.products.filter((p) => p.id !== id)
}

const productColumns = [
  { name: 'sku', label: 'SKU', field: 'sku', align: 'left', format: (v) => v || '—' },
  { name: 'name', label: 'Name', field: 'name', align: 'left' },
  { name: 'remove', label: '', field: 'id', align: 'right' }
]

// ---- save -------------------------------------------------------------------------------------------
async function save () {
  v$.value.$clearExternalResults()
  if (!(await v$.value.$validate())) return

  saving.value = true
  try {
    if (isCreate.value) {
      await promotionApi.create(payload())
      notify.success('Coupon created successfully')
    } else {
      await promotionApi.update(route.params.id, payload())
      notify.success('Coupon updated successfully')
    }
    goBack()
  } catch (err) {
    if (err?.response?.status === 400 && applyServerErrors(err)) notify.error('Please correct the highlighted fields.')
    else notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

function goBack () { router.push({ name: 'admin-promotions', query: { tab: 'promotions' } }) }

onMounted(load)
</script>

<style scoped lang="scss">
.tree-box {
  border: 1px solid rgba(0, 0, 0, 0.12);
  max-height: 320px;
  overflow: auto;
  padding: 4px 8px;
}
.text-mono {
  font-family: monospace;
}
</style>
