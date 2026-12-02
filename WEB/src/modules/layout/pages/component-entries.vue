<template>
  <q-page class="app-page">
    <AppListHeader
      :title="component?.name || 'Component'"
      :subtitle="component ? `Entries of the “${component.name}” component. Use the arrows to set their order.` : ''"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }, { label: component?.name || alias }]"
      :show-add="canWrite && !!component"
      :add-label="`New ${singular}`"
      @add="router.push({ name: 'layout-entry-new', params: { alias } })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search" style="min-width: 200px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
        <AppSelect v-if="has('category')" v-model="categoryFilter" label="Category" :options="categoryFilterOptions" style="min-width: 170px" class="q-mr-sm" @update:model-value="reload" />
        <q-btn v-if="has('category')" outline color="primary" no-caps icon="o_category" label="Categories" class="q-mr-sm" @click="categoriesOpen = true" />
        <q-btn v-if="canManage && component" flat color="primary" no-caps icon="o_settings" label="Fields" @click="router.push({ name: 'layout-component-detail', params: { id: component.id } })" />
      </template>
    </AppListHeader>

    <q-banner v-if="notFound" class="bg-grey-2 rounded-borders q-mb-md">No component with alias “{{ alias }}”.</q-banner>

    <AppDataTable
      v-if="component"
      :page-key="`layout-entries-${alias}`"
      row-key="id"
      :title="`All ${component.name.toLowerCase()}`"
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
          <q-avatar rounded size="40px" color="grey-2">
            <img v-if="cell.row.imageUrl" :src="$media(cell.row.imageUrl)" :alt="cell.row.imageAlt || cell.row.name">
            <q-icon v-else name="o_image" size="18px" color="grey-5" />
          </q-avatar>
        </q-td>
      </template>
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="open(cell.row)">{{ cell.row.name }}</a>
          <q-icon v-if="cell.row.isFeatured" name="o_star" color="amber" size="16px" class="q-ml-xs"><q-tooltip>Featured</q-tooltip></q-icon>
          <div v-if="cell.row.subtitle" class="text-caption text-grey-6">{{ cell.row.subtitle }}</div>
        </q-td>
      </template>
      <template #body-cell-links="cell">
        <q-td :props="cell" class="text-caption">
          <div v-if="cell.row.products.length">{{ cell.row.products.length }} product(s)</div>
          <div v-if="cell.row.productCategories.length">{{ cell.row.productCategories.map((c) => c.name).join(', ') }}</div>
          <div v-if="cell.row.pages.length">{{ cell.row.pages.map((p) => p.name).join(', ') }}</div>
        </q-td>
      </template>
      <template #body-cell-date="cell">
        <q-td :props="cell">{{ formatDay(cell.row.date) }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <template v-if="canWrite && !search && !categoryFilter">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row) === 0" @click="move(row, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row) === rows.length - 1" @click="move(row, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
        </template>
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_content_copy" @click="onDuplicate(row)"><q-tooltip>Duplicate</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>

    <!-- Categories manager -->
    <AppDrawer v-model="categoriesOpen" :title="`${component?.name || ''} categories`" :saving="catSaving" storage-key="layout-component-category" @save="saveCategory">
      <q-list separator>
        <q-item v-for="c in categories" :key="c.id">
          <q-item-section>
            <q-item-label>{{ c.name }} <q-badge v-if="!c.isActive" color="grey" label="Inactive" class="q-ml-xs" /></q-item-label>
            <q-item-label caption>{{ c.slug || '—' }} · {{ c.entryCount }} entr{{ c.entryCount === 1 ? 'y' : 'ies' }}</q-item-label>
          </q-item-section>
          <q-item-section v-if="canWrite" side>
            <div class="row no-wrap">
              <q-btn flat round dense icon="o_edit" @click="editCategory(c)" />
              <q-btn flat round dense icon="o_delete" color="negative" @click="deleteCategory(c)" />
            </div>
          </q-item-section>
        </q-item>
        <q-item v-if="!categories.length"><q-item-section class="text-grey-6">No categories yet.</q-item-section></q-item>
      </q-list>
      <template v-if="canWrite">
        <q-separator class="q-my-md" />
        <div class="text-subtitle2 q-mb-sm">{{ catForm.id ? 'Edit category' : 'Add category' }}</div>
        <AppTextField v-model="catForm.name" label="Name" required />
        <AppTextField v-model="catForm.slug" label="Slug" :placeholder="slugify(catForm.name)" />
        <AppTextField v-model="catForm.summary" label="Summary" type="textarea" autogrow />
        <q-toggle v-model="catForm.isActive" label="Active" />
        <div class="row justify-end q-gutter-sm q-mt-sm">
          <q-btn v-if="catForm.id" flat no-caps label="Cancel edit" @click="resetCategory" />
        </div>
      </template>
    </AppDrawer>
  </q-page>
</template>

<script setup>
/*
 * Layout → component entries (PHP /echo/components/{alias}): one generic list for Media, Features,
 * Testimonials, Product Blocks, Category Banners and any other component. Columns follow the
 * component's enabled fields; categories are managed in a side drawer.
 */
import { ref, reactive, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { componentApi, componentEntryApi, componentCategoryApi, formatDay, pageItems } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { slugify } from 'src/utils/slug'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const route = useRoute()
const router = useRouter()
const notify = useNotify()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))
const canManage = computed(() => canWrite.value)

const alias = computed(() => route.params.alias)
const component = ref(null)
const notFound = ref(false)
const categories = ref([])
const categoryFilter = ref(null)
const categoriesOpen = ref(false)

const enabled = computed(() => new Set((component.value?.fields || []).filter((f) => f.enabled).map((f) => f.key)))
function has (key) { return enabled.value.has(key) }
const singular = computed(() => (component.value?.nameLabel || 'entry').toLowerCase())

const columns = computed(() => {
  const cols = []
  if (has('image')) cols.push({ name: 'image', label: 'Image', field: 'imageUrl', align: 'left' })
  cols.push({ name: 'name', label: component.value?.nameLabel || 'Name', field: 'name', align: 'left' })
  if (has('category')) cols.push({ name: 'categoryName', label: 'Category', field: 'categoryName', align: 'left' })
  if (has('date')) cols.push({ name: 'date', label: 'Date', field: 'date', align: 'left' })
  if (has('products') || has('productCategories') || has('pages')) cols.push({ name: 'links', label: 'Linked to', field: 'id', align: 'left' })
  cols.push({ name: 'isActive', label: 'Status', field: 'isActive', align: 'center' })
  return cols
})

const categoryFilterOptions = computed(() => [{ label: 'All categories', value: null }, ...categories.value.map((c) => ({ label: c.name, value: c.id }))])

const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } = useLayoutList((p) =>
  componentEntryApi.list(component.value.id, { ...p, categoryId: categoryFilter.value || undefined }))

async function loadComponent () {
  component.value = null
  notFound.value = false
  categories.value = []
  categoryFilter.value = null
  search.value = ''
  try {
    component.value = await componentApi.getByAlias(alias.value)
    await Promise.all([fetch({ pagination: { ...pagination.value, page: 1 } }), loadCategories()])
  } catch (err) {
    notFound.value = err?.response?.status === 404
    if (!notFound.value) notify.error(getApiErrorMessage(err))
  }
}

async function loadCategories () {
  if (!component.value || !has('category')) return
  categories.value = await componentCategoryApi.list(component.value.id)
}

function indexOf (row) { return rows.value.findIndex((r) => r.id === row.id) }

async function move (row, direction) {
  const next = moveInArray(rows.value, indexOf(row), direction)
  if (next === rows.value) return
  const base = (pagination.value.page - 1) * pagination.value.rowsPerPage
  rows.value = next
  try {
    const { items } = pageItems(await componentEntryApi.list(component.value.id, { page: 1, pageSize: 0 }))
    const ids = items.map((r) => r.id).filter((id) => !next.some((n) => n.id === id))
    ids.splice(base, 0, ...next.map((r) => r.id))
    await componentEntryApi.reorder(component.value.id, ids)
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); refresh() }
}

function open (row) { router.push({ name: 'layout-entry-detail', params: { alias: alias.value, id: row.id } }) }

async function onDuplicate (row) {
  try {
    const copy = await componentEntryApi.duplicate(component.value.id, row.id)
    notify.success('Duplicated as an inactive copy')
    router.push({ name: 'layout-entry-detail', params: { alias: alias.value, id: copy.id } })
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

async function onDelete (row) {
  if (!(await deleteConfirmation(`"${row.name}"`))) return
  try {
    await componentEntryApi.remove(component.value.id, row.id)
    notify.success('Deleted')
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

// ---- categories drawer ----
const emptyCat = () => ({ id: null, name: '', slug: '', summary: '', isActive: true })
const catForm = reactive(emptyCat())
const catSaving = ref(false)
function resetCategory () { Object.assign(catForm, emptyCat()) }
function editCategory (c) { Object.assign(catForm, { id: c.id, name: c.name, slug: c.slug || '', summary: c.summary || '', isActive: c.isActive }) }

async function saveCategory () {
  if (!catForm.name) { notify.warning('Enter a category name, then Save'); return }
  catSaving.value = true
  const payload = { name: catForm.name, slug: catForm.slug || slugify(catForm.name), summary: catForm.summary || null, isActive: catForm.isActive }
  try {
    if (catForm.id) await componentCategoryApi.update(component.value.id, catForm.id, payload)
    else await componentCategoryApi.create(component.value.id, payload)
    resetCategory()
    await loadCategories()
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { catSaving.value = false }
}

async function deleteCategory (c) {
  if (!(await deleteConfirmation(`the category "${c.name}" (its entries become uncategorised)`))) return
  try {
    await componentCategoryApi.remove(component.value.id, c.id)
    await loadCategories()
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

watch(alias, (a) => { if (a) loadComponent() }, { immediate: true })
</script>
