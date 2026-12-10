<template>
  <q-page class="app-page">
    <AppListHeader
      title="Security"
      subtitle="Two factor authentication for staff sign-in, and the IP addresses that have passed it."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Security' }]"
    />

    <q-inner-loading :showing="loading" color="primary" />

    <template v-if="!loading">
      <AppSection title="Two factor authentication settings">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-6">
            <AppSelect
              v-model="form.twoFactorEnabled"
              label="Enabled"
              :options="[{ label: 'Yes', value: true }, { label: 'No', value: false }]"
              :disable="!canWrite"
              hint="Yes: a staff sign-in from an IP address that isn't trusted must enter a 5-digit code emailed to the user."
            />
          </div>
          <div class="col-12 col-md-6">
            <AppTextField
              v-model.number="form.validDays"
              label="Valid number of days"
              type="number"
              min="1"
              max="3650"
              :disable="!canWrite"
              hint="How long an IP address stays trusted after its code is entered. Old site: 365."
            />
          </div>
        </div>
        <q-banner v-if="form.twoFactorEnabled && !original.twoFactorEnabled" dense rounded class="bg-orange-1 text-orange-10 q-mt-md">
          Staff need working email to sign in once this is on. Add your office IP below first if email might not arrive.
          Customers signing in to the shop are never asked for a code.
        </q-banner>
        <template #footer>
          <q-btn flat no-caps label="Reset" :disable="!dirty || saving" @click="reset" />
          <q-btn unelevated color="primary" no-caps label="Save settings" :loading="saving" :disable="!canWrite || !dirty" @click="save" />
        </template>
      </AppSection>

      <AppSection title="Two factor authenticated IP addresses">
        <template #actions>
          <q-btn v-if="canWrite" flat no-caps color="primary" icon="o_add" label="Add IP address" @click="openAdd" />
          <q-btn flat round dense icon="o_refresh" @click="loadIps"><q-tooltip>Refresh</q-tooltip></q-btn>
        </template>
        <q-table
          flat
          bordered
          dense
          row-key="id"
          :rows="ips"
          :columns="columns"
          :loading="ipsLoading"
          :pagination="{ rowsPerPage: 25 }"
          no-data-label="No trusted IP addresses yet."
        >
          <template #body-cell-name="props">
            <q-td :props="props">
              <div v-if="props.row.userName || props.row.userEmail">
                {{ props.row.userName || props.row.userEmail }}
                <div v-if="props.row.userName && props.row.userEmail" class="text-caption text-muted">{{ props.row.userEmail }}</div>
              </div>
              <span v-else class="text-muted">Added by hand{{ props.row.note ? ' — ' + props.row.note : '' }}</span>
            </q-td>
          </template>
          <template #body-cell-validUntil="props">
            <q-td :props="props">
              <span v-if="!props.row.validUntilUtc">Never expires</span>
              <span v-else :class="props.row.isExpired ? 'text-negative' : ''">
                {{ formatDateTime(props.row.validUntilUtc) }}<span v-if="props.row.isExpired"> (expired)</span>
              </span>
            </q-td>
          </template>
          <template #body-cell-actions="props">
            <q-td :props="props" auto-width>
              <q-btn flat round dense icon="o_delete" color="negative" :disable="!canWrite" @click="removeIp(props.row)">
                <q-tooltip>Delete</q-tooltip>
              </q-btn>
            </q-td>
          </template>
        </q-table>
      </AppSection>
    </template>

    <AppFormDrawer v-model="addOpen" title="Add trusted IP address" :saving="adding" @submit="addIp" @cancel="addOpen = false">
      <div class="q-gutter-y-sm">
        <AppTextField v-model="addForm.ipAddress" label="IP address" required :v="v$.ipAddress" maxlength="50">
          <template v-if="myIp" #append>
            <q-btn flat dense no-caps size="sm" color="primary" label="Use my IP" @click="addForm.ipAddress = myIp" />
          </template>
        </AppTextField>
        <div v-if="myIp" class="text-caption text-muted">Your current IP address: {{ myIp }}</div>
        <q-toggle v-model="addForm.neverExpires" label="Never expires" />
        <AppTextField
          v-if="!addForm.neverExpires"
          v-model.number="addForm.validDays"
          label="Valid number of days"
          type="number"
          min="1"
          max="3650"
          required
          :v="v$.validDays"
        />
        <AppTextField v-model="addForm.note" label="Note" maxlength="200" placeholder="e.g. Office" />
      </div>
    </AppFormDrawer>
  </q-page>
</template>

<script setup>
/*
 * Security (PHP Settings → Security, /echo/firewall): turn admin two factor authentication on/off, set how
 * many days a verified IP stays trusted, and review/delete trusted IPs. Adding an IP by hand (like the
 * old firewall's whitelist rows) lets an office skip the code.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import useVuelidate from '@vuelidate/core'
import { securityApi } from 'modules/settings/security-api'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { formatDateTime } from 'src/utils/datetime'
import { required, helpers } from 'validators'

const { has } = usePermissions()
const notify = useNotify()
const canWrite = computed(() => has(Permissions.SettingsWrite))

const loading = ref(true)
const saving = ref(false)
const form = ref({ twoFactorEnabled: false, validDays: 365 })
const original = ref({ twoFactorEnabled: false, validDays: 365 })
const dirty = computed(() => JSON.stringify(form.value) !== JSON.stringify(original.value))

const ips = ref([])
const ipsLoading = ref(false)
const columns = [
  { name: 'ipAddress', label: 'IP address', field: 'ipAddress', align: 'left', sortable: true },
  { name: 'name', label: 'Name', field: (r) => r.userName || r.userEmail || '', align: 'left', sortable: true },
  { name: 'validUntil', label: 'Valid until', field: 'validUntilUtc', align: 'left', sortable: true },
  { name: 'createdOn', label: 'Added', field: 'createdOnUtc', align: 'left', sortable: true, format: (v) => formatDateTime(v) },
  { name: 'actions', label: 'Actions', field: 'id', align: 'right' }
]

function apply (dto) {
  form.value = { twoFactorEnabled: !!dto?.twoFactorEnabled, validDays: dto?.validDays ?? 365 }
  original.value = { ...form.value }
}

function reset () {
  form.value = { ...original.value }
}

async function save () {
  const days = parseInt(form.value.validDays, 10)
  if (!Number.isFinite(days) || days < 1 || days > 3650) {
    notify.warning('Valid number of days must be between 1 and 3650.')
    return
  }
  saving.value = true
  try {
    apply(await securityApi.updateSettings({ twoFactorEnabled: form.value.twoFactorEnabled, validDays: days }))
    notify.success('Settings updated successfully.')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function loadIps () {
  ipsLoading.value = true
  try {
    ips.value = (await securityApi.listTrustedIps()) || []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    ipsLoading.value = false
  }
}

async function removeIp (row) {
  if (!(await deleteConfirmation(`the IP address ${row.ipAddress}`))) return
  try {
    await securityApi.removeTrustedIp(row.id)
    notify.success('IP Address has been deleted successfully.')
    await loadIps()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- Add IP drawer ----
const addOpen = ref(false)
const adding = ref(false)
const myIp = ref('')
const addForm = reactive({ ipAddress: '', neverExpires: true, validDays: 365, note: '' })
const v$ = useVuelidate({
  ipAddress: { required },
  validDays: {
    range: helpers.withMessage('Between 1 and 3650', (v) => addForm.neverExpires || (Number(v) >= 1 && Number(v) <= 3650))
  }
}, addForm)

async function openAdd () {
  Object.assign(addForm, { ipAddress: '', neverExpires: true, validDays: form.value.validDays || 365, note: '' })
  v$.value.$reset()
  addOpen.value = true
  if (!myIp.value) {
    try {
      myIp.value = (await securityApi.myIp())?.ipAddress || ''
    } catch {
      myIp.value = ''
    }
  }
}

async function addIp () {
  if (!(await v$.value.$validate())) return
  adding.value = true
  try {
    await securityApi.addTrustedIp({
      ipAddress: addForm.ipAddress.trim(),
      validDays: addForm.neverExpires ? null : Number(addForm.validDays),
      note: addForm.note || null
    })
    notify.success('IP address added.')
    addOpen.value = false
    await loadIps()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    adding.value = false
  }
}

onMounted(async () => {
  try {
    apply(await securityApi.getSettings())
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
  loadIps()
})
</script>
