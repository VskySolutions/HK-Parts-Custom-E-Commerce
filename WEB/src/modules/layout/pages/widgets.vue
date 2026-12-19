<template>
  <q-page class="app-page">
    <AppListHeader
      title="Widgets"
      subtitle="Page sections that show a component's entries with a storefront template. Pick a page to order the widgets on it."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: 'Widgets' }]"
      :show-add="canWrite"
      add-label="New widget"
      @add="router.push({ name: 'layout-widget-new' })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search widgets" style="min-width: 220px" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
        <PageSelect v-model="pageFilter" label="Filter / sort by page" style="min-width: 240px; transform: translateY(10px);" @update:model-value="reload" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="layout-widgets"
      row-key="id"
      :title="pageFilter ? 'Widgets on this page (in page order)' : 'All widgets'"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="refresh"
    >
      <!-- PHP listing: the widget image as a thumbnail -->
      <template #body-cell-image="cell">
        <q-td :props="cell">
          <q-img v-if="cell.row.imageUrl" :src="$media(cell.row.imageUrl)" :alt="cell.row.imageAlt || cell.row.name" width="90px" height="60px" fit="cover" class="rounded-borders cursor-pointer" @click="open(cell.row)" />
        </q-td>
      </template>
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a>
          <div v-if="cell.row.title" class="text-caption text-grey-6">{{ cell.row.title }}</div>
        </q-td>
      </template>
      <template #body-cell-componentName="cell">
        <q-td :props="cell">{{ cell.row.componentName || '—' }}</q-td>
      </template>
      <template #body-cell-template="cell">
        <q-td :props="cell"><code v-if="cell.row.template">{{ cell.row.template }}</code></q-td>
      </template>
      <template #body-cell-pages="cell">
        <q-td :props="cell">{{ cell.row.pages.map((p) => p.pageTitle).join(', ') || '—' }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <template v-if="canWrite && !search">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row) === 0" @click="move(row, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row) === rows.length - 1" @click="move(row, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
        </template>
        <q-btn flat round dense icon="o_edit" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>
  </q-page>
</template>

<script setup>
/* Layout → Widgets list (PHP /echo/widgets, with the ?page filter and sort-entries per page). */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { widgetApi, pageItems } from 'modules/layout/api'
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

const columns = [
  { name: 'image', label: 'Image', field: 'imageUrl', align: 'left', style: 'width: 110px' },
  { name: 'name', label: 'Name', field: 'name', align: 'left' },
  { name: 'componentName', label: 'Component', field: 'componentName', align: 'left' },
  { name: 'template', label: 'Template', field: 'template', align: 'left' },
  { name: 'pages', label: 'Pages', field: 'pages', align: 'left' },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center' }
]

const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } =
  useLayoutList((p) => widgetApi.list({ ...p, pageId: pageFilter.value || undefined }))

function indexOf (row) { return rows.value.findIndex((r) => r.id === row.id) }

async function move (row, direction) {
  const next = moveInArray(rows.value, indexOf(row), direction)
  if (next === rows.value) return
  const base = (pagination.value.page - 1) * pagination.value.rowsPerPage
  rows.value = next
  try {
    const { items } = pageItems(await widgetApi.list({ page: 1, pageSize: 0, pageId: pageFilter.value || undefined }))
    const ids = items.map((r) => r.id).filter((id) => !next.some((n) => n.id === id))
    ids.splice(base, 0, ...next.map((r) => r.id))
    await widgetApi.reorder(ids, pageFilter.value || null)
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); refresh() }
}

function open (row) { router.push({ name: 'layout-widget-detail', params: { id: row.id } }) }

async function onDelete (row) {
  if (!(await deleteConfirmation(`the widget "${row.name}"`))) return
  try {
    await widgetApi.remove(row.id)
    notify.success('Widget deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(() => fetch())
</script>
