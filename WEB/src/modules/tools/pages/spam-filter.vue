<template>
  <q-page class="app-page">
    <AppListHeader
      title="Spam Filter"
      subtitle="Screens storefront form submissions with Akismet and blocks repeat submissions. Blocked ones are listed below."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Tools' }, { label: 'Spam Filter' }]"
    />

    <q-tabs v-model="tab" dense align="left" class="text-grey-7 q-mb-md" active-color="primary" indicator-color="primary" narrow-indicator>
      <q-tab name="log" icon="o_bug_report" label="Spam log" no-caps />
      <q-tab name="settings" icon="o_settings" label="Settings" no-caps />
    </q-tabs>

    <q-tab-panels v-model="tab" animated keep-alive>
      <q-tab-panel name="log" class="q-pa-none">
        <div class="row q-gutter-sm q-mb-sm items-center">
          <q-input v-model="search" dense outlined debounce="400" placeholder="Search email or IP" style="min-width: 240px" @update:model-value="reload">
            <template #prepend><q-icon name="o_search" /></template>
          </q-input>
          <AppSelect v-model="formFilter" label="Form" :options="[{ label: 'All forms', value: null }, ...spamFormOptions]" style="min-width: 200px" @update:model-value="reload" />
          <q-space />
          <q-btn v-if="canWrite" outline color="negative" no-caps icon="o_delete_sweep" label="Clear log" @click="clearLog" />
        </div>
        <AppDataTable
          page-key="tools-spam-log"
          row-key="id"
          title="Blocked submissions"
          :rows="rows"
          :columns="columns"
          :loading="loading"
          :pagination="pagination"
          show-actions
          @request="onRequest"
          @refresh="refresh"
        >
          <template #body-cell-createdOnUtc="cell"><q-td :props="cell">{{ formatDateTime(cell.row.createdOnUtc) }}</q-td></template>
          <template #body-cell-formType="cell"><q-td :props="cell">{{ formLabel(cell.row.formType) }}</q-td></template>
          <template #body-cell-reason="cell">
            <q-td :props="cell"><q-badge :color="cell.row.reason === 'duplicate' ? 'orange' : 'negative'" :label="cell.row.reason === 'duplicate' ? 'Repeat submission' : 'Akismet'" /></q-td>
          </template>
          <template #actions="{ row }">
            <q-btn flat round dense icon="o_visibility" @click="openEntry(row)"><q-tooltip>Details</q-tooltip></q-btn>
            <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="removeEntry(row)"><q-tooltip>Delete</q-tooltip></q-btn>
          </template>
        </AppDataTable>
      </q-tab-panel>

      <q-tab-panel name="settings" class="q-pa-none">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-7">
            <AppSection title="Filter">
              <q-toggle v-model="form.enabled" label="Spam filter enabled" color="primary" :disable="!canWrite" />
              <div class="text-caption text-grey-6 q-mb-md">{{ settings.blockedLast30Days ?? 0 }} submissions blocked in the last 30 days.</div>
              <AppTextField
                v-model="form.apiKey"
                label="Akismet API key"
                :placeholder="settings.hasApiKey ? `Saved (${settings.apiKeyHint}) — leave blank to keep` : 'Paste your Akismet key'"
                hint="Stored encrypted. Get a key at akismet.com. Without a key only repeat submissions are blocked."
                :disable="!canWrite"
              />
              <div class="row q-gutter-sm q-mb-md">
                <q-btn outline color="primary" no-caps icon="o_verified" label="Check key" :loading="verifying" @click="verify" />
                <q-btn v-if="settings.hasApiKey && canWrite" flat color="negative" no-caps label="Remove saved key" @click="removeKey" />
              </div>
              <AppTextField v-model="form.duplicateWindowMinutes" type="number" label="Block repeat submissions for (minutes)"
                hint="A blocked email + IP is blocked again within this window without asking Akismet. 0 turns it off." :disable="!canWrite" />
            </AppSection>
          </div>
          <div class="col-12 col-md-5">
            <AppSection title="Forms to screen">
              <q-option-group v-model="form.forms" type="checkbox" :options="spamFormOptions" :disable="!canWrite" />
              <div class="text-caption text-grey-6 q-mt-sm">If Akismet cannot be reached the submission is allowed and a warning is logged.</div>
            </AppSection>
          </div>
        </div>
        <div v-if="canWrite" class="row justify-end">
          <q-btn unelevated color="primary" no-caps icon="o_save" label="Save settings" :loading="saving" @click="saveSettings" />
        </div>
      </q-tab-panel>
    </q-tab-panels>

    <q-dialog v-model="entryOpen">
      <q-card style="min-width: 420px; max-width: 720px">
        <q-card-section class="row items-center">
          <div class="text-h6">Blocked submission</div>
          <q-space />
          <q-btn flat round dense icon="o_close" v-close-popup />
        </q-card-section>
        <q-card-section v-if="entry">
          <div class="text-caption text-grey-7 q-mb-sm">
            {{ formatDateTime(entry.createdOnUtc) }} · {{ formLabel(entry.formType) }} · IP {{ entry.ipAddress || '—' }}
          </div>
          <q-markup-table flat dense bordered>
            <tbody>
              <tr v-for="(v, k) in entry.fields || {}" :key="k">
                <td class="text-grey-7" style="width: 30%">{{ k }}</td>
                <td style="white-space: pre-wrap; word-break: break-word">{{ v ?? '' }}</td>
              </tr>
            </tbody>
          </q-markup-table>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup>
/* Tools → Spam Filter (PHP /echo/spam-log + the spam-protect package), log and settings. */
import { ref, reactive, computed, onMounted } from 'vue'
import { spamFilterApi, spamFormOptions, formatDateTime, itemsOf } from 'modules/tools/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Settings.Write'))
const tab = ref('log')

// ---- log ----
const columns = [
  { name: 'createdOnUtc', label: 'Date', field: 'createdOnUtc', align: 'left' },
  { name: 'email', label: 'Email', field: 'email', align: 'left' },
  { name: 'ipAddress', label: 'IP address', field: 'ipAddress', align: 'left' },
  { name: 'formType', label: 'Form', field: 'formType', align: 'left' },
  { name: 'reason', label: 'Reason', field: 'reason', align: 'center' }
]
const rows = ref([])
const loading = ref(false)
const search = ref('')
const formFilter = ref(null)
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0 })

function formLabel (v) { return spamFormOptions.find((o) => o.value === v)?.label || v }

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const res = await spamFilterApi.log({ page: p.page, pageSize: p.rowsPerPage, search: search.value || undefined, formType: formFilter.value || undefined })
    rows.value = itemsOf(res)
    pagination.value = { ...p, rowsNumber: res?.totalCount ?? rows.value.length }
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
}
function onRequest (props) { fetch(props) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }
function refresh () { fetch() }

const entryOpen = ref(false)
const entry = ref(null)
async function openEntry (row) {
  entry.value = null
  entryOpen.value = true
  try { entry.value = await spamFilterApi.entry(row.id) } catch (err) { notify.error(getApiErrorMessage(err)); entryOpen.value = false }
}
async function removeEntry (row) {
  if (!(await deleteConfirmation('this log entry'))) return
  try { await spamFilterApi.removeEntry(row.id); refresh() } catch (err) { notify.error(getApiErrorMessage(err)) }
}
async function clearLog () {
  if (!(await deleteConfirmation('every entry in the spam log'))) return
  try {
    const res = await spamFilterApi.clearLog(0)
    notify.success(`${res.removed} entries removed`)
    reload()
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

// ---- settings ----
const settings = ref({})
const form = reactive({ enabled: false, apiKey: '', duplicateWindowMinutes: 1, forms: [] })
const saving = ref(false)
const verifying = ref(false)

function hydrate (s) {
  settings.value = s
  Object.assign(form, { enabled: s.enabled, apiKey: '', duplicateWindowMinutes: s.duplicateWindowMinutes, forms: [...(s.forms || [])] })
}
async function loadSettings () {
  try { hydrate(await spamFilterApi.settings()) } catch (err) { notify.error(getApiErrorMessage(err)) }
}
async function saveSettings (overrideKey) {
  saving.value = true
  try {
    hydrate(await spamFilterApi.saveSettings({
      enabled: form.enabled,
      apiKey: overrideKey !== undefined ? overrideKey : (form.apiKey ? form.apiKey : null),
      duplicateWindowMinutes: Number(form.duplicateWindowMinutes) || 0,
      forms: form.forms
    }))
    notify.success('Spam filter settings saved')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { saving.value = false }
}
function removeKey () { saveSettings('') }
async function verify () {
  verifying.value = true
  try {
    const res = await spamFilterApi.verifyKey(form.apiKey)
    if (res.valid) notify.success('Akismet accepted the key')
    else notify.error('Akismet rejected the key for this site URL')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { verifying.value = false }
}

onMounted(() => { fetch(); loadSettings() })
</script>
