<template>
  <q-page class="app-page">
    <AppListHeader
      :title="component?.name || 'Component'"
      :subtitle="component ? `Entries of the “${component.name}” component. Use the arrows to set their order.` : ''"
      :breadcrumbs="breadcrumbs"
      :show-add="canWrite && !!component && !needsParent"
      :add-label="`New ${singular}`"
      @add="router.push({ name: 'layout-entry-new', params: { alias }, query: parentQuery })"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="400" placeholder="Search" style="min-width: 200px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
        <q-select
          v-if="has('category')"
          v-model="categoryFilter"
          dense outlined emit-value map-options use-input fill-input hide-selected
          input-debounce="0"
          label="Category"
          :options="categoryFilterShown"
          style="min-width: 190px"
          class="q-mr-sm"
          @filter="onCategoryFilterSearch"
          @update:model-value="reload"
        >
          <template #no-option><q-item><q-item-section class="text-grey-6">No matching category</q-item-section></q-item></template>
        </q-select>
        <q-btn v-if="has('category')" outline color="primary" no-caps icon="o_category" label="Categories" class="q-mr-sm" @click="categoriesOpen = true" />
        <q-btn v-if="has('comments')" outline color="primary" no-caps icon="o_forum" :label="commentsBtnLabel" class="q-mr-sm" @click="openComments(null)" />
        <q-btn v-if="component" outline color="primary" no-caps icon="o_download" label="Export" class="q-mr-sm" @click="openExport" />
        <q-btn v-if="has('multiUpload') && canWrite && !needsParent" outline color="primary" no-caps icon="o_upload_file" label="Upload multiple" class="q-mr-sm" @click="multiOpen = true" />
        <q-btn v-if="canManage && component" flat color="primary" no-caps icon="o_settings" label="Fields" @click="router.push({ name: 'layout-component-detail', params: { id: component.id } })" />
      </template>
    </AppListHeader>

    <q-banner v-if="notFound" class="bg-grey-2 rounded-borders q-mb-md">No component with alias “{{ alias }}”.</q-banner>
    <q-banner v-if="needsParent" class="bg-grey-2 rounded-borders q-mb-md">
      “{{ component.name }}” is a sub-component of “{{ component.parentName }}” — its entries are managed per {{ (component.parentName || 'parent').toLowerCase() }} entry.
      <template #action><q-btn flat color="primary" no-caps :label="`Go to ${component.parentName}`" :to="{ name: 'layout-entries', params: { alias: component.parentAlias } }" /></template>
    </q-banner>

    <q-card v-if="component && canWrite && selected.length" flat bordered class="row items-center q-pa-sm q-mb-sm q-gutter-sm">
      <span class="text-weight-medium q-ml-sm">{{ selected.length }} selected</span>
      <AppSelect v-model="bulkAction" label="Select action…" :options="bulkOptions" dense style="min-width: 230px" />
      <q-btn unelevated color="primary" no-caps label="Apply" :disable="!bulkAction" :loading="bulkBusy" @click="applyBulk" />
      <q-btn flat no-caps label="Clear selection" @click="selected = []" />
    </q-card>

    <AppDataTable
      v-if="component && !needsParent"
      v-model:selected="selected"
      :selectable="canWrite"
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
      <!-- <template #body-cell-links="cell">
        <q-td :props="cell" class="text-caption">
          <div v-if="cell.row.products.length">{{ cell.row.products.length }} product(s)</div>
          <div v-if="cell.row.productCategories.length">{{ cell.row.productCategories.map((c) => c.name).join(', ') }}</div>
          <div v-if="cell.row.pages.length">{{ cell.row.pages.map((p) => p.name).join(', ') }}</div>
        </q-td>
      </template> -->
      <template #body-cell-links="cell">
        <q-td :props="cell" class="text-caption">
          <div v-if="cell.row.products.length">{{ cell.row.products.length }} product(s)</div>
          <div v-if="cell.row.productCategories.length">{{ cell.row.productCategories.slice(0, 2).map(c => c.name).join(', ') }}
            <q-badge v-if="cell.row.productCategories.length > 2" color="grey-3" text-color="grey-8" class="q-ml-xs">+{{ cell.row.productCategories.length - 2 }}
              <q-tooltip>{{ cell.row.productCategories.map(c => c.name).join(', ') }}</q-tooltip>
            </q-badge>
          </div>
          <div v-if="cell.row.pages.length">{{ cell.row.pages.slice(0, 2).map(p => p.name).join(', ') }}
            <q-badge v-if="cell.row.pages.length > 2" color="grey-3" text-color="grey-8" class="q-ml-xs">+{{ cell.row.pages.length - 2 }}
              <q-tooltip>{{ cell.row.pages.slice(2).map(p => p.name).join(', ') }}</q-tooltip>
            </q-badge>
          </div>
        </q-td>
      </template>
      <template #body-cell-date="cell">
        <q-td :props="cell">{{ formatDay(cell.row.date) }}</q-td>
      </template>
      <template #body-cell-categoryName="cell">
        <q-td :props="cell" class="text-caption">{{ (cell.row.categories || []).map((c) => c.name).join(', ') || '—' }}</q-td>
      </template>
      <template #body-cell-comments="cell">
        <q-td :props="cell">
          <q-btn flat round dense icon="o_chat_bubble_outline" :color="cell.row.pendingCommentCount ? 'negative' : 'grey-7'" @click="openComments(cell.row)">
            <q-badge v-if="cell.row.commentCount" floating :color="cell.row.pendingCommentCount ? 'negative' : 'grey-6'" :label="cell.row.commentCount" />
            <q-tooltip>{{ cell.row.pendingCommentCount ? cell.row.pendingCommentCount + ' awaiting approval' : 'Comments' }}</q-tooltip>
          </q-btn>
        </q-td>
      </template>
      <template #body-cell-view="cell">
        <q-td :props="cell">
          <a v-if="viewUrl(cell.row)" :href="viewUrl(cell.row)" target="_blank" rel="noopener" class="text-primary">View</a>
        </q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell"><q-badge :color="cell.row.isActive ? 'positive' : 'grey'" :label="cell.row.isActive ? 'Active' : 'Inactive'" /></q-td>
      </template>
      <template #actions="{ row }">
        <template v-if="canWrite && !search && !categoryFilter">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="indexOf(row) === 0" @click="move(row, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="indexOf(row) === rows.length - 1" @click="move(row, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
        </template>
        <q-btn v-for="sub in component.children || []" :key="sub.id" flat round dense :icon="sub.menuIcon || 'o_account_tree'" color="secondary" @click="openChildren(sub, row)"><q-tooltip>{{ sub.name }}</q-tooltip></q-btn>
        <q-btn flat round dense icon="o_tune" @click="open(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_content_copy" @click="onDuplicate(row)"><q-tooltip>Duplicate</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>

    <!-- Categories manager -->
    <AppDrawer v-model="categoriesOpen" :title="`${component?.name || ''} categories`" :saving="catSaving" :width="560" storage-key="layout-component-category" @save="saveCategory">
      <div style="max-width: 525px !important; min-width: 310px !important; width: 100%">
              <q-input
        v-if="categories.length"
        v-model="categorySearch"
        dense outlined clearable debounce="150"
        label="Search categories"
        class="q-mb-sm"
      >
        <template #prepend><q-icon name="o_search" /></template>
        <template #append><span class="text-caption text-grey-6">{{ shownCategories.length }} / {{ categories.length }}</span></template>
      </q-input>
      <q-list separator>
        <q-item v-for="c in shownCategories" :key="c.id">
          <q-item-section>
            <q-item-label>{{ c.name }} <q-badge v-if="!c.isActive" color="grey" label="Inactive" class="q-ml-xs" /></q-item-label>
            <q-item-label caption>{{ c.slug || '—' }} · {{ c.entryCount }} entr{{ c.entryCount === 1 ? 'y' : 'ies' }}</q-item-label>
          </q-item-section>
          <q-item-section side>
            <div class="row no-wrap">
              <!-- PHP categories list: "Sort Entries" (Category Sort = Sort entries by category) and "Relations" (Category relations) -->
              <q-btn v-if="sortEntriesByCategory" flat round dense icon="o_swap_vert" color="primary" @click="openCategorySort(c)"><q-tooltip>Sort entries</q-tooltip></q-btn>
              <q-btn v-if="hasCategoryRelations" flat round dense icon="o_hub" color="primary" @click="openCategoryRelations(c)"><q-tooltip>Relations</q-tooltip></q-btn>
              <template v-if="canWrite">
                <q-btn flat round dense icon="o_edit" @click="editCategory(c)" />
                <q-btn flat round dense icon="o_delete" color="negative" @click="deleteCategory(c)" />
              </template>
            </div>
          </q-item-section>
        </q-item>
        <q-item v-if="!categories.length"><q-item-section class="text-grey-6">No categories yet.</q-item-section></q-item>
        <q-item v-else-if="!shownCategories.length"><q-item-section class="text-grey-6">No categories match the search.</q-item-section></q-item>
      </q-list>
      <template v-if="canWrite">
        <q-separator class="q-my-md" />
        <div class="text-subtitle2 q-mb-sm">{{ catForm.id ? 'Edit category' : 'Add category' }}</div>
        <AppTextField v-model="catForm.name" label="Name" required />
        <AppTextField v-model="catForm.slug" label="Category URL" :placeholder="slugify(catForm.name)" :hint="categoryUrlHint" />
        <AppTextField v-model="catForm.summary" label="Summary" type="textarea" autogrow />
        <!-- PHP category form: Details, Custom Class, Image / Secondary Image (shown at the top of the category page) -->
        <AppRichText v-model="catForm.body" label="Details" min-height="6rem" />
        <AppTextField v-model="catForm.cssClass" label="Custom class" hint="CSS class added to the category page" maxlength="200" />
        <AppFileUpload media v-model="catForm.imageMediaId" v-model:preview-url="catForm.imageUrl" label="Image" accept="image/*" />
        <AppTextField v-model="catForm.imageAlt" label="Image alt text" maxlength="300" />
        <AppFileUpload media v-model="catForm.image2MediaId" v-model:preview-url="catForm.image2Url" label="Secondary image" accept="image/*" />
        <AppTextField v-model="catForm.image2Alt" label="Image 2 alt text" maxlength="300" />
        <!-- Extra Category Fields (Manage Components) -->
        <template v-for="x in categoryExtrasOn" :key="x.key">
          <AppTextField v-if="x.type === 'text'" v-model="catForm.extra[x.key]" :label="x.label" :hint="x.help" />
          <AppRichText v-else-if="x.type === 'wysiwyg'" v-model="catForm.extra[x.key]" :label="x.label" :hint="x.help" min-height="6rem" />
          <template v-else-if="x.type === 'select'">
            <AppSelect v-if="x.selectType !== 'checkboxes'" v-model="catForm.extra[x.key]" :label="x.label" :hint="x.help" :options="[{ label: '—', value: '' }, ...parseSelectOptions(x.options)]" />
            <div v-else class="q-mb-sm">
              <div class="text-caption text-weight-medium">{{ x.label }}</div>
              <q-option-group inline type="checkbox" :options="parseSelectOptions(x.options)" :model-value="splitValues(catForm.extra[x.key])" @update:model-value="(v) => (catForm.extra[x.key] = v.join(','))" />
            </div>
          </template>
          <AppFileUpload v-else-if="x.type === 'upload'" media v-model="catForm.extra[x.key]" v-model:preview-url="catForm.extraPreview[x.key]" :label="x.label" :hint="x.help" accept="image/*,.pdf,.doc,.docx,.xls,.xlsx,.zip" extensions-label="Images, PDF, Office, ZIP" :single-max-mb="20" />
          <AppTextField v-else-if="x.type === 'textarea'" v-model="catForm.extra[x.key]" :label="x.label" :hint="x.help" type="textarea" autogrow />
        </template>
        <q-toggle v-model="catForm.isActive" label="Active" />
        <!-- PHP category meta_* fields (central SEO, saved as you type once the category exists) -->
        <q-expansion-item dense icon="o_travel_explore" label="SEO" header-class="q-px-none text-weight-medium" class="q-mt-sm">
          <AppSeoPanel
            v-if="catForm.id"
            :key="catForm.id"
            entity-type="ComponentCategory"
            :entity-id="catForm.id"
            :slug="catForm.slug"
            :fallback-title="catForm.name"
            :fallback-description="catForm.summary || catForm.body"
            hide-h1
          />
          <div v-else class="text-caption text-grey-7 q-py-sm">Save the category first, then edit its SEO here.</div>
        </q-expansion-item>
        <div class="row justify-end q-gutter-sm q-mt-sm">
          <q-btn v-if="catForm.id" flat no-caps label="Cancel edit" @click="resetCategory" />
        </div>
      </template>
      </div>
    </AppDrawer>

    <!-- Comments (toolbar button = every comment of the component; row icon = one entry) -->
    <q-dialog v-model="commentsOpen" @hide="refresh">
      <q-card style="width: 820px; max-width: 95vw">
        <q-card-section class="row items-center">
          <div class="text-subtitle1">{{ commentsTitle }}</div>
          <q-space />
          <q-btn flat round dense icon="o_close" v-close-popup />
        </q-card-section>
        <q-card-section class="q-pt-none">
          <CommentsPanel v-if="component && commentsOpen" :component-id="component.id" :entry-id="commentsEntry?.id || null" :can-write="canWrite" />
        </q-card-section>
      </q-card>
    </q-dialog>

    <!-- Upload multiple (PHP has_multi_upload): one new entry per file -->
    <q-dialog v-model="multiOpen" :persistent="multiBusy">
      <q-card style="width: 480px; max-width: 95vw">
        <q-card-section class="text-subtitle1">Upload multiple</q-card-section>
        <q-card-section class="q-pt-none q-gutter-y-sm">
          <AppSelect v-model="multiType" label="Filetype" :options="[{ label: 'Images', value: 'images' }, { label: 'Documents', value: 'documents' }]" />
          <q-file v-model="multiFiles" multiple outlined dense use-chips counter :accept="multiType === 'images' ? 'image/*' : '.pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.zip'" label="Choose files" />
          <div class="text-caption text-grey-6">Each file becomes a new active entry named after the file{{ multiType === 'images' ? ' (the image and its alt text)' : ' (the document)' }}.</div>
          <q-linear-progress v-if="multiBusy" :value="multiDone / Math.max(1, multiFiles.length)" color="primary" class="q-mt-sm" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" :disable="multiBusy" v-close-popup />
          <q-btn unelevated no-caps color="primary" icon="o_upload" label="Upload" :disable="!multiFiles.length" :loading="multiBusy" @click="runMultiUpload" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Export (PHP components/export: tick the fields, optional full-path URLs) -->
    <q-dialog v-model="exportOpen">
      <q-card style="width: 520px; max-width: 95vw">
        <q-card-section class="text-subtitle1">Export {{ component?.name }}</q-card-section>
        <q-card-section class="q-pt-none">
          <div class="row q-gutter-sm q-mb-sm">
            <q-btn flat dense no-caps color="primary" label="Select all" @click="exportFields = exportOptions.map((o) => o.value)" />
            <q-btn flat dense no-caps color="primary" label="Select none" @click="exportFields = []" />
          </div>
          <q-option-group v-model="exportFields" :options="exportOptions" type="checkbox" />
          <q-separator class="q-my-sm" />
          <q-checkbox v-model="exportFullUrls" label="Use full path URLs" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn unelevated no-caps color="primary" icon="o_download" label="Export CSV" :disable="!exportFields.length" :loading="exporting" @click="runExport" />
        </q-card-actions>
      </q-card>
    </q-dialog>
    <!-- Manage Components → Associations: per-category entry order and relations -->
    <CategoryEntrySortDialog v-model="categorySortOpen" :component-id="component?.id || ''" :category="activeCategory" :can-write="canWrite" />
    <CategoryRelationsDialog v-model="categoryRelationsOpen" :component-id="component?.id || ''" :category="activeCategory" :can-write="canWrite" @saved="loadCategories" />
  </q-page>
</template>

<script setup>
/*
 * Layout → component entries (PHP /echo/components/{alias}): one generic list for Media, Features,
 * Testimonials, Product Blocks, Category Banners and any other component. Columns follow the
 * component's enabled fields; categories are managed in a side drawer. PHP listing extras: tick boxes with
 * "Select action" (delete / active / inactive), Export to CSV, comments and a View link for Media.
 */
import { ref, reactive, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { componentApi, componentEntryApi, componentCategoryApi, formatDay, pageItems, parseSelectOptions, uploadMediaFile } from 'modules/layout/api'
import { useLayoutList } from 'modules/layout/useLayoutList'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { slugify } from 'src/utils/slug'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { confirmation } from 'dialogs/confirmation'
import CommentsPanel from 'modules/layout/components/CommentsPanel.vue'
import CategoryEntrySortDialog from 'modules/layout/components/CategoryEntrySortDialog.vue'
import CategoryRelationsDialog from 'modules/layout/components/CategoryRelationsDialog.vue'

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
// Search in the Categories drawer: name, slug or URL text.
const categorySearch = ref('')
const shownCategories = computed(() => {
  const needle = (categorySearch.value || '').trim().toLowerCase()
  if (!needle) return categories.value
  return categories.value.filter((c) => (c.name || '').toLowerCase().includes(needle) || (c.slug || '').toLowerCase().includes(needle))
})

const enabled = computed(() => new Set((component.value?.fields || []).filter((f) => f.enabled).map((f) => f.key)))
function has (key) { return enabled.value.has(key) }

// Manage Components → Associations: Category Sort = 1 adds "Sort entries" per category; any category relation adds "Relations".
const sortEntriesByCategory = computed(() => component.value?.sortByCategory === 1)
const hasCategoryRelations = computed(() => has('ctgPages') || has('ctgCategory') || (component.value?.categoryRelatedComponents || []).length > 0)
const activeCategory = ref(null)
const categorySortOpen = ref(false)
const categoryRelationsOpen = ref(false)
function openCategorySort (c) { activeCategory.value = c; categorySortOpen.value = true }
function openCategoryRelations (c) { activeCategory.value = c; categoryRelationsOpen.value = true }
const singular = computed(() => (component.value?.nameLabel || 'entry').toLowerCase())

const columns = computed(() => {
  const cols = []
  if (has('image')) cols.push({ name: 'image', label: 'Image', field: 'imageUrl', align: 'left' })
  cols.push({ name: 'name', label: component.value?.nameLabel || 'Name', field: 'name', align: 'left' })
  if (has('category')) cols.push({ name: 'categoryName', label: 'Categories', field: 'categoryName', align: 'left' })
  if (has('date')) cols.push({ name: 'date', label: 'Date', field: 'date', align: 'left' })
  if (has('products') || has('productCategories') || has('pages')) cols.push({ name: 'links', label: 'Linked to', field: 'id', align: 'left' })
  cols.push({ name: 'isActive', label: 'Status', field: 'isActive', align: 'center' })
  if (has('comments')) cols.push({ name: 'comments', label: 'Comments', field: 'commentCount', align: 'center' })
  if (has('slug') && alias.value === 'media') cols.push({ name: 'view', label: 'View', field: 'slug', align: 'center' })
  return cols
})

const categoryFilterOptions = computed(() => [{ label: 'All categories', value: null }, ...categories.value.map((c) => ({ label: c.name, value: c.id }))])
// Type-to-search in the toolbar Category filter.
const categoryFilterNeedle = ref('')
const categoryFilterShown = computed(() => {
  const needle = categoryFilterNeedle.value
  return needle ? categoryFilterOptions.value.filter((o) => o.value === null || o.label.toLowerCase().includes(needle)) : categoryFilterOptions.value
})
function onCategoryFilterSearch (val, update) {
  update(() => { categoryFilterNeedle.value = (val || '').trim().toLowerCase() })
}

// Sub-components (PHP parent_id): entries are listed per parent entry, passed as ?parent=<entry id>.
const parentEntryId = computed(() => route.query.parent || null)
const parentQuery = computed(() => (parentEntryId.value ? { parent: parentEntryId.value } : {}))
const needsParent = computed(() => !!component.value?.parentId && !parentEntryId.value)
const parentEntry = ref(null)
const breadcrumbs = computed(() => {
  const c = component.value
  const crumbs = [{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Layout' }]
  if (c?.parentId) {
    crumbs.push({ label: c.parentName || 'Parent', to: { name: 'layout-entries', params: { alias: c.parentAlias } } })
    if (parentEntry.value) crumbs.push({ label: parentEntry.value.name, to: { name: 'layout-entry-detail', params: { alias: c.parentAlias, id: parentEntry.value.id } } })
  }
  crumbs.push({ label: c?.name || alias.value })
  return crumbs
})
function openChildren (sub, row) {
  router.push({ name: 'layout-entries', params: { alias: sub.alias }, query: { parent: row.id } })
}

const categoryExtrasOn = computed(() => (component.value?.categoryFields || []).filter((x) => x.enabled))
function splitValues (v) { return String(v || '').split(',').map((s) => s.trim()).filter(Boolean) }

const { rows, loading, search, pagination, fetch, onRequest, reload, refresh } = useLayoutList((p) =>
  componentEntryApi.list(component.value.id, { ...p, categoryId: categoryFilter.value || undefined, parentEntryId: parentEntryId.value || undefined }))

async function loadComponent () {
  component.value = null
  notFound.value = false
  categories.value = []
  categoryFilter.value = null
  search.value = ''
  selected.value = []
  parentEntry.value = null
  try {
    component.value = await componentApi.getByAlias(alias.value)
    if (needsParent.value) return
    if (component.value.parentId && parentEntryId.value) {
      componentEntryApi.get(component.value.parentId, parentEntryId.value).then((e) => { parentEntry.value = e }).catch(() => {})
    }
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
    const { items } = pageItems(await componentEntryApi.list(component.value.id, { page: 1, pageSize: 0, parentEntryId: parentEntryId.value || undefined }))
    const ids = items.map((r) => r.id).filter((id) => !next.some((n) => n.id === id))
    ids.splice(base, 0, ...next.map((r) => r.id))
    await componentEntryApi.reorder(component.value.id, ids)
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)); refresh() }
}

// Only Media entries have a storefront page (PHP "View" column).
function viewUrl (row) {
  if (alias.value !== 'media' || !row.slug || !row.isActive) return null
  return router.resolve({ name: 'shop-media-detail', params: { slug: row.slug } }).href
}

// ---- multi-select "Set Action" (PHP listing) ----
const selected = ref([])
const bulkAction = ref(null)
const bulkBusy = ref(false)
const bulkOptions = [
  { label: 'Set status to Active', value: 'active' },
  { label: 'Set status to Inactive', value: 'inactive' },
  { label: 'Delete', value: 'delete' }
]

function entriesLabel (n) { return n + (n === 1 ? ' entry' : ' entries') }

async function applyBulk () {
  const n = selected.value.length
  const ok = bulkAction.value === 'delete'
    ? await deleteConfirmation(entriesLabel(n) + ' (selected)')
    : await confirmation({ message: 'Set ' + entriesLabel(n) + ' to ' + (bulkAction.value === 'active' ? 'Active' : 'Inactive') + '?' })
  if (!ok) return
  bulkBusy.value = true
  try {
    const count = await componentEntryApi.bulk(component.value.id, selected.value.map((r) => r.id), bulkAction.value)
    notify.success(entriesLabel(count) + (bulkAction.value === 'delete' ? ' deleted' : ' updated'))
    selected.value = []
    bulkAction.value = null
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { bulkBusy.value = false }
}

// ---- comments ----
const commentsOpen = ref(false)
const commentsEntry = ref(null)
const commentsTitle = computed(() => commentsEntry.value
  ? 'Comments on "' + commentsEntry.value.name + '"'
  : 'All ' + (component.value?.name || '') + ' comments')
const commentsBtnLabel = computed(() => {
  const pending = rows.value.reduce((n, r) => n + (r.pendingCommentCount || 0), 0)
  return pending ? 'Comments (' + pending + ' pending)' : 'Comments'
})
function openComments (row) { commentsEntry.value = row; commentsOpen.value = true }

// ---- export ----
const exportOpen = ref(false)
const exportOptions = ref([])
const exportFields = ref([])
const exportFullUrls = ref(false)
const exporting = ref(false)

async function openExport () {
  try {
    const fields = await componentEntryApi.exportFields(component.value.id)
    exportOptions.value = fields.map((x) => ({ label: x.label, value: x.key }))
    exportFields.value = fields.map((x) => x.key)
    exportOpen.value = true
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

async function runExport () {
  exporting.value = true
  try {
    await componentEntryApi.exportCsv(component.value.id, exportFields.value, exportFullUrls.value)
    exportOpen.value = false
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { exporting.value = false }
}

function open (row) { router.push({ name: 'layout-entry-detail', params: { alias: alias.value, id: row.id }, query: parentQuery.value }) }

// ---- upload multiple ----
const multiOpen = ref(false)
const multiType = ref('images')
const multiFiles = ref([])
const multiBusy = ref(false)
const multiDone = ref(0)

async function runMultiUpload () {
  multiBusy.value = true
  multiDone.value = 0
  const ids = []
  const failed = []
  try {
    // Upload each file to the media library; a file that fails is skipped and reported.
    for (const file of multiFiles.value) {
      try { ids.push((await uploadMediaFile(file)).mediaId) } catch (err) { failed.push(file.name + ': ' + getApiErrorMessage(err)) }
      multiDone.value++
    }
    if (ids.length) {
      const n = await componentEntryApi.multiUpload(component.value.id, multiType.value, ids, parentEntryId.value)
      notify.success(entriesLabel(n) + ' created')
      refresh()
    }
    if (failed.length) notify.error('Not uploaded — ' + failed.join('; '))
    else { multiOpen.value = false; multiFiles.value = [] }
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally { multiBusy.value = false }
}

async function onDuplicate (row) {
  try {
    const copy = await componentEntryApi.duplicate(component.value.id, row.id)
    notify.success('Duplicated as an inactive copy')
    router.push({ name: 'layout-entry-detail', params: { alias: alias.value, id: copy.id }, query: parentQuery.value })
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
const emptyCat = () => ({
  id: null, name: '', slug: '', summary: '', body: '', cssClass: '',
  imageMediaId: null, imageUrl: null, imageAlt: '', image2MediaId: null, image2Url: null, image2Alt: '',
  isActive: true, extra: {}, extraPreview: {}
})
const catForm = reactive(emptyCat())
const catSaving = ref(false)
// Media categories have a storefront page (/shop/media-category/{slug}); other components only use the slug as a key.
const categoryUrlHint = computed(() => alias.value === 'media'
  ? `Page: /shop/media-category/${catForm.slug || slugify(catForm.name) || '…'}`
  : '')
function resetCategory () { Object.assign(catForm, emptyCat()) }
function editCategory (c) {
  Object.assign(catForm, {
    id: c.id, name: c.name, slug: c.slug || '', summary: c.summary || '', isActive: c.isActive,
    body: c.body || '', cssClass: c.cssClass || '',
    imageMediaId: c.imageMediaId || null, imageUrl: c.imageUrl || null, imageAlt: c.imageAlt || '',
    image2MediaId: c.image2MediaId || null, image2Url: c.image2Url || null, image2Alt: c.image2Alt || '',
    extra: { ...(c.extra || {}) },
    extraPreview: Object.fromEntries(Object.entries(c.extraUploads || {}).map(([k, m]) => [k, m.url]))
  })
}

async function saveCategory () {
  if (!catForm.name) { notify.warning('Enter a category name, then Save'); return }
  catSaving.value = true
  const payload = {
    name: catForm.name, slug: catForm.slug || slugify(catForm.name), summary: catForm.summary || null, isActive: catForm.isActive,
    body: catForm.body || null, cssClass: catForm.cssClass || null,
    imageMediaId: catForm.imageMediaId || null, imageAlt: catForm.imageAlt || null,
    image2MediaId: catForm.image2MediaId || null, image2Alt: catForm.image2Alt || null,
    extra: { ...catForm.extra }
  }
  try {
    const isNew = !catForm.id
    const saved = isNew
      ? await componentCategoryApi.create(component.value.id, payload)
      : await componentCategoryApi.update(component.value.id, catForm.id, payload)
    // A new category stays open so its SEO can be filled in (PHP saved and returned to the form).
    if (isNew && saved?.id) editCategory(saved)
    else resetCategory()
    await loadCategories()
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { catSaving.value = false }
}

async function deleteCategory (c) {
  if (!(await deleteConfirmation(`the category "${c.name}" (it is removed from its entries)`))) return
  try {
    await componentCategoryApi.remove(component.value.id, c.id)
    await loadCategories()
    refresh()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

watch([alias, parentEntryId], ([a]) => { if (a) loadComponent() }, { immediate: true })
</script>
