<template>
  <q-page class="app-page">
    <AppListHeader
      title="Orders Config"
      subtitle="Order numbering, new-order notifications and the customer's recent orders."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Orders', to: '/orders' }, { label: 'Orders Config' }]"
    />

    <q-inner-loading :showing="loading" color="primary" />

    <template v-if="!loading">
      <AppSection title="General order settings">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-4">
            <AppTextField
              v-model="form.orderNumberPrefix"
              label="Order number prefix"
              hint="Letters, digits, - and _. Leave empty for digits only."
              maxlength="25"
              :disable="!canWrite"
              :error="!!errors.orderNumberPrefix"
              :error-message="errors.orderNumberPrefix"
            />
          </div>
          <div class="col-12 col-md-4">
            <AppTextField
              label="Order number length"
              hint="The running number is padded with zeros to this many digits."
              type="number"
              required
              :model-value="form.orderNumberLength"
              :disable="!canWrite"
              :error="!!errors.orderNumberLength"
              :error-message="errors.orderNumberLength"
              @update:model-value="form.orderNumberLength = toInt($event)"
            />
          </div>
          <div class="col-12 col-md-4">
            <AppTextField
              label="Next order number"
              hint="The running number the next order gets. Numbers already used are skipped."
              type="number"
              :model-value="form.nextOrderNumber"
              :disable="!canWrite"
              :error="!!errors.nextOrderNumber"
              :error-message="errors.nextOrderNumber"
              @update:model-value="form.nextOrderNumber = toInt($event)"
            />
          </div>
        </div>
        <div class="text-body2 q-mt-sm">
          Next order will be numbered <span class="text-weight-bold">{{ sample }}</span>
        </div>

        <div class="row q-col-gutter-md q-mt-md">
          <div class="col-12 col-md-8">
            <AppTextField
              v-model="form.newOrderNotificationEmails"
              label="New order notification (email address)"
              hint="Every address gets a copy of each new order, as well as the store's notification address. Separate several with commas."
              maxlength="500"
              :disable="!canWrite"
              :error="!!errors.newOrderNotificationEmails"
              :error-message="errors.newOrderNotificationEmails"
            />
          </div>
          <div class="col-12 col-md-4">
            <AppTextField
              label="Orders to display on customer dashboard (days)"
              hint="The account's recent orders show orders placed in the last this-many days. 0 = every order."
              type="number"
              :model-value="form.customerDashboardDays"
              :disable="!canWrite"
              :error="!!errors.customerDashboardDays"
              :error-message="errors.customerDashboardDays"
              @update:model-value="form.customerDashboardDays = toInt($event)"
            />
          </div>
        </div>
      </AppSection>

      <div class="row justify-end q-gutter-sm q-mb-lg">
        <q-btn flat no-caps label="Reset" :disable="!dirty || saving" @click="reset" />
        <q-btn unelevated color="primary" no-caps label="Save settings" :loading="saving" :disable="!canWrite || !dirty" @click="save" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Order Settings (PHP parity: Settings → Orders): order number prefix + length (prefix + zero-padded running
 * number), the next running number, extra new-order notification addresses and the customer dashboard window.
 */
import { ref, computed, onMounted } from 'vue'
import { orderSettingsApi } from 'modules/orders/settings-api'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'

const { has } = usePermissions()
const notify = useNotify()
const canWrite = computed(() => has(Permissions.OrdersWrite))

const loading = ref(true)
const saving = ref(false)
const original = ref(null)
const form = ref(blank())

function blank () {
  return { orderNumberPrefix: '', orderNumberLength: 8, nextOrderNumber: 1001, newOrderNotificationEmails: '', customerDashboardDays: 30 }
}
function toInt (v) {
  const n = parseInt(v, 10)
  return Number.isNaN(n) ? null : n
}
function apply (dto) {
  form.value = {
    orderNumberPrefix: dto.orderNumberPrefix || '',
    orderNumberLength: dto.orderNumberLength,
    nextOrderNumber: dto.nextOrderNumber,
    newOrderNotificationEmails: dto.newOrderNotificationEmails || '',
    customerDashboardDays: dto.customerDashboardDays
  }
  original.value = JSON.parse(JSON.stringify(form.value))
}
const dirty = computed(() => JSON.stringify(form.value) !== JSON.stringify(original.value))

const EMAIL = /^[^\s@]+@[^\s@]+$/
const errors = computed(() => {
  const f = form.value
  const e = {}
  if (f.orderNumberPrefix && !/^[A-Za-z0-9_-]*$/.test(f.orderNumberPrefix)) e.orderNumberPrefix = 'Letters, digits, - and _ only'
  if (!(f.orderNumberLength >= 1 && f.orderNumberLength <= 15)) e.orderNumberLength = 'Between 1 and 15'
  if (!(f.nextOrderNumber >= 1)) e.nextOrderNumber = 'A positive number'
  const emails = (f.newOrderNotificationEmails || '').split(/[,;]/).map((s) => s.trim()).filter(Boolean)
  if (emails.some((m) => !EMAIL.test(m))) e.newOrderNotificationEmails = 'Enter valid email addresses in the format name@example.com, separated by commas'
  if (!(f.customerDashboardDays >= 0 && f.customerDashboardDays <= 3650)) e.customerDashboardDays = 'Between 0 and 3650'
  return e
})

const sample = computed(() => {
  const f = form.value
  const len = Math.min(Math.max(f.orderNumberLength || 1, 1), 15)
  return `${f.orderNumberPrefix || ''}${String(f.nextOrderNumber || 0).padStart(len, '0')}`
})

function reset () { form.value = JSON.parse(JSON.stringify(original.value)) }

async function load () {
  loading.value = true
  try {
    apply(await orderSettingsApi.get())
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function save () {
  if (Object.keys(errors.value).length) { notify.warning('Please correct the highlighted fields'); return }
  saving.value = true
  try {
    const f = form.value
    const nextChanged = f.nextOrderNumber !== original.value.nextOrderNumber
    apply(await orderSettingsApi.update({
      orderNumberPrefix: f.orderNumberPrefix.trim(),
      orderNumberLength: f.orderNumberLength,
      newOrderNotificationEmails: f.newOrderNotificationEmails.trim() || null,
      customerDashboardDays: f.customerDashboardDays,
      nextOrderNumber: nextChanged ? f.nextOrderNumber : null
    }))
    notify.success('Order settings updated successfully')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>
