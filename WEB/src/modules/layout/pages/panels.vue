<template>
  <q-page class="app-page">
    <AppListHeader
      title="Marketing Panels"
      subtitle="Scheduled promo panels with link, images, video and a downloadable file. Use the arrows to set the order."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'Marketing Panels' }]"
      :show-add="canWrite"
      add-label="New panel"
      @add="router.push({ name: 'layout-panel-new' })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search panels" style="min-width: 240px" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="layout-panels"
      row-key="id"
      title="All panels"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="refresh"
    >
      <template #body-cell-image="cell">
        <q-td :props="cell">
          <q-avatar rounded size="44px" color="grey-2">
            <img v-if="cell.row.imageUrl" :src="$media(cell.row.imageUrl)" :alt="cell.row.imageAlt || cell.row.name">
            <q-icon v-else name="o_image" size="20px" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a>
          <div v-if="cell.row.url" class="text-caption text-grey-6 ellipsis" style="max-width: 260px">{{ cell.row.url }}</div>
        </q-td>
      </template>
      <template #body-cell-window="cell">
        <q-td :props="cell">{{ windowText(cell.row.activeAtUtc, cell.row.expireAtUtc) }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row, rowIndex }">
        <template v-if="canWrite && !search">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row, rowIndex) === 0" @click="move(row, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row, rowIndex) === rows.length - 1" @click="move(row, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
        </template>
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → Marketing Panels list (PHP /echo/marketing-panels). Reorder applies to the visible page. */
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { panelApi, windowText } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))

const columns = [
  { name: 'image', label: 'Image', field: 'imageUrl', align: 'left' },
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'window', label: 'Active window', field: 'activeAtUtc', align: 'left', sortable: false },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true },
  { name: 'displayOrder', label: 'Order', field: 'displayOrder', align: 'right', sortable: true }
]

const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } = useLayoutList((p) => panelApi.list(p))

function indexOf (row) { return rows.value.findIndex((r) => r.id === row.id) }

async function move (row, direction) {
  const next = moveInArray(rows.value, indexOf(row), direction)
  if (next === rows.value) return
  // Keep each row's absolute slot so reordering one page doesn't disturb the others.
  const base = (pagination.value.page - 1) * pagination.value.rowsPerPage
  rows.value = next
  try {
    const all = (await panelApi.list({ page: 1, pageSize: 0 }))
    const ids = (Array.isArray(all) ? all : all?.items || []).map((r) => r.id).filter((id) => !next.some((n) => n.id === id))
    ids.splice(base, 0, ...next.map((r) => r.id))
    await panelApi.reorder(ids)
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); refresh() }
}

function open (row) { router.push({ name: 'layout-panel-detail', params: { id: row.id } }) }

async function onDelete (row) {
  if (!(await deleteConfirmation(`the panel "${row.name}"`))) return
  try {
    await panelApi.remove(row.id)
    notify.success('Panel deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
