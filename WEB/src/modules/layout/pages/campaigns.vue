<template>
  <q-page class="app-page">
    <AppListHeader
      title="Overlay Manager"
      subtitle="Popup campaigns: when, where and to whom their overlays show."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'Overlay Manager' }]"
      :show-add="canWrite"
      add-label="New campaign"
      @add="router.push({ name: 'layout-campaign-new' })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search campaigns" style="min-width: 220px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
        <AppSelect v-model="typeFilter" label="Type" :options="typeFilterOptions" style="min-width: 170px" @update:model-value="reload" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="layout-campaigns"
      row-key="id"
      title="Campaigns"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="refresh"
    >
      <template #body-cell-name="cell">
        <q-td :props="cell"><a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a></q-td>
      </template>
      <template #body-cell-type="cell">
        <q-td :props="cell"><q-badge color="indigo" outline :label="optionLabel(campaignTypeOptions, cell.row.type)" /></q-td>
      </template>
      <template #body-cell-targeting="cell">
        <q-td :props="cell">{{ optionLabel(targetingOptions, cell.row.targeting) }}</q-td>
      </template>
      <template #body-cell-window="cell">
        <q-td :props="cell">{{ windowText(cell.row.activeAtUtc, cell.row.expireAtUtc) }}</q-td>
      </template>
      <template #body-cell-stats="cell">
        <q-td :props="cell">{{ cell.row.views }} / {{ cell.row.conversions }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → Overlay Manager campaigns (PHP /echo/overlays/campaigns). */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { campaignApi, campaignTypeOptions, targetingOptions, optionLabel, windowText } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))
const typeFilter = ref(null)
const typeFilterOptions = [{ label: 'All types', value: null }, ...campaignTypeOptions]

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'type', label: 'Type', field: 'type', align: 'left', sortable: true },
  { name: 'targeting', label: 'Shown', field: 'targeting', align: 'left', sortable: true },
  { name: 'window', label: 'Active window', field: 'activeAtUtc', align: 'left', sortable: true },
  { name: 'overlayCount', label: 'Overlays', field: 'overlayCount', align: 'right', sortable: true },
  { name: 'stats', label: 'Views / conversions', field: 'views', align: 'right', sortable: true },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true }
]

const { rows, loading, search, sortBy, pagination, fetch, onRequest, reload, refresh } =
  useLayoutList((p) => campaignApi.list({ ...p, type: typeFilter.value || undefined }))

function open (row) { router.push({ name: 'layout-campaign-detail', params: { id: row.id } }) }

async function onDelete (row) {
  if (!(await deleteConfirmation(`the campaign "${row.name}" and its overlays`))) return
  try {
    await campaignApi.remove(row.id)
    notify.success('Campaign deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
