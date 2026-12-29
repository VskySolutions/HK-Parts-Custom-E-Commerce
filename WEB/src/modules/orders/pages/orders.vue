<template>
  <q-page class="app-page">
    <AppListHeader
      title="Orders"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Orders' }]"
    >
      <template #actions>
        <q-input
          v-model="search"
          dense
          outlined
          debounce="400"
          placeholder="Search by order # or customer"
          class="q-mr-sm"
          style="min-width: 280px"
          @update:model-value="reload"
        >
          <template #prepend><q-icon name="o_search" /></template>
          <template v-if="search" #append>
            <q-icon name="o_close" class="cursor-pointer" @click="search = ''; reload()" />
          </template>
        </q-input>
        <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" @click="filtersOpen = true">
          <q-badge v-if="activeFilterCount" color="red" floating>{{ activeFilterCount }}</q-badge>
        </q-btn>
      </template>
    </AppListHeader>

    <AppFilterDrawer v-model="filtersOpen" title="Filter orders" :clear-disabled="activeFilterCount === 0" @clear="clearFilters">
      <AppSelect
        v-model="statusFilter"
        label="Status"
        clearable
        placeholder="Any status"
        :options="statusOptions"
        @update:model-value="reload"
      />
      <AppSelect
        v-model="customerTypeFilter"
        label="Customer type"
        class="q-mt-md"
        :options="customerTypeOptions"
        @update:model-value="reload"
      />
      <!-- PHP order list "Customer Group" filter: the group recorded on the order when it was placed. -->
      <AppSelect
        v-model="groupFilter"
        label="Customer group"
        class="q-mt-md"
        clearable
        placeholder="Any group"
        :options="groupOptions"
        @update:model-value="reload"
      />
      <AppSelect
        v-model="fflFilter"
        label="FFL requirement"
        class="q-mt-md"
        clearable
        placeholder="Any"
        :options="fflOptions"
        @update:model-value="reload"
      />
      <AppFieldLabel label="Order From" />
      <q-input
        v-model="dateFrom"
       
        type="date"
        dense
        outlined
        clearable
        class="q-mt-md"
        @update:model-value="reload"
      />

      <AppFieldLabel label="Order To" />
      <q-input
        v-model="dateTo"
       
        type="date"
        dense
        outlined
        clearable
        class="q-mt-md"
        @update:model-value="reload"
      />
    </AppFilterDrawer>

    <AppDataTable
      page-key="admin-orders"
      row-key="id"
      title="All orders"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="reload"
    >
      <template #body-cell-orderNumber="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="openOrder(cell.row)">{{ cell.row.orderNumber }}</a>
          <q-badge v-if="cell.row.cancelRequested" color="orange-8" label="Cancel requested" class="q-ml-xs">
            <q-tooltip>The customer asked to cancel this order</q-tooltip>
          </q-badge>
          <q-badge v-if="cell.row.isGuest" color="grey-7" outline label="Guest" class="q-ml-xs">
            <q-tooltip>Placed without an account (guest checkout)</q-tooltip>
          </q-badge>
          <q-badge v-if="cell.row.ebayOrderId" color="indigo-7" label="eBay" class="q-ml-xs">
            <q-tooltip>eBay Order Number: {{ cell.row.ebayOrderId }}</q-tooltip>
          </q-badge>
        </q-td>
      </template>
      <template #body-cell-ffl="cell">
        <q-td :props="cell">
          <span v-if="cell.row.hasFflItems" class="text-negative text-weight-medium">FFL Required</span>
        </q-td>
      </template>
      <template #body-cell-status="cell">
        <q-td :props="cell"><q-badge :color="orderStatusColor(cell.row.status)" :label="cell.row.status" /></q-td>
      </template>
      <template #body-cell-totalAmount="cell">
        <q-td :props="cell">{{ formatMoney(cell.row.totalAmount) }}</q-td>
      </template>
      <template #body-cell-placedOnUtc="cell">
        <q-td :props="cell">{{ formatDate(cell.row.placedOnUtc) }}</q-td>
      </template>
      <template #actions="{ row }">
        <q-btn flat round dense icon="o_visibility" @click="openOrder(row)"><q-tooltip>Manage</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/*
 * Admin order list (WO-114). Status filter + paging come from the backend
 * (AdminOrdersController supports status + page only); the quick-search box filters
 * the loaded page client-side by order number / customer as a convenience.
 */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { useStoreMode } from 'composables/useStoreMode'
import { orderApi, orderStatusColor, formatMoney, formatDate } from 'modules/orders/api'
import { customerGroupApi } from 'modules/customer-groups/api'

const router = useRouter()
const notify = useNotify()

const columns = [
  { name: 'orderNumber', label: 'Order #', field: 'orderNumber', align: 'left', sortable: true },
  { name: 'contactName', label: 'Customer', field: 'contactName', align: 'left' },
  { name: 'placedOnUtc', label: 'Date', field: 'placedOnUtc', align: 'left', sortable: true },
  { name: 'customerGroupName', label: 'Group', field: (r) => r.customerGroupName || '—', align: 'left' },
  { name: 'itemCount', label: 'Items', field: 'itemCount', align: 'center' },
  // FFL-90: orders that ship firearms to a licensed dealer.
  { name: 'ffl', label: 'FFL', field: 'hasFflItems', align: 'center' },
  { name: 'totalAmount', label: 'Total', field: 'totalAmount', align: 'right', sortable: true },
  { name: 'status', label: 'Status', field: 'status', align: 'left', sortable: true }
]

const ROUTING_STATUSES = ['PendingRouting', 'Routed', 'Unrouted', 'Accepted', 'Rejected', 'Preparing']
// Single-store mode: the store-routing statuses (Phase-2 multi-store flow) are not offered as filters.
const { multiStore } = useStoreMode()
const statusOptions = computed(() => [
  'Pending', 'Processing', 'Backorder', 'Shipped', 'Delivered', 'Cancelled', 'Refunded', 'ReadyForPickup',
  ...(multiStore.value ? ROUTING_STATUSES : [])
].map((s) => ({ label: s, value: s })))

const rows = ref([])
const loading = ref(false)
const search = ref('')
const statusFilter = ref(null)
// Guest checkout A-20: All / Guest / Registered.
const customerTypeFilter = ref('All')
const customerTypeOptions = [
  { label: 'All customers', value: 'All' },
  { label: 'Guest', value: 'Guest' },
  { label: 'Registered', value: 'Registered' }
]
const groupFilter = ref(null)
const groupOptions = ref([])
const activeFilterCount = computed(() => (statusFilter.value ? 1 : 0) + (customerTypeFilter.value !== 'All' ? 1 : 0) + (groupFilter.value ? 1 : 0)
+(fflFilter.value !== null && fflFilter.value !== undefined ? 1 : 0) +(dateFrom.value ? 1 : 0) + (dateTo.value ? 1 : 0))
const filtersOpen = ref(false)
const pagination = ref({ page: 1, rowsPerPage: 20, rowsNumber: 0 })

const fflFilter = ref(null)
const fflOptions = [
  { label: 'FFL required', value: true },
  { label: 'Non-FFL', value: false }
]
const dateFrom = ref('')
const dateTo = ref('')

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await orderApi.list({
      page: p.page,
      pageSize: p.rowsPerPage,
      status: statusFilter.value || undefined,
      customerType: customerTypeFilter.value !== 'All' ? customerTypeFilter.value : undefined,
      customerGroupId: groupFilter.value || undefined,
      search: search.value || undefined,
      hasFflItems: fflFilter.value !== null ? fflFilter.value : undefined,
  dateFrom: dateFrom.value || undefined,
  dateTo: dateTo.value || undefined,
      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    rows.value = Array.isArray(result?.items) ? result.items : []
    pagination.value = { ...p, rowsNumber: result?.totalCount ?? rows.value.length }
  } catch (err) {
    rows.value = []
    pagination.value = { ...p, rowsNumber: 0 }
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function onRequest (props) { fetch(props) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }
function clearFilters () { statusFilter.value = null; customerTypeFilter.value = 'All'; groupFilter.value = null; fflFilter.value = null; dateFrom.value = ''; dateTo.value = ''; reload() }

async function loadGroups () {
  try {
    const result = await customerGroupApi.list({ page: 1, pageSize: 200 })
    const items = Array.isArray(result) ? result : result?.items || []
    groupOptions.value = items.map((g) => ({ label: g.isDefault ? `${g.name} (default)` : g.name, value: g.id }))
  } catch {
    groupOptions.value = []
  }
}
function openOrder (row) { router.push({ name: 'admin-order-detail', params: { id: row.id } }) }

onMounted(() => {
  fetch()
  loadGroups()
})
</script>
