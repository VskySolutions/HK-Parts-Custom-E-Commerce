<template>
  <div class="product-group-prices">
    <div class="row items-center q-mb-xs">
      <AppFieldLabel label="Group pricing">
        <template #hint>The price a customer group pays for this product (PHP "Group Pricing").</template>
      </AppFieldLabel>
      <q-space />
      <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="Add group price" :disable="!groups.length" @click="addRow" />
    </div>

    <q-inner-loading :showing="loading" />
    <div v-if="!loading && !rows.length" class="text-grey-6 text-caption q-mb-sm">
      No group prices — every customer group pays the normal price (or its group discount).
    </div>

    <div v-for="(row, i) in rows" :key="row.key" class="row q-col-gutter-sm items-start q-mb-xs no-wrap">
      <div class="col">
        <q-select
          v-model="row.customerGroupId"
          dense outlined emit-value map-options
          label="Group"
          :options="groupOptions"
          :disable="!canWrite"
          :error="!!rowError(row)"
          :error-message="rowError(row)"
          @update:model-value="dirty = true"
        />
      </div>
      <div v-if="variantOptions.length" class="col">
        <q-select
          v-model="row.productVariantId"
          dense outlined emit-value map-options
          label="Variant"
          :options="variantOptions"
          :disable="!canWrite"
          @update:model-value="dirty = true"
        />
      </div>
      <div class="col">
        <q-input
          v-model.number="row.price"
          dense outlined type="number" step="0.01" min="0"
          label="Group price"
          :disable="!canWrite"
          @update:model-value="dirty = true"
        />
      </div>
      <div class="col-auto">
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="removeRow(i)" />
      </div>
    </div>

    <div v-for="name in notFixedGroups" :key="name" class="text-caption text-orange-9 q-mb-xs">
      <q-icon name="o_warning" class="q-mr-xs" />"{{ name }}" uses a different pricing rule, so these prices are kept but
      not charged until its pricing rule is set to "Fixed group prices" (Customers → Customer groups).
    </div>

    <div v-if="canWrite && (dirty || rows.length)" class="row justify-end q-gutter-sm q-mt-xs">
      <q-btn flat no-caps label="Undo changes" :disable="!dirty || saving" @click="load" />
      <q-btn unelevated no-caps color="primary" icon="o_check" label="Save group prices" :loading="saving" :disable="!dirty || hasErrors" @click="save" />
    </div>
  </div>
</template>

<script setup>
/*
 * Product editor → Pricing → Group pricing (PHP product pricing tab, ecomm_product_price_group): one fixed price
 * per customer group, optionally per variant. Saved as a whole via PUT /api/admin/products/{id}/group-prices.
 * Prices only apply to groups whose pricing rule is "Fixed group price"; others are flagged.
 */
import { ref, computed, watch, onMounted } from 'vue'
import { api, unwrap, getApiErrorMessage } from 'services/api'
import { customerGroupApi } from 'modules/customer-groups/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  productId: { type: String, required: true },
  /** The product's variants ({ id, sku }) — enables per-variant group prices. */
  variants: { type: Array, default: () => [] },
  canWrite: { type: Boolean, default: false }
})

const notify = useNotify()
const groups = ref([])
const rows = ref([])
const loading = ref(false)
const saving = ref(false)
const dirty = ref(false)
let nextKey = 0

const base = () => `/api/admin/products/${props.productId}/group-prices`

const groupOptions = computed(() => groups.value.map((g) => ({ label: g.isDefault ? `${g.name} (default)` : g.name, value: g.id })))
const variantOptions = computed(() => props.variants.length
  ? [{ label: 'All variants', value: null }, ...props.variants.map((v) => ({ label: v.sku || v.name || v.id, value: v.id }))]
  : [])

const notFixedGroups = computed(() => {
  const ids = new Set(rows.value.map((r) => r.customerGroupId).filter(Boolean))
  return groups.value.filter((g) => ids.has(g.id) && g.pricingRuleType !== 'FixedGroupPrice').map((g) => g.name)
})

function rowError (row) {
  if (!row.customerGroupId) return 'Pick a group'
  const same = rows.value.filter((r) => r.customerGroupId === row.customerGroupId && (r.productVariantId || null) === (row.productVariantId || null))
  return same.length > 1 ? 'Already has a price' : ''
}
const hasErrors = computed(() => rows.value.some((r) => rowError(r) || r.price === '' || r.price == null || Number(r.price) < 0))

function toRow (r) {
  return { key: nextKey++, customerGroupId: r.customerGroupId, productVariantId: r.productVariantId || null, price: r.price }
}

async function load () {
  loading.value = true
  try {
    rows.value = (await api.get(base()).then(unwrap) || []).map(toRow)
    dirty.value = false
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function loadGroups () {
  try {
    const result = await customerGroupApi.list({ page: 1, pageSize: 200 })
    groups.value = Array.isArray(result) ? result : result?.items || []
  } catch {
    groups.value = []
  }
}

function addRow () {
  const used = new Set(rows.value.filter((r) => !r.productVariantId).map((r) => r.customerGroupId))
  const free = groups.value.find((g) => !used.has(g.id))
  rows.value.push(toRow({ customerGroupId: free?.id || null, productVariantId: null, price: null }))
  dirty.value = true
}

function removeRow (i) {
  rows.value.splice(i, 1)
  dirty.value = true
}

async function save () {
  saving.value = true
  try {
    const prices = rows.value.map((r) => ({ customerGroupId: r.customerGroupId, productVariantId: r.productVariantId || null, price: Number(r.price) }))
    rows.value = (await api.put(base(), { productId: props.productId, prices }).then(unwrap) || []).map(toRow)
    dirty.value = false
    notify.success('Group prices saved')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

watch(() => props.productId, (id) => { if (id) load() })
onMounted(() => {
  loadGroups()
  if (props.productId) load()
})
</script>
