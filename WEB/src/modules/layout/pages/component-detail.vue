<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New component' : (entity?.name || 'Component')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Manage Components', to: { name: 'layout-components' } },
        { label: isCreate ? 'New component' : (entity?.name || 'Component') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-components' })"
    >
      <template #actions>
        <q-btn v-if="!isCreate && entity && !entity.parentId" flat color="primary" no-caps icon="o_list" label="Entries" class="q-mr-sm" @click="router.push({ name: 'layout-entries', params: { alias: entity.alias } })" />
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading || !catalogReady" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Component not found.</q-banner>

    <template v-if="catalogReady && (isCreate || entity)">
      <q-card flat bordered class="app-section">
        <q-tabs v-model="tab" align="left" active-color="primary" indicator-color="primary" class="text-grey-7 app-detail-tabs" no-caps inline-label>
          <q-tab name="settings" icon="o_settings" label="Settings" />
          <q-tab name="extra" icon="o_post_add" label="Extra Fields" />
          <q-tab name="extraCtg" icon="o_playlist_add" label="Extra Category Fields" />
          <q-tab name="associations" icon="o_hub" label="Associations" />
          <q-tab name="security" icon="o_lock" label="Security" />
        </q-tabs>
        <q-separator />

        <q-tab-panels v-model="tab" animated keep-alive>
          <!-- ================= SETTINGS ================= -->
          <q-tab-panel name="settings">
            <div class="text-subtitle1 text-weight-medium q-mb-sm">Component information</div>
            <div class="row q-col-gutter-md">
              <div class="col-12 col-md-6"><AppTextField v-model="form.name" label="Name" required :v="v$.name" hint="Shown in the Layout menu" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppTextField v-model="form.alias" label="Alias" required :v="v$.alias" :placeholder="slugify(form.name)" hint="Recommended to use the auto-generated alias. Do not use spaces." :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.parentId" label="Parent" :options="parentOptions" hint="A sub-component's entries are added per entry of the parent" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppSelect :model-value="fieldOf('slug').enabled" label="Slug Enabled" :options="enabledOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('slug').enabled = v)" /></div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.orderBy" label="Order By" :options="entryOrderOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.orderDescending" label="Order Direction" :options="orderDirectionOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.isActive" label="Status" :options="statusOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6">
                <AppTextField v-model="form.menuIcon" label="Menu Icon Class" placeholder="o_widgets" :disable="!canWrite">
                  <template #append><q-icon :name="form.menuIcon || 'o_widgets'" /></template>
                </AppTextField>
                <div class="text-caption q-mt-xs">
                  <a href="https://fonts.google.com/icons?icon.style=Outlined" target="_blank" rel="noopener" class="text-primary">View All Icon Classes</a>
                  <span class="text-grey-6"> — Material icon name; prefix "o_" for the outlined style</span>
                </div>
              </div>
            </div>

            <q-separator class="q-my-lg" />
            <div class="text-subtitle1 text-weight-medium q-mb-sm">Component configuration</div>
            <div class="row q-col-gutter-md q-mb-sm">
              <div class="col-12 col-md-4"><AppTextField v-model="form.nameLabel" label="Name Add On Label" placeholder="Name" hint="Label of the entry Name field, e.g. Title, Author" :disable="!canWrite" /></div>
            </div>
            <div v-for="row in settingRows" :key="row.key" class="row q-col-gutter-md items-start config-row">
              <div class="col-12 col-sm-6 col-md-3">
                <AppSelect :model-value="fieldOf(row.key).enabled" :label="row.question" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf(row.key).enabled = v)" />
              </div>
              <template v-if="row.labelled">
                <div class="col-12 col-sm-6 col-md-3"><AppTextField v-model="fieldOf(row.key).label" :label="`${row.name} Label`" :disable="!canWrite || !fieldOf(row.key).enabled" /></div>
                <div class="col-12" :class="row.heading ? 'col-md-4' : 'col-md-6'"><AppTextField v-model="fieldOf(row.key).help" :label="`${row.name} Help Text`" :disable="!canWrite || !fieldOf(row.key).enabled" /></div>
                <div v-if="row.heading" class="col-12 col-md-2">
                  <AppSelect :model-value="fieldOf(row.heading).enabled" label="Show Heading?" :options="yesNoOptions" :disable="!canWrite || !fieldOf(row.key).enabled" @update:model-value="(v) => (fieldOf(row.heading).enabled = v)" />
                </div>
              </template>
              <div v-else-if="row.key === 'hours'" class="col-12 col-sm-6 col-md-3">
                <AppSelect v-model="form.hoursTimezone" label="Timezone" :options="hoursTimezoneOptions" :disable="!canWrite || !fieldOf('hours').enabled" />
              </div>
              <div v-else-if="row.note" class="col-12 col-md-9 text-caption text-grey-6 q-pt-lg">{{ row.note }}</div>
            </div>
          </q-tab-panel>

          <!-- ================= EXTRA FIELDS ================= -->
          <q-tab-panel name="extra">
            <div class="text-caption text-grey-7 q-mb-md">Extra inputs on this component's entry form. Switch a slot on, then name it.</div>
            <ExtraFieldsEditor :groups="entryGroups" :can-write="canWrite" />
          </q-tab-panel>

          <!-- ================= EXTRA CATEGORY FIELDS ================= -->
          <q-tab-panel name="extraCtg">
            <div class="text-caption text-grey-7 q-mb-md">Extra inputs on this component's category form (entries list → Categories).</div>
            <ExtraFieldsEditor :groups="categoryGroups" :can-write="canWrite" />
          </q-tab-panel>

          <!-- ================= ASSOCIATIONS ================= -->
          <q-tab-panel name="associations">
            <div class="text-subtitle1 text-weight-medium q-mb-sm">Component relations</div>
            <div class="row q-col-gutter-md">
              <div class="col-12 col-sm-6 col-md-3"><AppSelect :model-value="fieldOf('pages').enabled" label="Related to Pages?" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('pages').enabled = v)" /></div>
              <div class="col-12 col-sm-6 col-md-3"><AppSelect v-model="form.sortByCategory" label="Category Sort" :options="categorySortOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6 col-md-3"><AppSelect :model-value="fieldOf('products').enabled" label="Related to Products?" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('products').enabled = v)" /></div>
              <div class="col-12 col-sm-6 col-md-3"><AppSelect :model-value="fieldOf('productCategories').enabled" label="Related to Product Categories?" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('productCategories').enabled = v)" /></div>
            </div>
            <div class="text-subtitle2 q-mt-md q-mb-xs">Related components</div>
            <div class="text-caption text-grey-6 q-mb-sm">Entries of the ticked components can be linked on this component's entry form (Component Relations tab). "Sortable" keeps the linked entries in a manual order.</div>
            <q-list bordered separator dense class="rounded-borders rel-list">
              <q-item v-for="c in otherComponents" :key="c.id">
                <q-item-section side><q-checkbox :model-value="isRelated(c.id)" dense :disable="!canWrite" @update:model-value="(v) => toggleRelated(c.id, v)" /></q-item-section>
                <q-item-section>{{ c.name }}</q-item-section>
                <q-item-section side>
                  <q-toggle :model-value="relatedOf(c.id)?.isSortable || false" label="Sortable" dense :disable="!canWrite || !isRelated(c.id)" @update:model-value="(v) => (relatedOf(c.id).isSortable = v)" />
                </q-item-section>
              </q-item>
              <q-item v-if="!otherComponents.length"><q-item-section class="text-grey-6">No other components yet.</q-item-section></q-item>
            </q-list>

            <q-separator class="q-my-lg" />
            <div class="text-subtitle1 text-weight-medium q-mb-sm">Category relations</div>
            <div class="row q-col-gutter-md">
              <div class="col-12 col-sm-6 col-md-3"><AppSelect :model-value="fieldOf('ctgPages').enabled" label="Related to Pages?" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('ctgPages').enabled = v)" /></div>
              <div class="col-12 col-sm-6 col-md-3"><AppSelect :model-value="fieldOf('ctgCategory').enabled" label="Related to Categories?" :options="yesNoOptions" :disable="!canWrite" @update:model-value="(v) => (fieldOf('ctgCategory').enabled = v)" /></div>
            </div>
            <div class="text-subtitle2 q-mt-md q-mb-xs">Related components</div>
            <q-list bordered separator dense class="rounded-borders rel-list">
              <q-item v-for="c in otherComponents" :key="c.id">
                <q-item-section side><q-checkbox :model-value="form.categoryRelatedComponents.includes(c.id)" dense :disable="!canWrite" @update:model-value="(v) => toggleCategoryRelated(c.id, v)" /></q-item-section>
                <q-item-section>{{ c.name }}</q-item-section>
              </q-item>
              <q-item v-if="!otherComponents.length"><q-item-section class="text-grey-6">No other components yet.</q-item-section></q-item>
            </q-list>
            <div class="text-caption text-grey-6 q-mt-sm">Category relations are saved with the component for parity with the PHP admin; its category form did not use them either.</div>
          </q-tab-panel>

          <!-- ================= SECURITY ================= -->
          <q-tab-panel name="security">
            <div class="row q-col-gutter-md">
              <div class="col-12 col-md-6"><AppSelect v-model="form.securityLevel" label="Security Level" :options="securityLevelOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.securityType" label="Security Check Type" :options="securityTypeOptions" :disable="!canWrite || !form.securityLevel" /></div>
              <div class="col-12 col-md-6"><AppTextField v-model="form.securityCheckName" label="Variable Name" :required="!!form.securityLevel" :v="v$.securityCheckName" :disable="!canWrite || !form.securityLevel" /></div>
              <div class="col-12 col-md-6"><AppTextField v-model="form.securityCheckValue" label="Variable Value" hint="Leave empty to only require that the variable exists" :disable="!canWrite || !form.securityLevel" /></div>
              <div class="col-12"><AppTextField v-model="form.securityDeniedMessage" label="Access Denied Message" type="textarea" autogrow :disable="!canWrite || !form.securityLevel" /></div>
            </div>
            <q-banner dense class="bg-blue-1 text-grey-9 rounded-borders q-mt-md">
              <template #avatar><q-icon name="o_info" color="primary" /></template>
              Visitors pass when the named variable is set (and equals the value, if one is entered). <b>All entries</b> hides each entry's content and shows the message;
              <b>Images/Files only</b> hides just the images, documents and uploads. The storefront has no server session, so "Session" is checked against a cookie of the same name.
            </q-banner>
          </q-tab-panel>
        </q-tab-panels>
      </q-card>

      <div v-if="isCreate" class="row justify-end q-mt-md">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create component" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Layout → Manage Components (PHP components add/edit), with the PHP tabs: Settings, Extra Fields, Extra Category
 * Fields, Associations and Security. The base entry fields (has_* / label_* / help_*) come from the field catalog;
 * the extra slots from the extra-field catalog. Saving refreshes the Layout menu so a renamed/added component shows.
 */
import { ref, computed, onMounted, watch, h, defineComponent, resolveComponent } from 'vue'
import { useRouter } from 'vue-router'
import { QBtn, QSeparator } from 'quasar'
import {
  componentApi, entryOrderOptions, orderDirectionOptions, yesNoOptions, hoursTimezoneOptions, categorySortOptions,
  securityLevelOptions, securityTypeOptions, selectTypeOptions, extraFieldGroups
} from 'modules/layout/api'
import { useLayoutMenuStore } from 'modules/layout/menu'
import { slugify } from 'src/utils/slug'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength, requiredIf } from 'validators'

const router = useRouter()
const perms = usePermissions()
const menu = useLayoutMenuStore()
const canWrite = computed(() => perms.has('Cms.Write'))
const tab = ref('settings')

const enabledOptions = [{ label: 'Enabled', value: true }, { label: 'Disabled', value: false }]
const statusOptions = [{ label: 'Active', value: true }, { label: 'Inactive', value: false }]

// PHP Component Configuration rows, in PHP order. labelled = has Label + Help Text inputs.
const settingRows = [
  { key: 'subtitle', question: 'Has Subtitle?', name: 'Subtitle', labelled: true },
  { key: 'date', question: 'Has Date/Time?', name: 'Date', labelled: true },
  { key: 'date2', question: 'Has Second Date/Time?', name: 'Date 2', labelled: true },
  { key: 'video', question: 'Has Video?', name: 'Video', labelled: true },
  { key: 'image', question: 'Has Image?', name: 'Image', labelled: true },
  { key: 'image2', question: 'Has Second Image?', name: 'Image 2', labelled: true },
  { key: 'url', question: 'Has URL?', name: 'URL', labelled: true },
  { key: 'document', question: 'Has Document?', name: 'Document', labelled: true },
  { key: 'summary', question: 'Has Summary?', name: 'Summary', labelled: true, heading: 'summaryHeading' },
  { key: 'body', question: 'Has Detail?', name: 'Detail', labelled: true, heading: 'bodyHeading' },
  { key: 'email', question: 'Has Email?', name: 'Email', labelled: true },
  { key: 'phone', question: 'Has Phone Number?', name: 'Phone', labelled: true },
  { key: 'address', question: 'Has Address?', note: 'Street address, suite/apt., city, state and zip on the entry form.' },
  { key: 'latLong', question: 'Has latitude and longitude?', note: 'Latitude / longitude inputs on the entry form.' },
  { key: 'tags', question: 'Has tags?', name: 'Tags', labelled: true },
  { key: 'featured', question: 'Has Featured?', name: 'Featured', labelled: true },
  { key: 'category', question: 'Has Categories?', name: 'Categories', labelled: true },
  { key: 'comments', question: 'Has Comments?', note: 'Visitor comments with approval (Comments tab on the entry).' },
  { key: 'seo', question: 'Has SEO?', note: 'SEO tab on the entry form.' },
  { key: 'multiUpload', question: 'Has Multi Upload?', note: 'An "Upload multiple" button on the entries list creates one entry per file.' },
  { key: 'hours', question: 'Has Hour Fields?' }
]

const catalog = ref([])
const extraCatalog = ref({ entry: [], category: [] })
const catalogReady = ref(false)
const components = ref([])

// Catalogs load first; the entity GET waits for them so hydrate always merges over the full slot lists.
const catalogsPromise = Promise.all([componentApi.fieldCatalog(), componentApi.extraFieldCatalog(), componentApi.list()])
  .then(([fields, extras, list]) => {
    catalog.value = fields
    extraCatalog.value = extras
    components.value = list
    catalogReady.value = true
  })

function catalogFields (stored = []) {
  return catalog.value.map((c) => {
    const s = stored.find((f) => f.key === c.key)
    return { key: c.key, enabled: !!s?.enabled, label: s?.label || c.label, help: s?.help || '' }
  })
}
function catalogExtras (list, stored = []) {
  return list.map((c) => {
    const s = stored.find((f) => f.key === c.key)
    return {
      key: c.key, type: c.type, enabled: !!s?.enabled, label: s?.label || c.label, help: s?.help || '',
      selectType: s?.selectType || 'dropdown', options: s?.options || '', showHeading: !!s?.showHeading
    }
  })
}

const emptyField = { key: '', enabled: false, label: '', help: '' }
function fieldOf (key) { return form.fields.find((f) => f.key === key) || emptyField }

// Extra Fields tab groups. Alternative 1–4 and Yes/No 1 are base entry columns (field list); the rest are extra slots.
function buildGroups (extras, slotCatalog, base) {
  const defaultLabel = (key) => slotCatalog.find((c) => c.key === key)?.label || key
  return extraFieldGroups.map((g) => ({
    ...g,
    rows: [
      ...base.filter((b) => b.type === g.type).map((b) => ({ item: fieldOf(b.key), key: b.key, defaultLabel: b.label, type: g.type })),
      ...extras.filter((x) => x.type === g.type).map((x) => ({ item: x, key: x.key, defaultLabel: defaultLabel(x.key), type: g.type }))
    ]
  })).filter((g) => g.rows.length)
}
const entryGroups = computed(() => buildGroups(form.extraFields, extraCatalog.value.entry, [
  { key: 'alt1', type: 'text', label: 'Alternative 1' }, { key: 'alt2', type: 'text', label: 'Alternative 2' },
  { key: 'alt3', type: 'text', label: 'Alternative 3' }, { key: 'alt4', type: 'text', label: 'Alternative 4' },
  { key: 'altYn', type: 'yesno', label: 'Yes/No 1' }
]))
const categoryGroups = computed(() => buildGroups(form.categoryFields, extraCatalog.value.category, []))

const otherComponents = computed(() => components.value.filter((c) => c.id !== entity.value?.id))
// Parent: top-level components other than this one (PHP buildSelect excluded the component itself).
const parentOptions = computed(() => [
  { label: 'No Parent', value: null },
  ...components.value.filter((c) => c.id !== entity.value?.id && !c.parentId).map((c) => ({ label: c.name, value: c.id }))
])

function relatedOf (id) { return form.relatedComponents.find((r) => r.componentId === id) }
function isRelated (id) { return !!relatedOf(id) }
function toggleRelated (id, on) {
  form.relatedComponents = on
    ? [...form.relatedComponents, { componentId: id, isSortable: false }]
    : form.relatedComponents.filter((r) => r.componentId !== id)
}
function toggleCategoryRelated (id, on) {
  form.categoryRelatedComponents = on
    ? [...form.categoryRelatedComponents, id]
    : form.categoryRelatedComponents.filter((x) => x !== id)
}

const componentApiWithMenu = {
  get: async (id) => { await catalogsPromise; return componentApi.get(id) },
  create: async (p) => { const r = await componentApi.create(p); menu.refresh(); return r },
  update: async (id, p) => { const r = await componentApi.update(id, p); menu.refresh(); return r }
}

const extraPayload = (list) => (list || []).map((x) => ({
  key: x.key, enabled: !!x.enabled, label: x.label || null, help: x.help || null,
  selectType: x.type === 'select' ? x.selectType : null, options: x.type === 'select' ? (x.options || null) : null,
  showHeading: !!x.showHeading
}))

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-component-new',
  detailRouteName: 'layout-component-detail',
  entityLabel: 'component',
  api: componentApiWithMenu,
  buildPayload: (f) => ({
    name: f.name,
    alias: slugify(f.alias || f.name),
    nameLabel: f.nameLabel || null,
    menuIcon: f.menuIcon || null,
    fields: (f.fields || []).map((x) => ({ key: x.key, enabled: !!x.enabled, label: x.label || null, help: x.help || null })),
    orderBy: f.orderBy || 'sort',
    orderDescending: !!f.orderDescending,
    isActive: f.isActive,
    parentId: f.parentId || null,
    hoursTimezone: f.hoursTimezone || null,
    extraFields: extraPayload(f.extraFields),
    categoryFields: extraPayload(f.categoryFields),
    relatedComponents: f.relatedComponents || [],
    categoryRelatedComponents: f.categoryRelatedComponents || [],
    sortByCategory: f.sortByCategory || 0,
    securityLevel: f.securityLevel || 0,
    securityType: f.securityType || 'cookie',
    securityCheckName: f.securityCheckName || null,
    securityCheckValue: f.securityCheckValue || null,
    securityDeniedMessage: f.securityDeniedMessage || null
  }),
  empty: {
    name: '', alias: '', nameLabel: '', menuIcon: '', fields: [], orderBy: 'sort', orderDescending: false, isActive: true,
    parentId: null, hoursTimezone: 'America/New_York', extraFields: [], categoryFields: [], relatedComponents: [], categoryRelatedComponents: [],
    sortByCategory: 0, securityLevel: 0, securityType: 'cookie', securityCheckName: '', securityCheckValue: '', securityDeniedMessage: ''
  },
  hydrateForm: (f, e) => {
    f.fields = catalogFields(e.fields || [])
    f.extraFields = catalogExtras(extraCatalog.value.entry, e.extraFields || [])
    f.categoryFields = catalogExtras(extraCatalog.value.category, e.categoryFields || [])
    f.relatedComponents = (e.relatedComponents || []).map((r) => ({ ...r }))
    f.categoryRelatedComponents = [...(e.categoryRelatedComponents || [])]
    f.hoursTimezone = e.hoursTimezone || 'America/New_York'
    f.securityType = e.securityType || 'cookie'
  },
  rules: {
    name: { required, maxLength: maxLength(200) },
    alias: { maxLength: maxLength(150) },
    securityCheckName: { requiredIf: requiredIf(() => !!form.securityLevel), maxLength: maxLength(200) }
  }
})

function resetForCreate () {
  form.fields = catalogFields()
  form.extraFields = catalogExtras(extraCatalog.value.entry)
  form.categoryFields = catalogExtras(extraCatalog.value.category)
}

onMounted(async () => {
  await catalogsPromise
  if (isCreate.value && !form.fields.length) resetForCreate()
})
watch(isCreate, (c) => { if (c && catalogReady.value) resetForCreate() })

/*
 * Extra-field slots grouped as in PHP (Text Fields, WYSIWYGs, Yes/No Selects, Custom Selects, Upload Fields,
 * Plain Text Areas). Each group shows its switched-on slots plus the first one; "Add …" reveals the next.
 */
const ExtraFieldsEditor = defineComponent({
  props: { groups: { type: Array, required: true }, canWrite: Boolean },
  setup (props) {
    const revealed = ref({})
    return () => {
      const AppSelect = resolveComponent('AppSelect')
      const AppTextField = resolveComponent('AppTextField')
      const ro = !props.canWrite
      return props.groups.map((g, gi) => {
        const lastOn = g.rows.reduce((n, r, i) => (r.item.enabled ? i : n), -1)
        const visible = Math.min(g.rows.length, Math.max(lastOn + 1, 1, revealed.value[g.type] || 0))
        const rows = g.rows.slice(0, visible)
        return h('div', { class: 'q-mb-lg', key: g.type }, [
          gi > 0 ? h(QSeparator, { class: 'q-mb-md' }) : null,
          h('div', { class: 'text-subtitle2 q-mb-sm' }, g.title),
          ...rows.map((r) => {
            const it = r.item
            const off = ro || !it.enabled
            const cols = [
              h('div', { class: 'col-12 col-sm-6 col-md-2' }, h(AppSelect, {
                modelValue: it.enabled, label: 'Use?', options: yesNoOptions, disable: ro,
                'onUpdate:modelValue': (v) => { it.enabled = v }
              })),
              h('div', { class: 'col-12 col-sm-6 col-md-3' }, h(AppTextField, {
                modelValue: it.label, label: 'Label', placeholder: r.defaultLabel, disable: off,
                'onUpdate:modelValue': (v) => { it.label = v }
              })),
              h('div', { class: r.type === 'select' || r.type === 'wysiwyg' || r.type === 'textarea' ? 'col-12 col-md-5' : 'col-12 col-md-7' }, h(AppTextField, {
                modelValue: it.help, label: 'Help Text', disable: off,
                'onUpdate:modelValue': (v) => { it.help = v }
              }))
            ]
            if (r.type === 'select') {
              cols.push(h('div', { class: 'col-12 col-md-2' }, h(AppSelect, {
                modelValue: it.selectType, label: 'Type', options: selectTypeOptions, disable: off,
                'onUpdate:modelValue': (v) => { it.selectType = v }
              })))
              cols.push(h('div', { class: 'col-12' }, h(AppTextField, {
                modelValue: it.options, label: 'Options', type: 'textarea', autogrow: true, disable: off,
                hint: 'Format: VALUE, LABEL | VALUE, LABEL',
                'onUpdate:modelValue': (v) => { it.options = v }
              })))
            }
            if (r.type === 'wysiwyg' || r.type === 'textarea') {
              cols.push(h('div', { class: 'col-12 col-md-2' }, h(AppSelect, {
                modelValue: it.showHeading, label: 'Show Heading?', options: yesNoOptions, disable: off,
                'onUpdate:modelValue': (v) => { it.showHeading = v }
              })))
            }
            return h('div', { class: 'row q-col-gutter-md items-start config-row', key: r.key }, [
              h('div', { class: 'col-12 text-caption text-grey-7 q-pb-none' }, r.defaultLabel === r.key ? r.key : r.defaultLabel),
              ...cols
            ])
          }),
          visible < g.rows.length && props.canWrite
            ? h('div', { class: 'row justify-end' }, h(QBtn, {
              flat: true, dense: true, noCaps: true, color: 'primary', icon: 'o_add', label: g.add,
              onClick: () => { revealed.value = { ...revealed.value, [g.type]: visible + 1 } }
            }))
            : null
        ])
      })
    }
  }
})
</script>

<style scoped>
.config-row { margin-bottom: 4px; }
.rel-list { max-height: 320px; overflow-y: auto; }
</style>
