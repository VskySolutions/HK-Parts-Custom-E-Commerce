<template>
  <q-page class="app-page">
    <AppListHeader
      title="Blocks"
      subtitle="Reusable content snippets the storefront pulls in by alias."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'Blocks' }]"
      :show-add="canWrite"
      add-label="New block"
      @add="router.push({ name: 'layout-block-new' })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search name or alias" style="min-width: 240px" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="layout-blocks"
      row-key="id"
      title="All blocks"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="refresh"
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a>
        </q-td>
      </template>
      <template #body-cell-alias="cell">
        <q-td :props="cell"><code>{{ cell.row.alias }}</code></q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #body-cell-updatedOnUtc="cell">
        <q-td :props="cell">{{ formatDay(cell.row.updatedOnUtc) }}</q-td>
      </template>
      <template #actions="{ row }">
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → Blocks list (PHP /echo/blocks). */
import { computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { blockApi, formatDay } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'alias', label: 'Alias', field: 'alias', align: 'left', sortable: true },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true },
  { name: 'updatedOnUtc', label: 'Updated', field: 'updatedOnUtc', align: 'left', sortable: true }
]

const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } = useLayoutList((p) => blockApi.list(p))

function open (row) { router.push({ name: 'layout-block-detail', params: { id: row.id } }) }

async function onDelete (row) {
  if (!(await deleteConfirmation(`the block "${row.name}"`))) return
  try {
    await blockApi.remove(row.id)
    notify.success('Block deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
