<template>
  <div>
    <AppFilterDrawer v-model="filtersOpen" title="Filter coupons" @clear="clearFilters">
      <AppSelect v-model="activeFilter" label="Status" :options="statusOptions" emit-value map-options @update:model-value="reload" />
    </AppFilterDrawer>

    <AppDataTable page-key="pricing-promotions" row-key="id" title="Coupons" :rows="rows" :columns="columns" :loading="loading" :pagination="pagination" show-actions @request="onRequest" @refresh="reload">
      <template #body-cell-name="cell">
        <q-td :props="cell"><a class="text-primary cursor-pointer text-weight-medium" @click="onEdit(cell.row)">{{ cell.row.name }}</a></q-td>
      </template>
      <template #body-cell-couponCode="cell">
        <q-td :props="cell"><span class="text-mono">{{ cell.row.couponCode || '—' }}</span></q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #body-cell-uses="cell">
        <q-td :props="cell">{{ cell.row.totalUses }}<span v-if="cell.row.usesPerCoupon"> / {{ cell.row.usesPerCoupon }}</span></q-td>
      </template>
      <template #actions="{ row }">
        <q-btn v-if="canWrite" flat round dense icon="o_edit" @click="onEdit(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </div>
</template>

<script setup>
/*
 * Promotions → Coupons list (PHP admin "Coupons", /echo/coupons): ID/Name/Status/Code with edit + delete, searched
 * by name (and code). Toolbar lives in the parent tab page; driven via the `search` prop + exposed onAdd/openFilters.
 */
import { ref, computed, onMounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { getApiErrorMessage } from 'services/api'
import { usePermissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { promotionApi } from 'modules/pricing/api'
import AppDataTable from 'components/common/AppDataTable.vue'

const props = defineProps({ search: { type: String, default: '' } })
const emit = defineEmits(['filter-count'])

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Catalog.Write'))

const dateFmt = (v) => (v ? new Date(v).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' }) : '—')
const discountFmt = (_, r) => (r.discountType === 'Percentage'
  ? `${Number(r.discountAmount)}%`
  : Number(r.discountAmount).toLocaleString(undefined, { style: 'currency', currency: 'USD' }))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'couponCode', label: 'Code', field: 'couponCode', align: 'left' },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true },
  { name: 'discountAmount', label: 'Discount', field: 'discountAmount', align: 'right', sortable: true, format: discountFmt },
  { name: 'startDateUtc', label: 'Start', field: 'startDateUtc', align: 'left', sortable: true, format: dateFmt },
  { name: 'endDateUtc', label: 'End', field: 'endDateUtc', align: 'left', sortable: true, format: dateFmt },
  { name: 'uses', label: 'Uses', field: 'totalUses', align: 'center' }
]
const statusOptions = [
  { label: 'All', value: null },
  { label: 'Active', value: true },
  { label: 'Inactive', value: false }
]

const rows = ref([])
const loading = ref(false)
const activeFilter = ref(null)
const filtersOpen = ref(false)
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0, sortBy: 'name', descending: false })

const activeFilterCount = computed(() => (activeFilter.value !== null ? 1 : 0))
watch(activeFilterCount, (v) => emit('filter-count', v), { immediate: true })
watch(() => props.search, () => reload())

function openFilters () { filtersOpen.value = true }
defineExpose({ onAdd, openFilters })

function clearFilters () {
  activeFilter.value = null
  reload()
}

async function fetch (req) {
  const p = req?.pagination || pagination.value
  loading.value = true
  try {
    const result = await promotionApi.list({
      page: p.page,
      pageSize: p.rowsPerPage,
      search: props.search || undefined,
      isActive: activeFilter.value === null ? undefined : activeFilter.value,
      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    rows.value = result?.items || []
    pagination.value = { ...p, rowsNumber: result?.totalCount ?? rows.value.length }
  } catch (err) {
    rows.value = []
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}
function onRequest (req) { fetch(req) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }
function onAdd () { router.push({ name: 'promotion-new' }) }
function onEdit (row) { router.push({ name: 'promotion-detail', params: { id: row.id } }) }
async function onDelete (row) {
  if (!(await deleteConfirmation(`the coupon "${row.name}"`))) return
  try {
    await promotionApi.remove(row.id)
    notify.success('Coupon deleted successfully')
    reload()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}
onMounted(() => fetch())
</script>
