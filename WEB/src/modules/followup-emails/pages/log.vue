<template>
  <q-page class="app-page">
    <AppListHeader
      title="Followup Email Log"
      subtitle="Every followup email sent, newest first. A cart or order gets each rule's email once."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Followup Emails', to: '/followup-emails' }, { label: 'Sent Log' }]"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="300" placeholder="Search email or coupon" style="min-width: 240px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
          <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''; reload()" /></template>
        </q-input>
        <AppSelect v-model="ruleId" label="Rule" :options="ruleOptions" style="min-width: 220px" @update:model-value="reload" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="followup-log"
      row-key="id"
      title="Sent Followup Emails"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      @request="fetch"
      @refresh="reload"
      no-data-label="Nothing sent yet."
    >
      <template #body-cell-sentOnUtc="cell">
        <q-td :props="cell">{{ new Date(cell.row.sentOnUtc).toLocaleString() }}</q-td>
      </template>
      <template #body-cell-type="cell">
        <q-td :props="cell"><q-badge color="indigo" outline :label="ruleTypeLabel(cell.row.type)" /></q-td>
      </template>
      <template #body-cell-orderNumber="cell">
        <q-td :props="cell">
          <router-link v-if="cell.row.orderId && cell.row.orderNumber" class="text-primary" :to="`/orders/${cell.row.orderId}`">
            {{ cell.row.orderNumber }}
          </router-link>
          <span v-else-if="cell.row.cartId" class="text-grey-7">Cart</span>
        </q-td>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Followup Emails → Sent Log (PHP ecomm_followup_log): filter by rule and email / coupon. */
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { followupApi, ruleTypeLabel } from 'modules/followup-emails/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const route = useRoute()
const notify = useNotify()

const columns = [
  { name: 'sentOnUtc', label: 'Sent', field: 'sentOnUtc', align: 'left' },
  { name: 'ruleName', label: 'Rule', field: 'ruleName', align: 'left' },
  { name: 'type', label: 'Type', field: 'type', align: 'center' },
  { name: 'email', label: 'Email', field: 'email', align: 'left' },
  { name: 'orderNumber', label: 'Order', field: 'orderNumber', align: 'left' },
  { name: 'couponCode', label: 'Coupon', field: 'couponCode', align: 'left' }
]

const rows = ref([])
const loading = ref(false)
const search = ref('')
const ruleId = ref(route.query.ruleId || null)
const rules = ref([])
const ruleOptions = computed(() => [{ label: 'All rules', value: null }, ...rules.value.map((r) => ({ label: r.name, value: r.id }))])
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0 })

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await followupApi.logs({
      ruleId: ruleId.value || undefined,
      search: search.value || undefined,
      page: p.page,
      pageSize: p.rowsPerPage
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

function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }

onMounted(async () => {
  fetch()
  try {
    rules.value = (await followupApi.list()) || []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
})
</script>
