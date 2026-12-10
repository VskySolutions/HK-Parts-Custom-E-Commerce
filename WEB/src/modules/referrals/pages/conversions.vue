<template>
  <q-page class="app-page">
    <AppListHeader
      :title="`Conversions - ${report?.programName || ''}`"
      subtitle="Orders placed by visitors who came through this referral URL."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Referral' }, { label: 'Programs', to: '/referral/programs' }, { label: 'Conversions' }]"
      :show-add="false"
    >
      <template #actions>
        <q-btn flat icon="o_arrow_back" label="Back to Referral Programs" class="q-mr-sm" :to="{ name: 'referral-programs' }" />
        <q-btn outline color="primary" icon="o_download" label="CSV" class="q-mr-sm" :loading="exporting === 'csv'" @click="onExport('csv')" />
        <q-btn outline color="primary" icon="o_download" label="Excel" :loading="exporting === 'xlsx'" @click="onExport('xlsx')" />
      </template>
    </AppListHeader>

    <q-card flat bordered class="q-mb-md">
      <q-card-section>
        <div class="text-subtitle2 text-primary q-mb-sm">Report Criteria</div>
        <div class="row q-col-gutter-md items-center">
          <div class="col-12 col-sm-4 col-md-3"><AppDateField v-model="startDate" label="Date Range (From)" /></div>
          <div class="col-12 col-sm-4 col-md-3"><AppDateField v-model="endDate" label="(To)" /></div>
          <div class="col-12 col-sm-4 col-md-3 mt-10"><q-btn unelevated color="primary" icon="o_search" label="Search" :loading="loading" @click="load" /></div>
          <div v-if="report" class="col-12 col-md-3 text-right text-grey-8 mt-10">
            {{ report.orderCount }} order{{ report.orderCount === 1 ? '' : 's' }} · {{ money(report.totalAmount) }}
          </div>
        </div>
      </q-card-section>
    </q-card>

    <AppDataTable
      page-key="referral-conversions"
      row-key="orderId"
      title="Orders"
      :rows="pagedRows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      @request="onRequest"
      @refresh="load"
      no-data-label="No orders in this date range."
    >
      <template #body-cell-orderNumber="cell">
        <q-td :props="cell">
          <router-link class="text-primary text-weight-medium" :to="`/orders/${cell.row.orderId}`">{{ cell.row.orderNumber }}</router-link>
        </q-td>
      </template>
      <template #body-cell-paid="cell">
        <q-td :props="cell" class="text-center">
          <q-chip dense square :color="cell.row.paid ? 'green-1' : 'orange-1'" :text-color="cell.row.paid ? 'positive' : 'orange-9'">
            {{ cell.row.paid ? 'Paid' : 'Unpaid' }}
          </q-chip>
        </q-td>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Referral → Programs → Conversions (PHP /echo/referral-link/conversions/{id}): orders in a date range + CSV/Excel. */
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { referralApi } from 'modules/referrals/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { formatDateTime } from 'src/utils/datetime'

const route = useRoute()
const notify = useNotify()
const id = route.params.id

// PHP default: the first of this month to today.
const pad = (n) => String(n).padStart(2, '0')
const today = new Date()
const startDate = ref(`${today.getFullYear()}-${pad(today.getMonth() + 1)}-01`)
const endDate = ref(`${today.getFullYear()}-${pad(today.getMonth() + 1)}-${pad(today.getDate())}`)

const report = ref(null)
const loading = ref(false)
const exporting = ref(null)

const money = (v) => Number(v || 0).toLocaleString(undefined, { style: 'currency', currency: 'USD' })

const columns = [
  { name: 'orderNumber', label: 'Order #', field: 'orderNumber', align: 'left', sortable: true },
  { name: 'placedOnUtc', label: 'Date', field: 'placedOnUtc', align: 'left', sortable: true, format: (v) => formatDateTime(v) },
  { name: 'billTo', label: 'Bill To', field: 'billTo', align: 'left', sortable: true },
  { name: 'shipTo', label: 'Ship To', field: 'shipTo', align: 'left', sortable: true },
  { name: 'amount', label: 'Amount', field: 'amount', align: 'center', sortable: true, format: (v, row) => Number(v || 0).toLocaleString(undefined, { style: 'currency', currency: row.currencyCode || 'USD' }) },
  { name: 'paid', label: 'Paid', field: 'paid', align: 'center', sortable: true },
  { name: 'status', label: 'Status', field: 'status', align: 'center', sortable: true }
]

// The report is one unpaged list, so AppDataTable (server-mode) is fed a sorted, sliced page of it here.
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0, sortBy: null, descending: false })
const pagedRows = computed(() => {
  const items = [...(report.value?.items || [])]
  const { sortBy, descending, page, rowsPerPage } = pagination.value
  if (sortBy) {
    items.sort((a, b) => {
      const x = a[sortBy]
      const y = b[sortBy]
      const c = typeof x === 'number' && typeof y === 'number' ? x - y : String(x ?? '').localeCompare(String(y ?? ''))
      return descending ? -c : c
    })
  }
  if (!rowsPerPage) return items
  const start = (page - 1) * rowsPerPage
  return items.slice(start, start + rowsPerPage)
})
function onRequest (props) {
  pagination.value = { ...props.pagination, rowsNumber: report.value?.items?.length || 0 }
}

function params () {
  return { startDate: startDate.value || undefined, endDate: endDate.value || undefined }
}

async function load () {
  loading.value = true
  try {
    report.value = await referralApi.conversions(id, params())
    pagination.value = { ...pagination.value, page: 1, rowsNumber: report.value?.items?.length || 0 }
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function onExport (format) {
  exporting.value = format
  try {
    const blob = await referralApi.exportConversions(id, { ...params(), format })
    const type = format === 'xlsx' ? 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' : 'text/csv'
    const url = window.URL.createObjectURL(new Blob([blob], { type }))
    const a = document.createElement('a')
    a.href = url
    a.download = `${(report.value?.programName || 'referral').replace(/[^A-Za-z0-9_-]+/g, '-')}-conversions.${format}`
    document.body.appendChild(a)
    a.click()
    a.remove()
    window.URL.revokeObjectURL(url)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    exporting.value = null
  }
}

onMounted(load)
</script>
