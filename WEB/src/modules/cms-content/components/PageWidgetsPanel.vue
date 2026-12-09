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
        <div class="col-12 col-md-3"><AppSelect v-model="w.location" label="Location" :options="widgetLocationOptions" :disable="!canWrite" @update:model-value="save(w)" /></div>
        <div class="col-12 col-md-5"><AppTextField v-model="w.heading" label="Heading" :disable="!canWrite" @blur="save(w)" /></div>
        <div class="col-12 col-md-4"><AppTextField v-model="w.cssClass" label="Custom class" :disable="!canWrite" @blur="save(w)" /></div>
        <div class="col-12"><AppTextField v-model="w.summary" label="Summary" type="textarea" autogrow :disable="!canWrite" @blur="save(w)" /></div>
      </div>
    </q-card>
  </div>
</template>

<script setup>
/*
 * Widgets on a CMS page (PHP Pages → Widgets tab): add a widget at a location with an optional page heading; per
 * placement edit location / heading / class / summary (saved on change), sort, remove. Widgets themselves are
 * managed under Layout → Widgets.
 */
import { ref, reactive, computed, onMounted, watch } from 'vue'
import { cmsPageApi } from '../api'
import { widgetApi, widgetLocationOptions, pageItems } from 'modules/layout/api'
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

const snapshot = (w) => JSON.stringify([w.location, w.heading || '', w.cssClass || '', w.summary || ''])
const saved = new Map()
function setRows (list) {
  rows.value = list.map((w) => ({ ...w }))
  saved.clear()
  for (const w of rows.value) saved.set(w.id, snapshot(w))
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
  if (saved.get(w.id) === snapshot(w)) return
  try {
    await cmsPageApi.updateWidget(props.pageId, w.id, { location: w.location, heading: w.heading || null, summary: w.summary || null, cssClass: w.cssClass || null })
    saved.set(w.id, snapshot(w))
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}
function move (i, dir) {
  const ids = rows.value.map((r) => r.id)
  ;[ids[i], ids[i + dir]] = [ids[i + dir], ids[i]]
  return run(() => cmsPageApi.reorderWidgets(props.pageId, ids))
}
function remove (w) { return run(() => cmsPageApi.removeWidget(props.pageId, w.id)) }

onMounted(() => { load(); loadWidgets() })
watch(() => props.pageId, load)
</script>
