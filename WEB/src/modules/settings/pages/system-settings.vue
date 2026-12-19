<template>
  <q-page class="app-page">
    <AppListHeader
      :title="pageTitle"
      :subtitle="pageSubtitle"
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: pageTitle }]"
      class="q-mb-lg"
    >
      <template #actions>
        <div class="row items-start q-gutter-sm">
          <AppSelect
            v-if="multiStore"
            v-model="storeId"
            :options="storeOptions"
            style="min-width: 220px"
            @update:model-value="load"
          />
          <q-btn
            v-if="isSuperAdmin"
            outline
            no-caps
            color="primary"
            :icon="editMode ? 'o_check' : 'o_edit_note'"
            :label="editMode ? 'Done editing' : 'Edit settings'"
            @click="editMode = !editMode"
          />
          <q-btn v-if="isSuperAdmin" unelevated no-caps color="primary" icon="o_add" label="Add new setting" @click="onAdd" />
        </div>
      </template>
    </AppListHeader>

    <q-inner-loading :showing="loading" color="primary" />

    <template v-if="!loading">
      <AppSection v-if="!settings.length">
        <div class="text-body2 text-muted q-pa-md text-center">
          No {{ isGlobal ? 'global' : 'system' }} settings yet.<span v-if="isSuperAdmin"> Use "Add new setting" to create one.</span>
        </div>
      </AppSection>

      <template v-else>
        <q-banner v-if="storeId" dense rounded class="bg-blue-1 text-blue-10 q-mb-md">
          Values marked <b>Default</b> come from "All stores". Changing one and saving creates this store's own value;
          <b>Reset</b> returns it to the default.
        </q-banner>
        <q-tabs v-if="tabs.length > 1" v-model="activeTab" dense align="left" no-caps active-color="primary" indicator-color="primary" class="q-mb-lg">
          <q-tab v-for="t in tabs" :key="t" :name="t" :label="t" />
        </q-tabs>

        <q-card v-for="g in groupsOfTab" :key="g.name" flat bordered class="q-mb-lg" :style="{ borderLeft: `4px solid ${g.color}` }">
          <div :class="['system-group-header', 'text-white', 'bg-' + groupColorClass(g.color)]">{{ g.name }}</div>
          <q-card-section>
          <div class="row q-col-gutter-md q-mt-xs">
            <div v-for="s in g.items" :key="s.id" :class="s.size === 'full' ? 'col-12 col-md-6' : 'col-12 col-md-4'">
              <div class="row items-center no-wrap">
                <div class="col text-body2 text-weight-medium q-mb-sm">
                  {{ s.name }}
                  <q-icon v-if="s.restricted" name="o_lock" size="16px" color="grey-7" class="q-ml-xs">
                    <q-tooltip>Restricted: only a SuperAdmin can change this value</q-tooltip>
                  </q-icon>
                  <q-badge v-if="s.linkedTo" outline color="teal-7" :label="'Same as ' + s.linkedTo" class="q-ml-xs" />
                  <q-badge v-else-if="storeId && s.inherited" outline color="grey-7" label="Default" class="q-ml-xs" />
                  <q-badge v-else-if="storeId && s.overridesDefault" color="primary" label="This store" class="q-ml-xs" />
                </div>
                <q-btn
                  v-if="storeId && s.overridesDefault && canWrite && !s.readOnly"
                  flat dense no-caps size="sm" color="primary" icon="o_restart_alt" label="Reset"
                  :disable="saving"
                  @click="resetToDefault(s)"
                ><q-tooltip>Use the "All stores" value again</q-tooltip></q-btn>
                <div v-if="editMode" class="row no-wrap">
                  <q-btn flat round dense size="sm" icon="o_edit" @click="onEdit(s)"><q-tooltip>Edit definition</q-tooltip></q-btn>
                  <q-btn flat round dense size="sm" icon="o_delete" color="negative" @click="onDelete(s)"><q-tooltip>Delete</q-tooltip></q-btn>
                </div>
              </div>
              <AppSelect
                v-if="s.type === 'select'"
                v-model="values[s.code]"
                :options="s.options.map((o) => ({ label: o.label, value: o.value }))"
                clearable
                :hint="s.helper || undefined"
                :disable="!canWrite || s.readOnly"
              />
              <AppTextField
                v-else
                v-model="values[s.code]"
                :type="s.type === 'area' ? 'textarea' : 'text'"
                :autogrow="s.type === 'area'"
                :hint="s.helper || undefined"
                :disable="!canWrite || s.readOnly"
              />
              <div v-if="editMode" class="text-caption text-muted">Code: {{ s.code }} · Sort {{ s.sort }}</div>
            </div>
          </div>
          </q-card-section>
        </q-card>

        <div class="row justify-end q-gutter-sm q-mb-lg">
          <q-btn flat no-caps label="Reset" :disable="!dirty || saving" @click="reset" />
          <q-btn unelevated color="primary" no-caps label="Save settings" :loading="saving" :disable="!canWrite || !dirty" @click="save" />
        </div>
      </template>
    </template>

    <AppFormDrawer
      v-model="drawerOpen"
      :title="editing ? 'Edit setting' : 'New setting'"
      :saving="drawerSaving"
      :default-width="820"
      :min-width="480"
      :max-width="1100"
      width-key="system-settings-drawer-width"
      @submit="onSubmit"
      @cancel="drawerOpen = false"
    >
      <div class="q-gutter-y-sm">
        <div class="text-caption text-muted">Scope: {{ scopeLabel }}</div>
        <div class="row q-col-gutter-sm">
          <div class="col-12 col-sm-4"><AppTextField v-model="form.name" label="Name" required :v="v$.name" maxlength="100" /></div>
          <div class="col-12 col-sm-4"><AppTextField v-model="form.code" label="Code" required :v="v$.code" maxlength="100" hint="No spaces, lowercase and underscores only" /></div>
          <div class="col-12 col-sm-4"><AppSelect v-model="form.type" label="Type" :options="systemSettingTypeOptions" /></div>
        </div>
        <AppTextField
          v-if="form.type === 'select'"
          v-model="form.optionsSelect"
          label="Select configuration"
          type="textarea"
          autogrow
          required
          :v="v$.optionsSelect"
          hint="Format options: VALUE, LABEL | VALUE, LABEL"
        />
        <template v-if="!isGlobal">
          <div class="row q-col-gutter-sm">
            <div class="col-6"><AppSelect v-model="form.tab" label="Add to tab" :options="tabOptions" clearable /></div>
            <div class="col-6"><AppTextField v-model="form.newTab" label="Create new tab" maxlength="100" hint="Overrides the selected tab" /></div>
          </div>
          <div v-if="v$.tabName.$error" class="text-negative text-caption">Choose a tab or create a new one.</div>
        </template>
        <div class="row q-col-gutter-sm">
          <div class="col-6"><AppSelect v-model="form.group" label="Add to group" :options="groupOptions" clearable /></div>
          <div class="col-6"><AppTextField v-model="form.newGroup" label="Create new group" maxlength="100" hint="Overrides the selected group" /></div>
        </div>
        <div v-if="v$.groupName.$error" class="text-negative text-caption">Choose a group or create a new one.</div>
        <div class="row q-col-gutter-sm">
          <div class="col-12 col-sm-4">
            <AppSelect
              v-model="form.groupColor"
              label="Group color"
              :options="systemSettingGroupColors.map((c) => ({ label: c.label, value: c.value }))"
              hint="The first item in a group sets the group's colour."
            />
          </div>
          <div class="col-6 col-sm-4"><AppSelect v-model="form.size" label="Field size" :options="systemSettingSizeOptions" /></div>
          <div class="col-6 col-sm-4"><AppTextField v-model="form.sort" label="Sort number" type="number" /></div>
        </div>
        <AppTextField v-model="form.helper" label="Helper text" maxlength="500" />
        <q-toggle
          v-model="form.restricted"
          label="Restricted (only a SuperAdmin can change the value)"
          color="primary"
        />
        <AppTextField
          v-if="!editing"
          v-model="form.value"
          label="Initial value"
          :type="form.type === 'area' ? 'textarea' : 'text'"
          :autogrow="form.type === 'area'"
        />
      </div>
    </AppFormDrawer>
  </q-page>
</template>

<script setup>
/*
 * System Settings (PHP Settings -> System, table settings_system) and, with the route prop scope="global",
 * Global Settings (PHP Settings -> Global, settings_global: default SEO, contact emails, scripts, GA, image
 * size, robots.txt, social URLs). Every setting is defined in the UI:
 * label, code, type (text / text area / dropdown), tab, group + colour, helper, half/full width and sort.
 * Values save per scope: "All stores" (defaults) or one store, whose rows override the defaults.
 * Anyone with Settings access can change values; adding, editing and deleting definitions is SuperAdmin
 * only, as on the old site. Restricted values are read-only for everyone but a SuperAdmin; global rows
 * "linked" to another page (social links → Branding, robots.txt → SEO) save through to it.
 */
import { ref, reactive, computed, watch, onMounted } from 'vue'
import useVuelidate from '@vuelidate/core'
import {
  systemSettingsApi,
  globalSettingsApi,
  systemSettingTypeOptions,
  systemSettingSizeOptions,
  systemSettingGroupColors
} from 'modules/settings/system-settings-api'
import { storeApi } from 'modules/stores/api'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { useAuthStore } from 'stores/auth'
import { useStoreMode } from 'composables/useStoreMode'
import { getApiErrorMessage } from 'services/api'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { confirmation } from 'dialogs/confirmation'
import { required, maxLength, helpers } from 'validators'

const props = defineProps({
  // 'system' = Settings → System, 'global' = Settings → Global (same engine, different rows).
  scope: { type: String, default: 'system' }
})
const isGlobal = computed(() => props.scope === 'global')
const settingsApi = computed(() => (isGlobal.value ? globalSettingsApi : systemSettingsApi))
const pageTitle = computed(() => (isGlobal.value ? 'Global Settings' : 'System Settings'))
const pageSubtitle = computed(() => (isGlobal.value
  ? 'Default SEO, contact emails, global scripts, Google Analytics, image size, robots.txt and social links for the website.'
  : 'Field labels, helper text and hide switches for the Pages (Content tab), Marketing Panels and CTAs (Marketing tab) editors, plus any custom settings.'))
const noun = computed(() => (isGlobal.value ? 'Global' : 'System'))

const { has } = usePermissions()
// Single-store mode: no store picker; values save as the "All stores" defaults the one store uses.
const { multiStore } = useStoreMode()
const notify = useNotify()
const auth = useAuthStore()
const canWrite = computed(() => has(Permissions.SettingsWrite))
const isSuperAdmin = computed(() => (auth.roles || []).includes('SuperAdmin'))

const loading = ref(true)
const saving = ref(false)
const editMode = ref(false)
const settings = ref([])
const values = ref({})
const original = ref({})
const activeTab = ref(null)
const storeId = ref(null)
const stores = ref([])

const storeOptions = computed(() => [
  { label: 'All stores (default)', value: null },
  ...stores.value.map((s) => ({ label: s.name, value: s.id }))
])
const scopeLabel = computed(() => {
  // Editing an inherited row edits the shared "All stores" definition (store overrides follow it).
  if (editing.value && !editing.value.storeId) return 'All stores (default) — store overrides follow this definition'
  return storeOptions.value.find((o) => o.value === storeId.value)?.label || 'All stores (default)'
})

const tabs = computed(() => [...new Set(settings.value.map((s) => s.tab))])
const groupsOfTab = computed(() => {
  const groups = []
  for (const s of settings.value.filter((x) => x.tab === activeTab.value)) {
    let g = groups.find((x) => x.name === s.group)
    if (!g) {
      g = { name: s.group, color: s.groupColor || '', items: [] } // first item sets the colour
      groups.push(g)
    }
    g.items.push(s)
  }
  return groups
})
const changedCodes = computed(() =>
  Object.keys(values.value).filter((code) => (values.value[code] ?? '') !== (original.value[code] ?? ''))
)
const dirty = computed(() => changedCodes.value.length > 0)

function groupColorClass (value) {
  return (systemSettingGroupColors.find((c) => c.value === (value || '')) || systemSettingGroupColors[0]).color
}

function apply (list) {
  settings.value = list || []
  const v = {}
  for (const s of settings.value) v[s.code] = s.value ?? ''
  values.value = v
  original.value = { ...v }
  if (!tabs.value.includes(activeTab.value)) activeTab.value = tabs.value[0] || null
}

function reset () {
  values.value = { ...original.value }
}

async function load () {
  loading.value = true
  try {
    apply(await settingsApi.value.list(storeId.value))
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function loadStores () {
  try {
    const result = await storeApi.list({ page: 1, pageSize: 200 })
    stores.value = Array.isArray(result) ? result : result?.items || []
  } catch {
    stores.value = []
  }
}

async function save () {
  saving.value = true
  try {
    const changed = {}
    for (const code of changedCodes.value) changed[code] = values.value[code] ?? ''
    apply(await settingsApi.value.saveValues(storeId.value, changed))
    notify.success(`${noun.value} settings updated successfully.`)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function resetToDefault (s) {
  if (dirty.value && !(await confirmation({
    title: `Reset “${s.name}”?`,
    message: 'Unsaved changes on this page will be lost.'
  }))) return
  saving.value = true
  try {
    apply(await settingsApi.value.resetValue(storeId.value, s.code))
    notify.success(`“${s.name}” now uses the All stores value.`)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

// ---- Definition drawer (SuperAdmin) ----
const drawerOpen = ref(false)
const drawerSaving = ref(false)
const editing = ref(null)
const EMPTY = {
  name: '', code: '', type: 'field', optionsSelect: '', tab: null, newTab: '', group: null, newGroup: '',
  groupColor: '', helper: '', size: 'half', sort: 0, value: '', restricted: false
}
const form = reactive({ ...EMPTY })
const tabOptions = computed(() => tabs.value.map((t) => ({ label: t, value: t })))
const groupOptions = computed(() => [...new Set(settings.value.map((s) => s.group))].map((g) => ({ label: g, value: g })))

const formState = computed(() => ({
  ...form,
  tabName: isGlobal.value ? 'Global' : ((form.newTab || '').trim() || form.tab || ''),
  groupName: (form.newGroup || '').trim() || form.group || ''
}))
const rules = {
  name: { required, maxLength: maxLength(100) },
  code: {
    required,
    maxLength: maxLength(100),
    format: helpers.withMessage('Lowercase letters, digits and underscores only', (v) => !v || /^[a-z0-9_]+$/.test(v))
  },
  optionsSelect: {
    needed: helpers.withMessage('Add at least one option', (v) => form.type !== 'select' || !!(v || '').trim())
  },
  tabName: { required },
  groupName: { required }
}
const v$ = useVuelidate(rules, formState)

let lastAutoCode = ''
function codify (value) {
  return (value || '').toString().trim().toLowerCase().replace(/[^a-z0-9]+/g, '_').replace(/^_+|_+$/g, '')
}
watch(() => form.name, (name) => {
  if (!editing.value && (!form.code || form.code === lastAutoCode)) {
    lastAutoCode = codify(name)
    form.code = lastAutoCode
  }
})

function onAdd () {
  editing.value = null
  Object.assign(form, EMPTY, { tab: activeTab.value })
  lastAutoCode = ''
  v$.value.$reset()
  drawerOpen.value = true
}

function onEdit (s) {
  editing.value = s
  Object.assign(form, EMPTY, {
    name: s.name,
    code: s.code,
    type: s.type,
    optionsSelect: s.optionsSelect || '',
    tab: s.tab,
    group: s.group,
    groupColor: s.groupColor || '',
    helper: s.helper || '',
    size: s.size,
    sort: s.sort ?? 0,
    restricted: !!s.restricted
  })
  v$.value.$reset()
  drawerOpen.value = true
}

async function onSubmit () {
  if (!(await v$.value.$validate())) {
    notify.warning('Fill in the required fields')
    return
  }
  const payload = {
    name: form.name.trim(),
    code: form.code.trim(),
    type: form.type,
    optionsSelect: form.type === 'select' ? form.optionsSelect : null,
    tab: formState.value.tabName,
    group: formState.value.groupName,
    groupColor: form.groupColor || null,
    helper: form.helper || null,
    size: form.size,
    sort: parseInt(form.sort, 10) || 0,
    restricted: !!form.restricted
  }
  drawerSaving.value = true
  try {
    if (editing.value) {
      await settingsApi.value.update(editing.value.id, payload)
      notify.success(`${noun.value} setting updated successfully.`)
    } else {
      await settingsApi.value.create({ ...payload, storeId: storeId.value, value: form.value || null })
      notify.success(`${noun.value} setting added successfully.`)
    }
    drawerOpen.value = false
    activeTab.value = payload.tab
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    drawerSaving.value = false
  }
}

async function onDelete (s) {
  if (!(await deleteConfirmation(`the "${s.name}" setting`))) return
  try {
    await settingsApi.value.remove(s.id)
    notify.success(`${noun.value} setting deleted successfully.`)
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

onMounted(() => {
  loadStores()
  load()
})

// System and Global share this component: switching between them reuses the instance, so reload.
watch(() => props.scope, () => {
  editMode.value = false
  activeTab.value = null
  load()
})
</script>

<style scoped>
.system-group-header {
  padding: 6px 16px;
  font-weight: 400;
  display: inline;
  border-radius: 10px !important;
  margin-top: 20px !important;
  position: absolute;
  top: -35px;
}

</style>
