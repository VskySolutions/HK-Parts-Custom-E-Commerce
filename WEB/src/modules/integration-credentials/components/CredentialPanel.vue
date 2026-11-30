<template>
  <div>
    <PanelHeader :item="item">
      <template #actions>
        <q-btn flat color="primary" icon="o_refresh" no-caps :loading="loading" @click="load" />
        <q-btn
          v-if="canWrite"
          unelevated
          color="primary"
          icon="o_add"
          :label="`Add ${item.label}`"
          no-caps
          @click="onAdd"
        />
      </template>
    </PanelHeader>

    <AppDataTable
      :page-key="`integration-credentials-${item.key}`"
      row-key="id"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      :no-data-label="`No ${item.label} credentials yet.`"
      @request="onRequest"
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="onEdit(cell.row)">{{ cell.row.name }}</a>
        </q-td>
      </template>

      <template #body-cell-active="cell">
        <q-td :props="cell" class="text-center">
          <q-badge :color="cell.row.active ? 'positive' : 'grey-5'" :label="cell.row.active ? 'Active' : 'Inactive'" />
        </q-td>
      </template>

      <template #body-cell-isProduction="cell">
        <q-td :props="cell" class="text-center">
          <q-badge
            :color="cell.row.isProduction ? 'blue-7' : 'orange-7'"
            :label="cell.row.isProduction ? 'Production' : 'Sandbox'"
            outline
          />
        </q-td>
      </template>

      <template #body-cell-transactionFeePercent="cell">
        <q-td :props="cell" class="text-right">
          {{ cell.row.transactionFeePercent != null ? cell.row.transactionFeePercent + '%' : '—' }}
        </q-td>
      </template>

      <template #body-cell-updatedOnUtc="cell">
        <q-td :props="cell">{{ $datetime(cell.row.updatedOnUtc) }}</q-td>
      </template>

      <template #actions="{ row }">
        <q-btn
          v-if="canWrite"
          flat round dense
          :icon="row.active ? 'o_toggle_on' : 'o_toggle_off'"
          :color="row.active ? 'positive' : 'grey-6'"
          :loading="togglingId === row.id"
          @click="onToggleActive(row)"
        >
          <q-tooltip>{{ row.active ? 'Set inactive' : 'Set active' }}</q-tooltip>
        </q-btn>
        <q-btn v-if="canWrite && item.testable" flat round dense icon="o_science" :loading="testingId === row.id" @click="onTest(row)">
          <q-tooltip>{{ item.testLabel || 'Test rates' }}</q-tooltip>
        </q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_tune" @click="onEdit(row)">
          <q-tooltip>Edit</q-tooltip>
        </q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)">
          <q-tooltip>Delete</q-tooltip>
        </q-btn>
      </template>
    </AppDataTable>

    <AppFormDrawer
      v-model="drawer"
      :title="`${editingId ? 'Edit' : 'Add'} ${item.label} credential`"
      :saving="saving"
      submit-label="Save"
      :default-width="item.drawerWidth || 460"
      :max-width="Math.max(720, item.drawerWidth || 0)"
      :width-key="item.drawerWidth ? `formDrawerWidth.${item.key}` : undefined"
      @submit="onSave"
    >
      <div class="q-gutter-y-sm">
        <AppTextField
          v-model="form.name"
          label="Name"
          required
          :rules="[requiredRule]"
          placeholder="e.g. Live account"
          maxlength="200"
        />

        <div class="row q-col-gutter-md">
          <div class="col-12 col-sm-6">
            <AppFieldLabel label="Active" />
            <q-toggle v-model="form.active" :label="form.active ? 'Used at runtime' : 'Not used'" color="positive" />
          </div>
          <!-- Legacy "Test Mode" wording for providers that ask for it: on = sandbox (isProduction false). -->
          <div v-if="item.testModeToggle" class="col-12 col-sm-6">
            <AppFieldLabel label="Test Mode" />
            <q-toggle
              :model-value="!form.isProduction"
              :label="form.isProduction ? 'Off (live)' : 'On (sandbox)'"
              color="orange-7"
              @update:model-value="(v) => { form.isProduction = !v }"
            />
          </div>
          <!-- Environment that follows the URL (item.productionHost): shown, not chosen. -->
          <div v-else-if="!item.noEnvironment && item.productionHost" class="col-12 col-sm-6">
            <AppFieldLabel label="Environment" />
            <div class="q-pt-sm">
              <q-badge
                outline
                :color="isProductionUrl ? 'blue-7' : 'orange-7'"
                :label="isProductionUrl ? 'Production' : 'Sandbox'"
              />
              <span class="text-caption text-grey-6 q-ml-sm">From the Service URL</span>
            </div>
          </div>
          <div v-else-if="!item.noEnvironment" class="col-12 col-sm-6">
            <AppFieldLabel label="Environment" />
            <q-toggle v-model="form.isProduction" :label="form.isProduction ? 'Production' : 'Sandbox'" color="blue-7" />
          </div>
        </div>

        <q-separator class="q-my-sm" />

        <!-- Fields with `col: 'half' | 'third'` share a row on a wide drawer (short numbers, selects). -->
        <div class="row q-col-gutter-md">
        <div v-for="field in visibleFields" :key="field.key" :class="fieldCol(field)">
          <template v-if="field.type === 'toggle'">
            <q-toggle v-model="form.fields[field.key]" :label="field.label" color="primary" />
          </template>
          <!-- Links only (e.g. Square "Authenticate to Sandbox / Production"): {field} in an href is filled from the form. -->
          <div v-else-if="field.type === 'links'">
            <div class="text-caption text-grey-8 q-mb-xs">{{ field.label }}</div>
            <div class="row q-gutter-sm">
              <q-btn
                v-for="link in field.links"
                :key="link.label"
                outline
                no-caps
                color="primary"
                icon-right="o_open_in_new"
                :label="link.label"
                :href="linkHref(link.href)"
                :disable="!linkHref(link.href)"
                target="_blank"
                rel="noopener"
              />
            </div>
          </div>
          <AppSelect
            v-else-if="field.type === 'select' || field.type === 'multiselect'"
            :model-value="form.fields[field.key]"
            @update:model-value="onSelectChange(field, $event)"
            :label="field.label"
            :options="fieldOptions(field)"
            :multiple="field.type === 'multiselect'"
            :use-chips="field.type === 'multiselect'"
            :required="!!field.required || (!!field.requiredWhenActive && form.active)"
            :error="!!fieldError(field)"
            :error-message="fieldError(field) || undefined"
          />
          <!-- "Ship to applicable countries": All / Specific. Not sent; it decides whether the country list is. -->
          <AppSelect
            v-else-if="field.type === 'countryScope'"
            :model-value="form.fields[field.key]"
            @update:model-value="(v) => { form.fields[field.key] = v; if (v === 'all' && field.countriesKey) form.fields[field.countriesKey] = [] }"
            :label="field.label"
            :options="COUNTRY_SCOPE_OPTIONS"
            emit-value
            map-options
          />
          <AppSelect
            v-else-if="field.type === 'countries'"
            :model-value="form.fields[field.key]"
            @update:model-value="(v) => onCountriesPicked(field, v)"
            :label="field.label"
            :options="countryFilter[field.key] || countryOptions"
            multiple
            use-chips
            use-input
            emit-value
            map-options
            input-debounce="0"
            :required="!isCountryPickerOff(field)"
            :placeholder="isCountryPickerOff(field) ? 'All countries (pick to limit)' : undefined"
            :error="!!fieldError(field)"
            :error-message="fieldError(field) || undefined"
            @filter="(val, update) => filterCountries(field.key, val, update)"
          />
          <AppSelect
            v-else-if="field.type === 'tags'"
            v-model="form.fields[field.key]"
            :label="field.label"
            multiple
            use-chips
            use-input
            hide-dropdown-icon
            new-value-mode="add-unique"
            input-debounce="0"
            :placeholder="field.placeholder || ''"
            @new-value="(val, done) => done(String(val).trim().toUpperCase(), 'add-unique')"
          />
          <AppTextField
            v-else
            v-model="form.fields[field.key]"
            :label="field.label"
            :required="isRequired(field)"
            :rules="fieldRules(field)"
            :type="fieldInputType(field)"
            :placeholder="writeOnlyPlaceholder(field)"
            autocomplete="new-password"
          >
            <template v-if="field.secret" #append>
              <q-icon
                :name="reveal[field.key] ? 'o_visibility_off' : 'o_visibility'"
                class="cursor-pointer"
                @click="reveal[field.key] = !reveal[field.key]"
              />
            </template>
          </AppTextField>

          <!-- One line per environment: these are URLs to read and copy, and a single run-on line of them
               is neither. -->
          <div v-if="field.writeOnly && editingId" class="text-caption text-grey-7 q-mt-xs">
            {{ masked[field.key]
              ? `Stored: ${masked[field.key]}. Leave blank to keep it.`
              : (field.required ? 'Not stored, or unreadable on this server. Enter it to save.' : 'Not set.') }}
          </div>
          <div v-if="field.hints?.length" class="text-caption text-grey-6 q-mt-xs">
            <div v-for="hint in field.hints" :key="hint">{{ hint }}</div>
          </div>
        </div>
        </div>

        <div class="text-caption text-grey-6 q-mt-sm">
          Setting a credential Active deactivates any other {{ item.label }} credential — the runtime uses the single active row.
        </div>
      </div>
    </AppFormDrawer>

    <q-dialog v-model="testDialog">
      <q-card style="min-width: 360px; max-width: 560px; width: 100%">
        <q-card-section class="text-h6">{{ item.label }} test — {{ testResult?.name }}</q-card-section>
        <!-- Payment gateway test (e.g. Authorize.Net authenticateTestRequest): connected, or the gateway's error. -->
        <q-card-section v-if="testResult && 'connected' in testResult" class="q-pt-none">
          <div v-if="testResult.connected" class="text-positive text-weight-medium">
            Connected<span v-if="testResult.environment"> to {{ testResult.environment }}</span>
          </div>
          <div v-else class="text-negative">
            {{ testResult.code ? `${testResult.code}: ` : '' }}{{ testResult.message || 'Authentication failed.' }}
          </div>
          <div class="text-caption text-grey-7 q-mt-xs">{{ testResult.elapsedMs }} ms</div>
          <!-- Square "View Locations": the account's locations, to copy the Location ID from. -->
          <template v-if="testResult.connected && Array.isArray(testResult.locations)">
            <div v-if="testResult.connected && testResult.message" class="text-warning q-mt-sm">{{ testResult.message }}</div>
            <div class="text-subtitle2 q-mt-md q-mb-xs">Locations</div>
            <div v-if="!testResult.locations.length" class="text-grey-7">No locations on this account.</div>
            <q-list dense bordered separator class="rounded-borders">
              <q-item v-for="loc in testResult.locations" :key="loc.id">
                <q-item-section>
                  <q-item-label class="text-weight-medium">{{ loc.name || loc.id }}</q-item-label>
                  <q-item-label caption>{{ [loc.address, loc.currency, loc.status].filter(Boolean).join(' · ') }}</q-item-label>
                  <q-item-label caption class="text-mono">ID: {{ loc.id }}</q-item-label>
                </q-item-section>
                <q-item-section side>
                  <q-btn flat dense round icon="o_content_copy" @click="copyText(loc.id)"><q-tooltip>Copy Location ID</q-tooltip></q-btn>
                </q-item-section>
              </q-item>
            </q-list>
          </template>
        </q-card-section>
        <q-card-section v-else-if="testResult" class="q-pt-none">
          <div v-if="!testResult.tokenOk" class="text-negative">
            Authentication failed: {{ testResult.tokenError }}
          </div>
          <template v-else>
            <div v-if="testResult.tokenValidUntil" class="text-caption text-positive q-mb-sm">
              Token OK — valid until {{ $datetime(testResult.tokenValidUntil) }}
            </div>
            <div v-for="group in testGroups" :key="group.title" class="q-mb-md">
              <div class="text-subtitle2 q-mb-xs">{{ group.title }}</div>
              <div v-if="!group.lines.length" class="text-grey-7">No services allowed.</div>
              <div v-for="(line, i) in group.lines" :key="i" class="row no-wrap q-py-xs">
                <div class="col">{{ line.service }}</div>
                <div v-if="line.price != null" class="text-weight-medium">${{ Number(line.price).toFixed(2) }}</div>
                <div v-else class="text-negative text-caption" style="max-width: 60%">{{ line.error }}</div>
              </div>
            </div>
          </template>
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Close" color="primary" v-close-popup />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
/*
 * CredentialPanel: the right-hand pane for a credential-kind integration. Lists that integration's rows
 * (secrets never shown in the grid) and edits them via a form drawer whose fields come from the item
 * metadata. Reloads whenever the selected integration changes.
 */
import { ref, reactive, computed, watch } from 'vue'
import { integrationCredentialApi } from 'modules/integration-credentials/api'
import { customerGroupApi } from 'modules/customer-groups/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import AppDataTable from 'components/common/AppDataTable.vue'
import AppFormDrawer from 'components/common/AppFormDrawer.vue'
import AppTextField from 'components/common/AppTextField.vue'
import AppFieldLabel from 'components/common/AppFieldLabel.vue'
import AppSelect from 'components/common/AppSelect.vue'
import PanelHeader from 'modules/integration-credentials/components/PanelHeader.vue'
import { useAddress } from 'composables/useAddress'

const props = defineProps({
  item: { type: Object, required: true }
})

const notify = useNotify()

// Copy a value (e.g. a Square Location ID) to the clipboard.
async function copyText (text) {
  try {
    await navigator.clipboard.writeText(text)
    notify.success('Copied')
  } catch (e) {
    notify.error('Copy failed: select and copy it instead.')
  }
}
const { has } = usePermissions()
const canWrite = computed(() => has(Permissions.CredentialsWrite))

// Only the integrations that actually have an endpoint to choose declare a baseUrl field — the rest would
// show a column they can never fill.
const hasBaseUrl = computed(() => (props.item.fields || []).some((f) => f.key === 'baseUrl'))

// Payment gateways carry a transaction-fee field — surface it as a grid column so the configured fee is
// visible at a glance across the integration's rows.
const hasFee = computed(() => (props.item.fields || []).some((f) => f.key === 'transactionFeePercent'))

// With a sandbox and a live row side by side, the URL is what tells them apart: Environment says which one
// it claims to be, this says where it actually goes.
const columns = computed(() => [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  ...(hasBaseUrl.value
    ? [{ name: 'baseUrl', label: 'URL', field: 'baseUrl', align: 'left', sortable: true }]
    : []),
  { name: 'active', label: 'Active', field: 'active', align: 'center' },
  { name: 'isProduction', label: 'Environment', field: 'isProduction', align: 'center' },
  ...(hasFee.value
    ? [{ name: 'transactionFeePercent', label: 'Fee %', field: 'transactionFeePercent', align: 'right' }]
    : []),
  { name: 'updatedOnUtc', label: 'Updated', field: 'updatedOnUtc', align: 'left', sortable: true }
])

const rows = ref([])
const loading = ref(false)
const togglingId = ref(null)
const pagination = ref({ page: 1, rowsPerPage: 10, sortBy: 'name', descending: false })

const drawer = ref(false)
const saving = ref(false)
const editingId = ref(null)
const form = reactive({ name: '', active: false, isProduction: false, fields: {} })
const reveal = reactive({})
const isProductionUrl = computed(() => {
  try {
    return new URL(String(form.fields.baseUrl || '').trim()).hostname.toLowerCase() === props.item.productionHost
  } catch {
    return false
  }
})

const requiredRule = (val) => (!!val && String(val).trim().length > 0) || 'Required'

// Write-only secrets (`writeOnly: true`, e.g. the Authorize.Net Transaction Key): the API never returns the
// value, only `<key>Masked` ("••••1234"). On edit the field starts empty, is optional, and blank keeps it.
const masked = reactive({})
function isRequired (field) {
  // On edit a write-only secret is optional only when one is actually stored (blank keeps it). With none
  // stored, or one this server cannot decrypt (reported as not set), it must be entered again.
  if (field.writeOnly && editingId.value && masked[field.key]) return false
  return !!field.required
}
function writeOnlyPlaceholder (field) {
  if (field.writeOnly && editingId.value && masked[field.key]) return 'Leave blank to keep the stored value'
  return field.placeholder || ''
}

// Options loaded from the API (`optionsSource`), e.g. the customer-group picker.
const dynamicOptions = reactive({})
// A multiselect with `allOption` (e.g. "All customers" for allowed customer groups) offers that choice first.
// It stands alone: choosing it clears the others, choosing another clears it, and it is sent as an empty list
// (which the API reads as "everyone").
const ALL_VALUE = '__all__'
function fieldOptions (field) {
  const options = field.optionsSource ? (dynamicOptions[field.optionsSource] || []) : field.options
  return field.allOption ? [{ label: field.allOption, value: ALL_VALUE }, ...(options || [])] : options
}
function onSelectChange (field, value) {
  if (field.allOption && Array.isArray(value)) {
    const before = form.fields[field.key] || []
    const pickedAll = value.includes(ALL_VALUE) && !before.includes(ALL_VALUE)
    value = pickedAll || !value.length ? [ALL_VALUE] : value.filter((v) => v !== ALL_VALUE)
  }
  form.fields[field.key] = value
}
async function loadOptionSources () {
  const sources = new Set((props.item.fields || []).map((f) => f.optionsSource).filter(Boolean))
  if (sources.has('customerGroups') && !dynamicOptions.customerGroups) {
    try {
      const groups = await customerGroupApi.list({ activeOnly: true })
      dynamicOptions.customerGroups = (Array.isArray(groups) ? groups : groups?.items || [])
        .map((g) => ({ label: g.name, value: g.id }))
    } catch {
      dynamicOptions.customerGroups = []
    }
  }
}

// A percent/number field (e.g. a gateway transaction fee) renders as a numeric input and is sent as a
// real number, not a string — so it binds to the decimal? on the command.
function isNumericField (field) {
  return field.type === 'percent' || field.type === 'number'
}
// A links field's href with {key} filled from the form; null while a referenced field is empty.
function linkHref (template) {
  let missing = false
  const href = String(template || '').replace(/{(\w+)}/g, (_, k) => {
    const v = String(form.fields[k] ?? '').trim()
    if (!v) missing = true
    return encodeURIComponent(v)
  })
  return missing ? null : href
}
function fieldInputType (field) {
  if (field.secret && !reveal[field.key]) return 'password'
  // A UTC date + time (e.g. Square's OAuth token expiry), edited with the browser's date-time picker.
  if (field.type === 'datetime') return 'datetime-local'
  return isNumericField(field) ? 'number' : 'text'
}
function fieldRules (field) {
  const rules = isRequired(field) ? [requiredRule] : []
  if (field.type === 'percent') {
    rules.push((v) => v == null || v === '' || (Number(v) >= 0 && Number(v) <= 100) || 'Enter a value between 0 and 100')
  }
  if (field.type === 'number' && field.min != null) {
    rules.push((v) => v == null || v === '' || Number(v) >= field.min || `Must be ${field.min} or more`)
  }
  return rules
}

// ---- Ship-to countries: "All Countries" / "Specific Countries" + a country picker (legacy PHP parity) ----
// A 'countryScope' field is form-only: "all" sends an empty country list (the carrier then ships everywhere),
// "specific" shows the 'countries' field it controls (showWhen) and needs at least one country.
const COUNTRY_SCOPE_OPTIONS = [
  { label: 'All Countries', value: 'all' },
  { label: 'Specific Countries', value: 'specific' }
]
const { countryOptions } = useAddress()
const countryFilter = reactive({})
function filterCountries (key, val, update) {
  update(() => {
    const needle = (val || '').trim().toLowerCase()
    countryFilter[key] = needle
      ? countryOptions.filter((c) => c.label.toLowerCase().includes(needle) || String(c.value).toLowerCase() === needle)
      : countryOptions
  })
}
function isVisible (field) {
  return !field.showWhen || form.fields[field.showWhen.key] === field.showWhen.value
}
// A country picker stays on screen and editable while "All Countries" is chosen, as on the legacy PHP
// screen; isVisible() still decides whether it is validated and sent.
function isCountryPickerOff (field) {
  return field.type === 'countries' && !isVisible(field)
}
// Picking a country while "All Countries" is selected switches the scope to "Specific Countries".
function onCountriesPicked (field, value) {
  form.fields[field.key] = value
  if (field.showWhen && Array.isArray(value) && value.length) {
    form.fields[field.showWhen.key] = field.showWhen.value
  }
}
const visibleFields = computed(() => (props.item.fields || []).filter((f) => isVisible(f) || f.type === 'countries'))

// List fields (select/multiselect/tags/toggle) are not q-input based, so their one rule — "pick at least
// one while active" — is checked here and blocks the save (the API refuses it too: US-T2).
const triedSave = ref(false)
function fieldError (field) {
  if (!triedSave.value) return null
  if (field.type === 'multiselect' && field.requiredWhenActive && form.active) {
    const v = form.fields[field.key]
    if (!Array.isArray(v) || v.length === 0) return 'Choose at least one while active'
  }
  if (field.type === 'countries' && isVisible(field)) {
    const v = form.fields[field.key]
    if (!Array.isArray(v) || v.length === 0) return 'Choose at least one country, or pick All Countries'
  }
  return null
}
const listFieldsInvalid = computed(() =>
  (props.item.fields || []).some((f) =>
    (f.type === 'multiselect' && f.requiredWhenActive && form.active &&
      !(Array.isArray(form.fields[f.key]) && form.fields[f.key].length)) ||
    (f.type === 'countries' && isVisible(f) && !(Array.isArray(form.fields[f.key]) && form.fields[f.key].length))))

function isListField (field) {
  return field.type === 'multiselect' || field.type === 'tags' || field.type === 'countries'
}

// Grid width of a field: full row by default; 'half' / 'third' share a row from the sm breakpoint up.
function fieldCol (field) {
  if (field.col === 'half') return 'col-12 col-sm-6'
  if (field.col === 'third') return 'col-12 col-sm-4'
  return 'col-12'
}

// ---- Test (US-40) ----
const testDialog = ref(false)
const testingId = ref(null)
const testResult = ref(null)
// The API names each sample it rated (carrier-neutral); a sample with no label was not run.
const testGroups = computed(() => {
  const r = testResult.value
  if (!r) return []
  return [
    { title: r.domesticLabel || 'Domestic', lines: r.domestic || [], show: true },
    { title: r.internationalLabel, lines: r.international || [], show: !!r.internationalLabel }
  ].filter((g) => g.show)
})

async function onTest (row) {
  testingId.value = row.id
  try {
    const result = await integrationCredentialApi.test(props.item.key, row.id)
    testResult.value = { ...result, name: row.name }
    testDialog.value = true
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    testingId.value = null
  }
}

function onRequest (p) {
  if (p && p.pagination) pagination.value = p.pagination
}

async function load () {
  loading.value = true
  try {
    const result = await integrationCredentialApi.list(props.item.key)
    rows.value = Array.isArray(result) ? result : result?.items || []
  } catch (err) {
    rows.value = []
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function openForm (dto) {
  editingId.value = dto ? dto.id : null
  const fields = {}
  // On a new credential, seed any field with a `prefill` (e.g. Stripe returnUrl → storefront base URL).
  for (const f of props.item.fields) {
    fields[f.key] = dto && dto[f.key] != null
      ? (Array.isArray(dto[f.key]) ? [...dto[f.key]] : dto[f.key])
      : (!dto && f.prefill ? prefillValue(f.prefill) : emptyValue(f))
    // datetime-local wants "YYYY-MM-DDTHH:mm"; the API sends an ISO timestamp.
    if (f.type === 'datetime' && typeof fields[f.key] === 'string') fields[f.key] = fields[f.key].slice(0, 16)
    if (f.allOption && (!Array.isArray(fields[f.key]) || !fields[f.key].length)) fields[f.key] = [ALL_VALUE]
  }
  for (const f of props.item.fields) {
    if (f.type !== 'countryScope') continue
    const list = fields[f.countriesKey]
    fields[f.key] = Array.isArray(list) && list.length ? 'specific' : (dto ? 'all' : (f.prefill || 'all'))
  }
  triedSave.value = false
  form.name = dto?.name || ''
  // activeByDefault: a new row starts active when no other row is.
  form.active = dto ? !!dto.active : !!props.item.activeByDefault && !rows.value.some((r) => r.active)
  form.isProduction = dto ? !!dto.isProduction : false
  form.fields = fields
  Object.keys(reveal).forEach((k) => delete reveal[k])
  Object.keys(masked).forEach((k) => delete masked[k])
  for (const f of props.item.fields) {
    if (f.writeOnly) {
      masked[f.key] = dto ? dto[`${f.key}Masked`] || null : null
      fields[f.key] = ''
    }
  }
  loadOptionSources()
  drawer.value = true
}

function prefillValue (prefill) {
  if (Array.isArray(prefill)) return [...prefill]
  return typeof prefill === 'string' ? prefill.replace('{origin}', window.location.origin) : prefill
}
function emptyValue (field) {
  if (isListField(field)) return []
  if (field.type === 'toggle') return false
  if (field.type === 'select') return null
  return ''
}

function onAdd () { openForm(null) }

async function onEdit (row) {
  try {
    const dto = await integrationCredentialApi.get(props.item.key, row.id)
    openForm(dto)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

function buildPayload () {
  const payload = { name: form.name.trim(), active: form.active, isProduction: props.item.productionHost ? isProductionUrl.value : form.isProduction }
  for (const f of props.item.fields) {
    const v = form.fields[f.key]
    if (f.type === 'countryScope' || f.type === 'links') continue
    if (!isVisible(f)) {
      // A hidden country list ("All Countries") is sent empty, which means every country.
      if (isListField(f)) payload[f.key] = []
      continue
    }
    if (isListField(f)) {
      payload[f.key] = Array.isArray(v) ? v.filter((x) => x !== ALL_VALUE) : []
    } else if (f.type === 'toggle') {
      payload[f.key] = !!v
    } else if (isNumericField(f)) {
      payload[f.key] = v === '' || v == null ? null : Number(v)
    } else {
      payload[f.key] = v == null || String(v).trim() === '' ? null : String(v).trim()
    }
  }
  return payload
}

async function onSave () {
  triedSave.value = true
  if (listFieldsInvalid.value) return
  saving.value = true
  try {
    const payload = buildPayload()
    const saved = editingId.value
      ? await integrationCredentialApi.update(props.item.key, editingId.value, payload)
      : await integrationCredentialApi.create(props.item.key, payload)
    notify.success(`${props.item.label} credential saved`)
    drawer.value = false
    await load()
    if (props.item.testOnSave && saved?.id) onTest(saved)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function onToggleActive (row) {
  const next = !row.active
  togglingId.value = row.id
  try {
    await integrationCredentialApi.setActive(props.item.key, row.id, next)
    notify.success(next ? `${props.item.label} credential activated` : `${props.item.label} credential deactivated`)
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    togglingId.value = null
  }
}

async function onDelete (row) {
  if (!(await deleteConfirmation(`the "${row.name}" ${props.item.label} credential`))) return
  try {
    await integrationCredentialApi.remove(props.item.key, row.id)
    notify.success('Credential deleted')
    load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

watch(() => props.item.key, () => {
  drawer.value = false
  pagination.value = { ...pagination.value, page: 1 }
  load()
}, { immediate: true })
</script>
