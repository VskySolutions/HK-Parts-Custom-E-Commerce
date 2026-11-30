<template>
  <div class="row q-col-gutter-md">
    <div class="col-12 col-lg-8">
      <AppSection title="Avalara settings">
        <template #actions>
          <q-btn flat no-caps color="primary" icon="o_receipt_long" label="View Log" @click="emit('view-log')" />
        </template>
        <template #footer>
          <q-btn outline color="orange-8" no-caps icon="o_wifi_tethering" label="Test Avalara Settings" :loading="testing" :disable="saving || !account.id" @click="test" />
          <q-btn color="primary" unelevated no-caps icon="o_save" label="Save Avalara Settings" :loading="saving" @click="saveAll" />
        </template>

        <q-inner-loading :showing="loadingAccount" />

        <!-- The account is edited only under Integrations → Avalara. -->
        <div class="row items-center q-mb-sm">
          <div class="text-subtitle2">Active account</div>
          <q-badge v-if="account.id" outline class="q-ml-sm" :color="account.isProduction ? 'negative' : 'grey-7'" :label="account.isProduction ? 'Live' : 'Sandbox'" />
          <q-space />
          <q-btn flat dense no-caps color="primary" icon="o_vpn_key" label="Manage in Integrations" :to="integrationsLink" />
        </div>
        <q-banner v-if="loaded && !account.id" dense rounded class="bg-orange-1 text-orange-10 q-mb-md">
          <template #avatar><q-icon name="o_warning" /></template>
          No active Avalara account. Add one, or set one active, under Integrations → Avalara.
        </q-banner>
        <div v-else-if="account.id" class="row q-col-gutter-sm q-mb-md">
          <div v-for="f in accountFields" :key="f.label" class="col-12 col-sm-6">
            <div class="text-caption text-grey-7">{{ f.label }}</div>
            <div class="text-body2" style="overflow-wrap: anywhere">{{ f.value || '—' }}</div>
          </div>
        </div>
        <q-separator class="q-mb-md" />

        <div class="row q-col-gutter-sm">
          <div class="col-12 col-sm-6">
            <q-select
              v-model="cfg.avalaraCommitDocuments"
              :options="enabledOptions"
              emit-value
              map-options
              dense
              outlined
              label="Document Committing"
              hint="Commit a sales invoice in Avalara when a paid order is placed; void it when the order is cancelled"
            />
          </div>
          <div class="col-12 col-sm-6">
            <q-select
              v-model="cfg.avalaraLoggingEnabled"
              :options="enabledOptions"
              emit-value
              map-options
              dense
              outlined
              label="Logging"
              hint="Record every Avalara request and response (Avalara Log tab)"
            />
          </div>
          <div class="col-12 col-sm-6">
            <q-input
              v-model="cfg.avalaraTimeoutSeconds"
              dense
              outlined
              type="number"
              min="1"
              max="120"
              label="Request Timeout *"
              suffix="seconds"
              :error="!!errors.timeout"
              :error-message="errors.timeout"
            />
          </div>
          <div class="col-12 col-sm-6">
            <q-input v-model="cfg.avalaraShippingTaxCode" dense outlined maxlength="50" label="Default Shipping Tax Code" hint="Sent on the shipping line, e.g. FR020100" />
          </div>
        </div>

        <div v-if="result" class="q-mt-md">
          <q-banner dense rounded :class="result.success ? 'bg-green-1 text-positive' : 'bg-red-1 text-negative'">
            <template #avatar><q-icon :name="result.success ? 'o_check_circle' : 'o_error_outline'" /></template>
            Test connection: {{ result.message }}
          </q-banner>
        </div>
      </AppSection>
    </div>

    <div class="col-12 col-lg-4">
      <AppSection title="How Avalara is used">
        <div class="row items-center q-gutter-sm q-mb-sm">
          <q-badge :color="cfg.avalaraConfigured ? 'positive' : 'orange-8'" :label="cfg.avalaraConfigured ? 'Account on file' : 'No account on file'" />
        </div>
        <ul class="text-body2 text-grey-8 q-pl-md q-my-none">
          <li>Choose <b>Avalara</b> as the default tax method on the Settings tab, or on a customer group.</li>
          <li>Product tax codes come from each product's <b>Tax code</b> field.</li>
          <li>A customer's <b>Tax exempt reason</b> is sent to Avalara as the exemption number.</li>
          <li>This account is shared with Avalara address verification.</li>
        </ul>
      </AppSection>
    </div>
  </div>
</template>

<script setup>
/*
 * PHP "Avalara Settings" (/echo/taxes/avalara): document committing, logging, request timeout and default shipping tax
 * code. The account itself (number, licence key, company code, service URL) is shown read-only and edited under
 * Integrations → Avalara. Save stores the settings and then runs the connection test, as PHP did.
 */
import { computed, onMounted, reactive, ref } from 'vue'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { taxApi } from 'modules/tax/api'
import AppSection from 'components/common/AppSection.vue'

// The parent owns the settings object (shared with the Settings tab) and its save; saveConfig(quiet) → boolean.
const props = defineProps({
  config: { type: Object, required: true },
  saving: { type: Boolean, default: false },
  saveConfig: { type: Function, required: true }
})
const emit = defineEmits(['view-log'])

const cfg = props.config

const notify = useNotify()
const testing = ref(false)
const loadingAccount = ref(false)
const loaded = ref(false)
const result = ref(null)
const enabledOptions = [{ label: 'Enabled', value: true }, { label: 'Disabled', value: false }]

const integrationsLink = { path: '/integrations', query: { section: 'avalara' } }
const account = ref({})
const errors = reactive({ timeout: '' })

const accountFields = computed(() => [
  { label: 'Account Number', value: account.value.accountNumber },
  { label: 'License Key', value: account.value.hasLicenseKey ? 'On file' : 'Not set' },
  { label: 'Company Code', value: account.value.companyCode },
  { label: 'Service URL', value: account.value.serviceUrl }
])

async function loadAccount () {
  loadingAccount.value = true
  try {
    account.value = (await taxApi.avalaraAccount()) || {}
    loaded.value = true
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loadingAccount.value = false
  }
}

// PHP AvalaraSettingsRequest: the timeout must be an integer.
function validate () {
  const timeout = Number(cfg.avalaraTimeoutSeconds)
  errors.timeout = Number.isInteger(timeout) && timeout >= 1 && timeout <= 120 ? '' : 'Enter whole seconds between 1 and 120'
  return !errors.timeout
}

async function saveAll () {
  if (!validate()) return
  result.value = null
  const ok = await props.saveConfig(true)
  if (!ok) return
  notify.success('Avalara settings saved')
  if (account.value.id) await test()
}

async function test () {
  testing.value = true
  result.value = null
  try {
    result.value = await taxApi.testAvalara()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    testing.value = false
  }
}

onMounted(loadAccount)
</script>
