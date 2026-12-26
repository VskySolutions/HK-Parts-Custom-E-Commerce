<template>
  <q-page class="app-page">
    <AppListHeader
      title="Pages"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'CMS' }, { label: 'Pages' }]"
      :show-add="canWrite && !sorting"
      add-label="Add new page"
      @add="onAdd"
    >
      <template #actions>
        <template v-if="!sorting">
          <q-input
            v-model="search"
            dense
            outlined
            debounce="300"
            placeholder="Search pages"
            style="min-width: 220px"
          >
            <template #prepend><q-icon name="o_search" /></template>
            <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''" /></template>
          </q-input>
          <q-btn outline color="primary" no-caps icon="o_tune" label="Advanced" class="q-ml-sm" @click="filtersOpen = true">
            <q-badge v-if="activeFilterCount" color="red" floating>{{ activeFilterCount }}</q-badge>
          </q-btn>
          <q-btn outline color="primary" no-caps icon="o_list_alt" label="Page attributes" class="q-ml-sm" :to="{ name: 'cms-page-attributes' }" />
          <q-btn v-if="canWrite" outline color="primary" no-caps icon="o_swap_vert" label="Sort" class="q-ml-sm" :disable="filtered" @click="startSort">
            <q-tooltip v-if="filtered">Clear the search and filters to sort</q-tooltip>
          </q-btn>
        </template>
        <template v-else>
          <q-btn flat no-caps color="negative" icon="o_block" label="Cancel" :disable="savingSort" @click="cancelSort" />
          <q-btn unelevated no-caps color="positive" icon="o_check" label="Save sort" class="q-ml-sm" :loading="savingSort" @click="saveSort" />
        </template>
      </template>
    </AppListHeader>

    <AppFilterDrawer v-model="filtersOpen" title="Filter pages" @clear="clearFilters">
      <AppSelect v-model="statusFilter" label="Status" :options="statusFilterOptions" />
      <AppSelect v-model="groupFilter" label="Page group" :options="groupFilterOptions" />
    </AppFilterDrawer>

    <q-banner v-if="sorting" dense class="bg-blue-1 text-grey-9 rounded-borders q-mb-md">
      <template #avatar><q-icon name="o_info" color="primary" /></template>
      Move pages up or down among the pages that share their parent, then save.
    </q-banner>

    <AppDataTable
      page-key="cms-pages-tree"
      row-key="id"
      :title="filtered ? 'Matching pages' : 'All pages'"
      :rows="visibleRows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      no-data-label="No pages yet."
      @request="onRequest"
      @refresh="load"
    >
      <template #body-cell-title="cell">
        <q-td :props="cell">
          <div class="row items-center no-wrap" :style="{ paddingLeft: (filtered ? 0 : cell.row.depth * 22) + 'px' }">
            <q-icon v-if="cell.row.depth && !filtered" name="o_subdirectory_arrow_right" size="16px" class="text-grey-5 q-mr-xs" />
            <a class="text-primary cursor-pointer text-weight-medium" @click="onManage(cell.row)">{{ cell.row.title || '(untitled)' }}</a>
            <q-badge v-if="cell.row.isSystemPage" color="blue-grey" outline class="q-ml-sm" label="System" />
            <q-icon v-if="!cell.row.canEdit" name="o_lock" size="16px" color="grey-6" class="q-ml-xs"><q-tooltip>Locked — only SuperAdmin can edit</q-tooltip></q-icon>
          </div>
          <div v-if="filtered && cell.row.parentTitle" class="text-caption text-grey-6">Under {{ cell.row.parentTitle }}</div>
        </q-td>
      </template>

      <template #body-cell-slug="cell">
        <q-td :props="cell"><span class="text-grey-8">/{{ cell.row.slug }}</span></q-td>
      </template>

      <template #body-cell-template="cell">
        <q-td :props="cell"><span class="text-grey-8">{{ cell.row.template }}</span></q-td>
      </template>

      <template #body-cell-status="cell">
        <q-td :props="cell">
          <q-badge :color="statusColor(cell.row.status)" :label="statusLabel(cell.row.status)" />
          <q-badge v-if="cell.row.status === 'Published' && !cell.row.isLive" color="orange" outline class="q-ml-xs" :label="windowLabel(cell.row)" />
        </q-td>
      </template>

      <template #body-cell-shownIn="cell">
        <q-td :props="cell">
          <span v-if="cell.row.showInTopBar || cell.row.showInFooter || cell.row.displayInSitemap" class="row inline items-center q-gutter-xs">
            <q-badge v-if="cell.row.showInTopBar" color="indigo" outline label="Navigation" />
            <q-badge v-if="cell.row.showInFooter" color="teal" outline label="Footer" />
            <q-badge v-if="cell.row.displayInSitemap" color="grey-7" outline label="Sitemap" />
          </span>
          <span v-else class="text-grey-6">—</span>
        </q-td>
      </template>

      <template #body-cell-draftCount="cell">
        <q-td :props="cell">
          <a v-if="cell.row.draftCount" class="text-primary cursor-pointer" @click="onManage(cell.row, 'drafts')">{{ cell.row.draftCount }}</a>
          <span v-else class="text-grey-5">—</span>
        </q-td>
      </template>

      <template #actions="{ row }">
        <template v-if="sorting">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="!canMove(row, -1)" @click="move(row, -1)" />
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="!canMove(row, 1)" @click="move(row, 1)" />
        </template>
        <template v-else>
          <q-btn flat round dense icon="o_tune" @click="onManage(row)"><q-tooltip>Edit</q-tooltip></q-btn>
          <q-btn v-if="canWrite" flat round dense icon="o_content_copy" @click="openDuplicate(row)"><q-tooltip>Duplicate</q-tooltip></q-btn>
          <q-btn v-if="canWrite && canDeleteRow(row)" flat round dense icon="o_delete" color="negative" @click="onDelete(row)">
            <q-tooltip>Delete</q-tooltip>
          </q-btn>
          <q-btn v-else-if="canWrite" flat round dense icon="o_lock" color="grey-5">
            <q-tooltip>{{ row.isSystemPage ? "System pages are protected and can't be deleted" : 'Locked — only SuperAdmin can delete this page' }}</q-tooltip>
          </q-btn>
        </template>
      </template>
    </AppDataTable>

    <DuplicatePageDialog v-model="dupOpen" :source="dupSource" :pages="pages" @duplicated="onDuplicated" />
  </q-page>
</template>

<script setup>
/*
 * CMS → Pages (PHP echo/pages): the page tree — sub-pages indented under their parent, in sort order, with status
 * (and a scheduled / expired badge when outside the active window), navigation flags, draft count, and Edit /
 * Duplicate / Delete. "Sort" (PHP save_sort/content_pages) moves pages among their siblings. Search and filters
 * switch to a flat list. Every page is loaded at once (sites have a few dozen pages).
 */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { cmsPageApi, cmsPageGroupApi, statusFilterOptions, statusColor } from '../api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { useAuthStore } from 'stores/auth'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import DuplicatePageDialog from '../components/DuplicatePageDialog.vue'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const auth = useAuthStore()
const canWrite = computed(() => has('Cms.Write'))
const isSuper = computed(() => auth.roles.includes('SuperAdmin'))

const columns = [
  { name: 'title', label: 'Name', field: 'title', align: 'left', sortable: true },
  { name: 'slug', label: 'Page URL', field: 'slug', align: 'left', sortable: true },
  { name: 'template', label: 'Template', field: 'template', align: 'left', sortable: true },
  { name: 'status', label: 'Status', field: 'status', align: 'center', sortable: true },
  { name: 'shownIn', label: 'Shows in', field: 'showInTopBar', align: 'center' },
  { name: 'draftCount', label: 'Drafts', field: 'draftCount', align: 'center' }
]

const pages = ref([])
const loading = ref(false)
const search = ref('')
const pagination = ref({ page: 1, rowsPerPage: 10, rowsNumber: 0 })
const statusFilter = ref(null)
const groupFilter = ref(null)
const filtersOpen = ref(false)

const groups = ref([])
const groupFilterOptions = computed(() => [
  { label: 'All groups', value: null },
  ...groups.value.map((g) => ({ label: g.name, value: g.id }))
])
const activeFilterCount = computed(() => (statusFilter.value !== null ? 1 : 0) + (groupFilter.value !== null ? 1 : 0))
const filtered = computed(() => !!search.value || activeFilterCount.value > 0)
function clearFilters () { statusFilter.value = null; groupFilter.value = null }

function statusLabel (s) { return s === 'Published' ? 'Active' : s === 'Draft' ? 'Inactive' : s }
function windowLabel (row) {
  const now = Date.now()
  if (row.activeAtUtc && new Date(row.activeAtUtc + (row.activeAtUtc.endsWith('Z') ? '' : 'Z')).getTime() > now) return 'Scheduled'
  return 'Expired'
}
function canDeleteRow (row) { return !row.isSystemPage && (row.canDelete || isSuper.value) }

// ---- tree ----
const order = ref({}) // parentKey → [ids] while sorting
const keyOf = (parentId) => parentId || 'root'
function siblingsOf (parentId) {
  const key = keyOf(parentId)
  if (order.value[key]) return order.value[key].map((id) => pages.value.find((p) => p.id === id)).filter(Boolean)
  return pages.value.filter((p) => (p.parentId || null) === (parentId || null))
    .sort((a, b) => a.displayOrder - b.displayOrder || a.title.localeCompare(b.title))
}
const treeRows = computed(() => {
  const ids = new Set(pages.value.map((p) => p.id))
  const out = []
  const walk = (parentId, depth, seen) => {
    for (const p of siblingsOf(parentId)) {
      if (seen.has(p.id)) continue
      out.push({ ...p, depth })
      walk(p.id, depth + 1, new Set([...seen, p.id]))
    }
  }
  walk(null, 0, new Set())
  // Pages whose parent is gone (deleted) still show, at the top level.
  for (const p of pages.value) if (p.parentId && !ids.has(p.parentId) && !out.some((r) => r.id === p.id)) out.push({ ...p, depth: 0 })
  return out
})
const visibleRows = computed(() => {
  if (!filtered.value) return treeRows.value
  const term = search.value.trim().toLowerCase()
  return pages.value.filter((p) =>
    (!term || p.title.toLowerCase().includes(term) || p.slug.toLowerCase().includes(term)) &&
    (!statusFilter.value || p.status === statusFilter.value) &&
    (!groupFilter.value || p.pageGroupId === groupFilter.value))
})

// ---- sort ----
const sorting = ref(false)
const savingSort = ref(false)
function startSort () { order.value = {}; sorting.value = true }
function cancelSort () { order.value = {}; sorting.value = false }
function canMove (row, dir) {
  const sibs = siblingsOf(row.parentId)
  const i = sibs.findIndex((p) => p.id === row.id)
  return i + dir >= 0 && i + dir < sibs.length
}
function move (row, dir) {
  const ids = siblingsOf(row.parentId).map((p) => p.id)
  const i = ids.indexOf(row.id)
  ;[ids[i], ids[i + dir]] = [ids[i + dir], ids[i]]
  order.value = { ...order.value, [keyOf(row.parentId)]: ids }
}
async function saveSort () {
  savingSort.value = true
  try {
    for (const [key, ids] of Object.entries(order.value)) await cmsPageApi.reorder(key === 'root' ? null : key, ids)
    notify.success('Sort saved')
    sorting.value = false
    order.value = {}
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally { savingSort.value = false }
}

// ---- data ----
async function loadGroups () {
  try {
    const result = await cmsPageGroupApi.list()
    groups.value = Array.isArray(result) ? result : result?.items || result?.data || []
  } catch { groups.value = [] }
}

async function load (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await cmsPageApi.list({    page: p.page,
      pageSize: p.rowsPerPage,
      search: search.value || undefined,
      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    // pages.value = Array.isArray(result) ? result : result?.items || []

    const items = Array.isArray(result) ? result : result?.items || []
    const total = Array.isArray(result) ? result.length : result?.totalCount ?? items.length
    pages.value = items
    pagination.value = { ...p, rowsNumber: total }
  } catch (err) {
    pages.value = []
    notify.error(getApiErrorMessage(err))
  } finally { loading.value = false }
}

function onAdd () { router.push({ name: 'cms-page-new' }) }
function onManage (row, tab) { router.push({ name: 'cms-page-detail', params: { id: row.id }, query: tab ? { tab } : {} }) }

async function onDelete (row) {
  const kids = pages.value.filter((p) => p.parentId === row.id).length
  const what = `the page "${row.title || 'untitled'}"` + (kids ? ` (its ${kids} sub-page${kids > 1 ? 's move' : ' moves'} up a level)` : '')
  if (!(await deleteConfirmation(what))) return
  try {
    await cmsPageApi.remove(row.id)
    notify.success('Page deleted')
    load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- duplicate ----
const dupOpen = ref(false)
const dupSource = ref(null)
function openDuplicate (row) { dupSource.value = row; dupOpen.value = true }
function onDuplicated (page) { router.push({ name: 'cms-page-detail', params: { id: page.id } }) }

function onRequest (props) { load(props) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }

onMounted(() => {
  loadGroups()
  load()
})
</script>
