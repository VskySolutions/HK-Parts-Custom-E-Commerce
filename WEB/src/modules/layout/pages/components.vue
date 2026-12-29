<template>
  <q-page class="app-page">
    <AppListHeader
      title="Manage Components"
      subtitle="Content types listed under Layout (Media, Features, Testimonials …). Choose each one's fields; the arrows set the menu order."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'Manage Components' }]"
      :show-add="canWrite"
      add-label="New component"
      @add="router.push({ name: 'layout-component-new' })"
    />

    <AppDataTable
      page-key="layout-components"
      row-key="id"
      title="Components"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="reload"
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <q-icon :name="cell.row.menuIcon || 'o_widgets'" size="18px" class="q-mr-sm text-grey-7" />
          <a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a>
          <div v-if="cell.row.parentName" class="text-caption text-grey-6">Sub-component of {{ cell.row.parentName }}</div>
        </q-td>
      </template>
      <template #body-cell-alias="cell">
        <q-td :props="cell"><code>{{ cell.row.alias }}</code></q-td>
      </template>
      <template #body-cell-fields="cell">
        <q-td :props="cell" class="text-caption" style="max-width: 360px; white-space: normal">
          {{ cell.row.fields.filter((f) => f.enabled).map((f) => f.label).join(', ') || '—' }}
        </q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <template v-if="canWrite">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row) === 0" @click="move(row, -1)" />
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row) === rows.length - 1" @click="move(row, 1)" />
        </template>
        <q-btn v-if="!row.parentId" flat round dense icon="o_list" @click="router.push({ name: 'layout-entries', params: { alias: row.alias } })"><q-tooltip>Entries</q-tooltip></q-btn>
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Fields & settings</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → Manage Components (PHP /echo/components). Changes refresh the Layout menu. */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { componentApi } from 'modules/layout/api'
import { useLayoutMenuStore } from 'modules/layout/menu'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const menu = useLayoutMenuStore()
const canWrite = computed(() => has('Cms.Write'))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'alias', label: 'Alias', field: 'alias', align: 'left', sortable: true },
  { name: 'fields', label: 'Fields', field: 'fields', align: 'left' },
  { name: 'entryCount', label: 'Entries', field: 'entryCount', align: 'right' },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center' }
]

const rows = ref([])
const loading = ref(false)
const search = ref('')
const pagination = ref({ page: 1, rowsPerPage: 10, rowsNumber: 0 })

// async function load () {
//   loading.value = true
//   try { 
//     rows.value = await componentApi.list()
//    } catch (err) 
//    { 
//     notify.error(getApiErrorMessage(err)) 
//   } finally { loading.value = false }
// }

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await componentApi.list({
      page: p.page,
      pageSize: p.rowsPerPage,
      search: search.value || undefined,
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

function onRequest (props) { fetch(props) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }

function indexOf (row) { return rows.value.findIndex((r) => r.id === row.id) }

async function move (row, direction) {
  const next = moveInArray(rows.value, indexOf(row), direction)
  if (next === rows.value) return
  rows.value = next
  try {
    await componentApi.reorder(next.map((r) => r.id))
    menu.refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); reload() }
}

function open (row) { router.push({ name: 'layout-component-detail', params: { id: row.id } }) }

async function onDelete (row) {
  const extra = row.entryCount ? ` and its ${row.entryCount} entr${row.entryCount === 1 ? 'y' : 'ies'}` : ''
  if (!(await deleteConfirmation(`the component "${row.name}"${extra}`))) return
  try {
    await componentApi.remove(row.id)
    notify.success('Component deleted')
    menu.refresh()
    reload()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
