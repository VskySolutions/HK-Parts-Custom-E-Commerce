<template>
  <div class="q-gutter-y-md">
    <!-- Add widget (PHP Pages → Widgets → Add Widget) -->
    <q-card v-if="canWrite" flat bordered class="q-pa-md">
      <div class="text-subtitle2 q-mb-sm">Add widget</div>
      <div class="row q-col-gutter-md items-center">
        <div class="col-12 col-md-4"><AppSelect v-model="add.widgetId" label="Widget" :options="widgetOptions" /></div>
        <div class="col-12 col-md-3"><AppSelect v-model="add.location" label="Location" :options="widgetLocationOptions" /></div>
        <div class="col-12 col-md-3"><AppTextField v-model="add.heading" label="Page heading (optional)" /></div>
        <div class="col-12 col-md-2 q-mt-xs">
          <q-btn unelevated color="primary" no-caps icon="o_add" label="Add" class="full-width" :disable="!add.widgetId" :loading="busy" @click="addWidget" />
        </div>
      </div>
      <div v-if="!widgetOptions.length" class="text-caption text-grey-6 q-mt-sm">
        No widgets yet — create them under Layout → Widgets.
      </div>
    </q-card>

    <div v-if="loading" class="row justify-center q-py-md"><q-spinner color="primary" size="28px" /></div>
    <div v-else-if="!rows.length" class="text-grey-6">No widgets on this page.</div>

    <q-card v-for="(w, i) in rows" :key="w.id" flat bordered class="q-pa-md">
      <div class="row items-center q-mb-sm">
        <div class="text-weight-medium">{{ w.widgetName }}</div>
        <q-badge v-if="w.componentName" outline color="primary" class="q-ml-sm" :label="w.componentName" />
        <q-badge v-if="!w.widgetIsActive" outline color="grey" class="q-ml-sm" label="Widget inactive" />
        <q-space />
        <template v-if="canWrite">
          <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="i === 0 || busy" @click="move(i, -1)" />
          <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="i === rows.length - 1 || busy" @click="move(i, 1)" />
          <q-btn flat round dense icon="o_open_in_new" :to="{ name: 'layout-widget-detail', params: { id: w.widgetId } }"><q-tooltip>Edit the widget</q-tooltip></q-btn>
          <q-btn flat round dense icon="o_delete" color="negative" :disable="busy" @click="remove(w)"><q-tooltip>Remove from this page</q-tooltip></q-btn>
        </template>
      </div>
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-3"><AppSelect v-model="w.location" label="Location" :options="widgetLocationOptions" :disable="!canWrite" /></div>
        <div class="col-12 col-md-5"><AppTextField v-model="w.heading" label="Heading" :disable="!canWrite" /></div>
        <div class="col-12 col-md-4"><AppTextField v-model="w.cssClass" label="Custom class" :disable="!canWrite" /></div>
      </div>

      <!-- PHP "Page Content" (pencil toggle): this placement's own summary, body, images and category. -->
      <q-expansion-item
        v-model="open[w.id]"
        dense
        icon="o_edit_note"
        :label="hasContent(w) ? 'Page content (filled in)' : 'Page content'"
        caption="Summary, body, images and category for this widget on this page only"
        header-class="q-px-none text-grey-8 q-mt-sm"
      >
        <div class="q-gutter-y-sm q-pt-sm">
          <AppSelect
            v-if="categoryOptions(w).length > 1"
            v-model="w.categoryId"
            label="Category"
            :options="categoryOptions(w)"
            :hint="`A category of the ${w.componentName} component`"
            :disable="!canWrite"
          />
          <AppRichText v-model="w.summary" label="Summary" min-height="5rem" placeholder="Optional summary…" :disable="!canWrite" />
          <AppRichText v-model="w.body" label="Body" min-height="8rem" placeholder="Optional body…" :disable="!canWrite" />
          <div class="row q-col-gutter-md">
            <div class="col-12 col-md-6 q-gutter-y-sm">
              <AppFileUpload media v-model="w.imageMediaId" v-model:preview-url="w.imageUrl" label="Image" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="w.imageAlt" label="Image alt tag" :disable="!canWrite" />
            </div>
            <div class="col-12 col-md-6 q-gutter-y-sm">
              <AppFileUpload media v-model="w.image2MediaId" v-model:preview-url="w.image2Url" label="Secondary image" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="w.image2Alt" label="Secondary image alt tag" :disable="!canWrite" />
            </div>
          </div>
        </div>
      </q-expansion-item>
    </q-card>
  </div>
</template>

<script setup>
/*
 * Widgets on a CMS page (PHP Pages → Widgets tab): add a widget at a location with an optional page heading; per
 * placement edit location / heading / class and the PHP "Page Content" (summary, body, image + secondary image with
 * alt tags, and a category of the widget's component). Changes auto-save. Sort, remove. Widgets themselves are
 * managed under Layout → Widgets.
 */
import { ref, reactive, computed, onMounted, watch } from 'vue'
import { debounce } from 'quasar'
import { cmsPageApi } from '../api'
import { widgetApi, widgetLocationOptions, pageItems, componentCategoryApi } from 'modules/layout/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  pageId: { type: String, required: true },
  canWrite: { type: Boolean, default: false }
})
const notify = useNotify()

const rows = ref([])
const widgets = ref([])
const loading = ref(false)
const busy = ref(false)
const add = reactive({ widgetId: null, location: 'after_content', heading: '' })

const widgetOptions = computed(() => widgets.value.map((w) => ({ label: w.name + (w.isActive === false ? ' (inactive)' : ''), value: w.id })))

const open = reactive({})

function payloadOf (w) {
  return {
    location: w.location,
    heading: w.heading || null,
    summary: w.summary || null,
    cssClass: w.cssClass || null,
    body: w.body || null,
    imageMediaId: w.imageMediaId || null,
    imageAlt: w.imageAlt || null,
    image2MediaId: w.image2MediaId || null,
    image2Alt: w.image2Alt || null,
    categoryId: w.categoryId || null
  }
}
const snapshot = (w) => JSON.stringify(payloadOf(w))
const saved = new Map()
let hydrating = false
function setRows (list) {
  hydrating = true
  rows.value = list.map((w) => ({ ...w }))
  saved.clear()
  for (const w of rows.value) saved.set(w.id, snapshot(w))
  loadCategories()
  setTimeout(() => { hydrating = false })
}

function hasContent (w) {
  const text = (s) => (s || '').replace(/<[^>]*>/g, '').replace(/&nbsp;/g, '').trim()
  return !!(text(w.summary) || text(w.body) || w.imageMediaId || w.image2MediaId || w.categoryId)
}

// ---- component categories (PHP shows the Category picker only when the widget's component has categories) ----
const categories = reactive({}) // componentId → [{ id, name }]
async function loadCategories () {
  const ids = [...new Set(rows.value.map((w) => w.componentId).filter(Boolean))].filter((id) => !(id in categories))
  await Promise.all(ids.map(async (id) => {
    categories[id] = []
    try {
      const r = await componentCategoryApi.list(id)
      categories[id] = Array.isArray(r) ? r : (r?.items || [])
    } catch { /* no picker */ }
  }))
}
function categoryOptions (w) {
  const list = (w.componentId && categories[w.componentId]) || []
  if (!list.length) return []
  return [{ label: '— None —', value: null }, ...list.map((c) => ({ label: c.name, value: c.id }))]
}

async function load () {
  loading.value = true
  try { setRows(await cmsPageApi.widgets(props.pageId)) } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
}
async function loadWidgets () {
  try { widgets.value = pageItems(await widgetApi.list({ page: 1, pageSize: 0 })).items } catch { widgets.value = [] }
}

async function run (fn) {
  busy.value = true
  try { setRows(await fn()) } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = false }
}

function addWidget () {
  return run(async () => {
    const list = await cmsPageApi.addWidget(props.pageId, { widgetId: add.widgetId, location: add.location, heading: add.heading || null })
    add.widgetId = null
    add.heading = ''
    notify.success('Widget added')
    return list
  })
}
async function save (w) {
  const snap = snapshot(w)
  if (saved.get(w.id) === snap) return
  try {
    await cmsPageApi.updateWidget(props.pageId, w.id, payloadOf(w))
    saved.set(w.id, snap)
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}
// Auto-save every changed placement shortly after editing stops (rich text has no blur event to hook).
const saveChanged = debounce(() => { for (const w of rows.value) save(w) }, 800)
watch(rows, () => { if (!hydrating && props.canWrite) saveChanged() }, { deep: true })
function move (i, dir) {
  const ids = rows.value.map((r) => r.id)
  ;[ids[i], ids[i + dir]] = [ids[i + dir], ids[i]]
  return run(() => cmsPageApi.reorderWidgets(props.pageId, ids))
}
function remove (w) { return run(() => cmsPageApi.removeWidget(props.pageId, w.id)) }

onMounted(() => { load(); loadWidgets() })
watch(() => props.pageId, load)
</script>
