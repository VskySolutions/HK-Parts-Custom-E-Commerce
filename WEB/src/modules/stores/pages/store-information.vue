<template>
  <q-page class="app-page">
    <AppListHeader
      title="Store Information"
      subtitle="Your store's public name, hours and contact details, used in emails and at checkout."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Store Information' }]"
    />

    <q-inner-loading :showing="loading" color="primary" />

    <template v-if="!loading">
      <q-banner v-if="!storeId" class="bg-blue-1 text-blue-9 rounded-borders q-mb-md">
        <template #avatar><q-icon name="o_info" /></template>
        No store exists yet. Fill in the details below and save to create it.
      </q-banner>

      <AppSection title="Store Information">
        <div class="row q-col-gutter-md">
          <div class="col-12 col-md-6">
            <AppTextField
              v-model="form.displayName"
              label="Display name"
              maxlength="200"
              :placeholder="form.name"
              hint="The store name customers see. Email token {{storeName}}. Blank = the store name."
              :disable="!canWrite"
            />
          </div>
          <div class="col-12 col-md-6">
            <AppTextField
              v-model="form.name"
              label="Store name"
              required
              maxlength="200"
              :v="v$.name"
              hint="Short name used on admin screens and orders."
              :disable="!canWrite"
            />
          </div>
          <div class="col-12">
            <AppTextField
              v-model="form.hours"
              label="Hours"
              maxlength="500"
              placeholder="e.g. Monday - Friday, 9am - 5pm EST"
              hint="Email token {{storeHours}}."
              :disable="!canWrite"
            />
          </div>
          <div class="col-12 col-md-6">
            <AppTextField
              v-model="form.contactPhone"
              label="Customer service number"
              maxlength="50"
              hint="Email token {{customerServiceNumber}}."
              :disable="!canWrite"
            />
          </div>
          <div class="col-12 col-md-6">
            <AppTextField
              v-model="form.contactEmail"
              label="Support email"
              type="email"
              required
              :v="v$.contactEmail"
              hint="Email token {{supportEmail}}."
              :disable="!canWrite"
            />
          </div>
        </div>
      </AppSection>

      <AppSection title="Address">
        <AppAddressForm v-model="storeAddress" :show-names="false" :show-company="false" :show-phone="false" :disable="!canWrite" />
        <div class="text-caption text-grey-7 q-mt-sm">
          Shown in the email footer ({{ '{' + '{footerAddress}' + '}' }}) and used as the ship-from address for carrier rates and tax.
        </div>
      </AppSection>

      <AppSection title="Notifications">
        <AppTextField
          v-model="form.notificationEmail"
          label="Order notification email(s)"
          required
          :v="v$.notificationEmail"
          maxlength="512"
          placeholder="orders@store.com, ops@store.com"
          hint="Where new-order and stock alerts are sent. Separate several addresses with commas."
          :disable="!canWrite"
        />
      </AppSection>

      <AppSection title="Checkout options">
        <div class="column q-gutter-xs">
          <q-toggle v-model="form.pickupEnabled" label="Pickup in store" :disable="!canWrite">
            <q-tooltip>Lets shoppers collect their order from the store instead of having it shipped.</q-tooltip>
          </q-toggle>
          <q-toggle v-model="form.guestOrderingEnabled" label="Guest ordering allowed" :disable="!canWrite" />
          <q-toggle v-model="form.cashOnDeliveryEnabled" label="Cash on Delivery (COD)" :disable="!canWrite" />
          <q-toggle v-model="form.bankTransferEnabled" label="Bank Transfer" :disable="!canWrite" />
        </div>
        <div class="text-caption text-grey-7 q-mt-xs">
          COD and Bank Transfer are offered only when the payment method itself is also switched on.
        </div>
      </AppSection>

      <div class="row justify-end q-gutter-sm q-mb-lg">
        <q-btn flat no-caps label="Reset" :disable="!dirty || saving" @click="reset" />
        <q-btn
          unelevated
          color="primary"
          no-caps
          :label="storeId ? 'Save changes' : 'Create store'"
          :loading="saving"
          :disable="!canWrite || !dirty"
          @click="save"
        />
      </div>

      <AppSection title="Store mode">
        <div class="row items-center no-wrap q-gutter-md">
          <q-toggle
            :model-value="multiStore"
            label="Multiple stores"
            :disable="!canWrite || switching"
            @update:model-value="switchMode"
          />
          <q-spinner v-if="switching" size="18px" color="primary" />
        </div>
        <div class="text-caption text-grey-7">
          Off (recommended, like the old site): one store, edited here; orders always go to it and the store pickers
          on other pages are hidden. On: the Stores list, delivery zones, per-store stock and order routing between
          stores come back.<template v-if="storeCount > 1"> This site has {{ storeCount }} stores; only the first enabled one is used while this is off.</template>
        </div>
      </AppSection>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Store Information (PHP admin /echo/store): edits the one store of a single-store site — display name, hours,
 * customer service number and support email (the PHP [store_name], [store_hours], [customer_service_number] and
 * [support_email] email tokens), plus address, notification emails and checkout options. Multi-store settings
 * (time zone, currency, capacity, maintenance, delivery zones) are kept but not shown. The store is saved through
 * PUT /api/admin/stores/{id}, sending the hidden fields back unchanged.
 */
import { ref, computed, onMounted } from 'vue'
import useVuelidate from '@vuelidate/core'
import { required, email, maxLength } from 'validators'
import { getApiErrorMessage } from 'services/api'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { setStoreMode } from 'composables/useStoreMode'
import { confirmation } from 'dialogs/confirmation'
import { storeApi, storeInformationApi } from 'modules/stores/api'
import AppAddressForm from 'components/common/AppAddressForm.vue'

const { has } = usePermissions()
const notify = useNotify()
const canWrite = computed(() => has(Permissions.StoresWrite))

const loading = ref(true)
const saving = ref(false)
const switching = ref(false)
const multiStore = ref(false)
const storeCount = ref(0)
const storeId = ref(null)
const entity = ref(null)      // the full StoreDto, so hidden fields are sent back unchanged
const original = ref(null)
const form = ref(blank())

const ADDRESS_KEYS = ['countryCode', 'stateProvince', 'city', 'addressLine1', 'addressLine2', 'landmark', 'postalCode']

function blank () {
  return {
    name: '',
    displayName: '',
    hours: '',
    contactPhone: '',
    contactEmail: '',
    notificationEmail: '',
    countryCode: 'US',
    stateProvince: '',
    city: '',
    addressLine1: '',
    addressLine2: '',
    landmark: '',
    postalCode: '',
    pickupEnabled: false,
    guestOrderingEnabled: true,
    cashOnDeliveryEnabled: false,
    bankTransferEnabled: false
  }
}

const rules = {
  name: { required, maxLength: maxLength(200) },
  contactEmail: { required, email },
  notificationEmail: { required }
}
const v$ = useVuelidate(rules, form)

const dirty = computed(() => JSON.stringify(form.value) !== JSON.stringify(original.value))

const storeAddress = computed({
  get: () => Object.fromEntries(ADDRESS_KEYS.map((k) => [k, form.value[k]])),
  set: (v) => { for (const k of ADDRESS_KEYS) form.value[k] = v?.[k] || '' }
})

function apply (info) {
  multiStore.value = info?.multiStoreEnabled === true
  storeCount.value = info?.storeCount || 0
  const s = info?.store || null
  entity.value = s
  storeId.value = s?.id || null
  const f = blank()
  if (s) {
    for (const k of Object.keys(f)) {
      if (typeof f[k] === 'boolean') f[k] = s[k] === true
      else f[k] = s[k] ?? ''
    }
  }
  form.value = f
  original.value = JSON.parse(JSON.stringify(f))
  v$.value.$reset()
}

function reset () {
  if (original.value) form.value = JSON.parse(JSON.stringify(original.value))
  v$.value.$reset()
}

async function load () {
  loading.value = true
  try {
    apply(await storeInformationApi.get())
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function payload () {
  const f = form.value
  const e = entity.value || {}
  const text = (v) => (v && String(v).trim()) || null
  return {
    // Hidden multi-store fields go back as they are.
    timeZone: e.timeZone || 'America/New_York',
    currencyDisplay: e.currencyDisplay || null,
    isEnabled: e.id ? e.isEnabled !== false : true,
    maintenanceMode: e.maintenanceMode === true,
    deliveryZoneJson: e.deliveryZoneJson || null,
    orderCapacityLimit: e.orderCapacityLimit ?? null,
    operatingHoursJson: e.operatingHoursJson || null,
    latitude: e.latitude ?? null,
    longitude: e.longitude ?? null,
    // Edited here.
    name: f.name.trim(),
    displayName: text(f.displayName),
    hours: text(f.hours),
    contactPhone: text(f.contactPhone),
    contactEmail: text(f.contactEmail),
    notificationEmail: text(f.notificationEmail),
    countryCode: f.countryCode ? String(f.countryCode).toUpperCase() : null,
    stateProvince: text(f.stateProvince),
    city: text(f.city),
    addressLine1: text(f.addressLine1),
    addressLine2: text(f.addressLine2),
    landmark: text(f.landmark),
    postalCode: text(f.postalCode),
    pickupEnabled: f.pickupEnabled,
    guestOrderingEnabled: f.guestOrderingEnabled,
    cashOnDeliveryEnabled: f.cashOnDeliveryEnabled,
    bankTransferEnabled: f.bankTransferEnabled
  }
}

async function save () {
  if (!(await v$.value.$validate())) {
    notify.error('Please fix the highlighted fields.')
    return
  }
  saving.value = true
  try {
    if (storeId.value) await storeApi.update(storeId.value, payload())
    else await storeApi.create(payload())
    apply(await storeInformationApi.get())
    notify.success('Store information saved.')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function switchMode (on) {
  const ok = await confirmation({
    title: on ? 'Turn on multiple stores?' : 'Use a single store?',
    message: on
      ? 'The Stores list, delivery zones, per-store stock and store pickers come back, and orders are routed between stores by zone, stock and distance.'
      : 'Orders will always go to the first enabled store and the store pickers on other pages are hidden. No store data is deleted.',
    okLabel: on ? 'Turn on' : 'Use one store'
  })
  if (!ok) return
  switching.value = true
  try {
    const info = await storeInformationApi.setMultiStore(on)
    multiStore.value = info?.multiStoreEnabled === true
    setStoreMode({ multiStoreEnabled: multiStore.value })
    notify.success(multiStore.value ? 'Multiple stores turned on.' : 'Single-store mode turned on.')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    switching.value = false
  }
}

onMounted(load)
</script>
