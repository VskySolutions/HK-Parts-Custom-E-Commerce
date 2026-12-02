<template>
  <q-page class="app-page">
    <AppListHeader
      title="Manage Cache"
      subtitle="Clear cached data so the next request reads it fresh from the database or provider."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Tools' }, { label: 'Manage Cache' }]"
    >
      <template #actions>
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_cleaning_services" label="Clear all caches" :loading="busy === '*'" @click="clear(null)" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="tools-cache"
      row-key="key"
      title="Cache groups"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="{ page: 1, rowsPerPage: 0 }"
      hide-pagination
      show-actions
      @refresh="load"
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <div class="text-weight-medium">{{ cell.row.name }}</div>
          <div class="text-caption text-grey-6" style="white-space: normal">{{ cell.row.description }}</div>
        </q-td>
      </template>
      <template #actions="{ row }">
        <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_delete_sweep" label="Clear" :loading="busy === row.key" @click="clear(row)" />
      </template>
    </AppDataTable>

    <div class="text-caption text-grey-6 q-mt-sm">
      The cache lives in each API server's memory. On a multi-server deployment this clears only the server that handled the request.
    </div>
  </q-page>
</template>

<script setup>
/* Tools → Manage Cache (PHP /echo/ecommcache). */
import { ref, computed, onMounted } from 'vue'
import { systemToolsApi } from 'modules/tools/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Settings.Write'))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left' },
  { name: 'entries', label: 'Cached entries', field: 'entries', align: 'right' }
]
const rows = ref([])
const loading = ref(false)
const busy = ref(null)

async function load () {
  loading.value = true
  try { rows.value = await systemToolsApi.cacheGroups() } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
}

async function clear (row) {
  busy.value = row ? row.key : '*'
  try {
    const res = await systemToolsApi.clearCache(row?.key)
    notify.success(`${row ? row.name : 'All'} cache cleared (${res.removed} entr${res.removed === 1 ? 'y' : 'ies'})`)
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy.value = null
  }
}

onMounted(load)
</script>
