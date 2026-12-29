<template>
  <q-page class="app-page">
    <AppListHeader
      title="CTAs"
      subtitle="Call-to-action boxes placed on CMS pages. Pick a page to set the order they show in on that page."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'CTAs' }]"
      :show-add="canWrite"
      add-label="New CTA"
      @add="router.push({ name: 'layout-cta-new' })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search CTAs" style="min-width: 220px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
        <PageSelect v-model="pageFilter" label="Sort by page" style="min-width: 220px" class="q-mr-sm transformY-10" @update:model-value="reload" />
        <AppSelect v-model="locationFilter" label="Location" :options="locationFilterOptions" style="min-width: 160px" @update:model-value="reload" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="layout-ctas"
      row-key="id"
      :title="pageFilter ? 'CTAs on this page (in page order)' : 'All CTAs'"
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
          <div v-if="cell.row.title" class="text-caption text-grey-6">{{ cell.row.title }}</div>
        </q-td>
      </template>
      <template #body-cell-location="cell">
        <q-td :props="cell"><q-badge v-if="cell.row.location" color="indigo" outline :label="optionLabel(ctaLocationOptions, cell.row.location)" /></q-td>
      </template>
      <template #body-cell-pages="cell">
        <q-td :props="cell">
          <span v-if="!cell.row.pages.length" class="text-grey-5">—</span>
          <span v-else>{{ cell.row.pages.slice(0, 3).map((p) => p.title).join(', ') }}<span v-if="cell.row.pages.length > 3" class="text-grey-6"> +{{ cell.row.pages.length - 3 }}</span></span>
        </q-td>
      </template>
      <template #body-cell-window="cell">
        <q-td :props="cell">{{ windowText(cell.row.activeAtUtc, cell.row.expireAtUtc) }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <template v-if="canWrite && !search && !locationFilter && !pagination.sortBy">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row) === 0" @click="move(row, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row) === rows.length - 1" @click="move(row, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
        </template>
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → CTAs list (PHP /echo/ctas + ctas/sort/{page}). */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { ctaApi, ctaLocationOptions, optionLabel, windowText, pageItems } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))

const pageFilter = ref(null)
const locationFilter = ref(null)
const locationFilterOptions = [{ label: 'All locations', value: null }, ...ctaLocationOptions]

// const columns = [
//   { name: 'name', label: 'Name', field: 'name', align: 'left' , sortable: true},
//   { name: 'location', label: 'Location', field: 'location', align: 'left' , sortable: true},
//   { name: 'pages', label: 'Pages', field: 'pages', align: 'left', sortable: true },
//   { name: 'window', label: 'Active window', field: 'activeAtUtc', align: 'left' , sortable: true},
//   { name: 'isActive', label: 'Status', field: 'isActive', align: 'center' , sortable: true}
// ]

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'location', label: 'Location', field: 'location', align: 'left', sortable: true },
  { name: 'pages', label: 'Pages', field: 'pages', align: 'left' },
  { name: 'activeAtUtc', label: 'Active window', field: 'activeAtUtc', align: 'left', sortable: true },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true }
]

const listParams = () => ({ pageId: pageFilter.value || undefined, location: locationFilter.value || undefined })
const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } =
  useLayoutList((p) => ctaApi.list({ ...p, ...listParams(),
    page: p.page,
    pageSize: p.rowsPerPage,
    sortBy: p.sortBy || undefined,
    sortDescending: p.sortDescending ?? p.descending ?? false
   }))

function indexOf (row) { return rows.value.findIndex((r) => r.id === row.id) }

async function move (row, direction) {
  const next = moveInArray(rows.value, indexOf(row), direction)
  if (next === rows.value) return
  const base = (pagination.value.page - 1) * pagination.value.rowsPerPage
  rows.value = next
  try {
    // Rebuild the full order (this filter scope) with the visible page's new order spliced in.
    const { items } = pageItems(await ctaApi.list({ page: 1, pageSize: 0, ...listParams() }))
    const ids = items.map((r) => r.id).filter((id) => !next.some((n) => n.id === id))
    ids.splice(base, 0, ...next.map((r) => r.id))
    await ctaApi.reorder(ids, pageFilter.value || null)
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); refresh() }
}

function open (row) { router.push({ name: 'layout-cta-detail', params: { id: row.id } }) }

async function onDelete (row) {
  if (!(await deleteConfirmation(`the CTA "${row.name}"`))) return
  try {
    await ctaApi.remove(row.id)
    notify.success('CTA deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
