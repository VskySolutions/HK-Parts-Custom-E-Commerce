<template>
  <q-page class="app-page">
    <AppListHeader
      title="Country Settings"
      subtitle="Which countries buyers may use for their billing and shipping addresses."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Orders', to: '/orders' }, { label: 'Country Settings' }]"
    >
      <template #actions>
        <q-btn flat no-caps label="Reset" :disable="!dirty || saving" @click="reset" />
        <q-btn unelevated color="primary" no-caps icon="o_check" label="Save settings" :loading="saving" :disable="!canWrite || !dirty" @click="save" />
      </template>
    </AppListHeader>

    <AppSection>
      <div class="row items-center q-col-gutter-md q-mb-md">
        <div class="col-12 col-md-4">
          <q-input v-model="search" dense outlined clearable placeholder="Search countries">
            <template #prepend><q-icon name="o_search" /></template>
          </q-input>
        </div>
        <div class="col-12 col-md-3">
          <q-select v-model="show" dense outlined emit-value map-options :options="showOptions" label="Show" />
        </div>
        <div class="col-12 col-md-5 text-body2 text-muted">
          Billing off for {{ billingOff.size }} · shipping off for {{ shippingOff.size }} of {{ countries.length }} countries.
          A country switched off is hidden at checkout and in the customer address book, and refused when an order is placed.
        </div>
      </div>

      <q-table
        flat
        bordered
        dense
        row-key="value"
        :rows="visibleRows"
        :columns="columns"
        :loading="loading"
        :pagination="{ rowsPerPage: 50 }"
        :rows-per-page-options="[25, 50, 100, 0]"
      >
        <template #header-cell-billing="props">
          <q-th :props="props">
            Allow Billing
            <q-btn v-if="canWrite" flat dense round size="sm" icon="o_more_vert">
              <q-menu auto-close>
                <q-list dense>
                  <q-item clickable @click="setAll('billing', false)"><q-item-section>Yes for all listed</q-item-section></q-item>
                  <q-item clickable @click="setAll('billing', true)"><q-item-section>No for all listed</q-item-section></q-item>
                </q-list>
              </q-menu>
            </q-btn>
          </q-th>
        </template>
        <template #header-cell-shipping="props">
          <q-th :props="props">
            Allow Shipping
            <q-btn v-if="canWrite" flat dense round size="sm" icon="o_more_vert">
              <q-menu auto-close>
                <q-list dense>
                  <q-item clickable @click="setAll('shipping', false)"><q-item-section>Yes for all listed</q-item-section></q-item>
                  <q-item clickable @click="setAll('shipping', true)"><q-item-section>No for all listed</q-item-section></q-item>
                </q-list>
              </q-menu>
            </q-btn>
          </q-th>
        </template>
        <template #body-cell-billing="props">
          <q-td :props="props">
            <q-option-group
              inline dense :disable="!canWrite"
              :model-value="!billingOff.has(props.row.value)"
              :options="yesNo"
              @update:model-value="toggle('billing', props.row.value, !$event)"
            />
          </q-td>
        </template>
        <template #body-cell-shipping="props">
          <q-td :props="props">
            <q-option-group
              inline dense :disable="!canWrite"
              :model-value="!shippingOff.has(props.row.value)"
              :options="yesNo"
              @update:model-value="toggle('shipping', props.row.value, !$event)"
            />
          </q-td>
        </template>
      </q-table>
    </AppSection>
  </q-page>
</template>

<script setup>
/*
 * Country Settings (PHP parity: Settings → Country). One row per country with Allow Billing / Allow Shipping
 * Yes/No, like the PHP grid. Only the switched-off countries are stored; a country nobody touched is allowed.
 */
import { ref, computed, onMounted } from 'vue'
import { Country } from 'country-state-city'
import { countrySettingsApi } from 'modules/orders/settings-api'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'

const { has } = usePermissions()
const notify = useNotify()
const canWrite = computed(() => has(Permissions.OrdersWrite))

const countries = Country.getAllCountries()
  .map((c) => ({ label: c.name, value: c.isoCode }))
  .sort((a, b) => a.label.localeCompare(b.label))

const columns = [
  { name: 'label', label: 'Country', field: 'label', align: 'left', sortable: true },
  { name: 'value', label: 'Code', field: 'value', align: 'left', sortable: true },
  { name: 'billing', label: 'Allow Billing', field: (r) => !billingOff.value.has(r.value), align: 'center' },
  { name: 'shipping', label: 'Allow Shipping', field: (r) => !shippingOff.value.has(r.value), align: 'center' }
]
const yesNo = [{ label: 'Yes', value: true }, { label: 'No', value: false }]
const showOptions = [
  { label: 'All countries', value: 'all' },
  { label: 'Billing or shipping off', value: 'off' },
  { label: 'Billing and shipping allowed', value: 'on' }
]

const loading = ref(true)
const saving = ref(false)
const search = ref('')
const show = ref('all')
const billingOff = ref(new Set())
const shippingOff = ref(new Set())
const original = ref({ billing: [], shipping: [] })

const visibleRows = computed(() => {
  const term = (search.value || '').trim().toLowerCase()
  return countries.filter((c) => {
    if (term && !c.label.toLowerCase().includes(term) && c.value.toLowerCase() !== term) return false
    const off = billingOff.value.has(c.value) || shippingOff.value.has(c.value)
    if (show.value === 'off') return off
    if (show.value === 'on') return !off
    return true
  })
})

const sorted = (set) => [...set].sort()
const dirty = computed(() =>
  JSON.stringify(sorted(billingOff.value)) !== JSON.stringify(original.value.billing) ||
  JSON.stringify(sorted(shippingOff.value)) !== JSON.stringify(original.value.shipping))

function refFor (which) { return which === 'billing' ? billingOff : shippingOff }

function toggle (which, code, off) {
  const r = refFor(which)
  const next = new Set(r.value)
  if (off) next.add(code)
  else next.delete(code)
  r.value = next
}

// "Yes/No for all listed": applies to the rows the current search/filter shows.
function setAll (which, off) {
  const r = refFor(which)
  const next = new Set(r.value)
  for (const c of visibleRows.value) {
    if (off) next.add(c.value)
    else next.delete(c.value)
  }
  r.value = next
}

function apply (dto) {
  billingOff.value = new Set(dto.billingDisallowed || [])
  shippingOff.value = new Set(dto.shippingDisallowed || [])
  original.value = { billing: sorted(billingOff.value), shipping: sorted(shippingOff.value) }
}

function reset () {
  billingOff.value = new Set(original.value.billing)
  shippingOff.value = new Set(original.value.shipping)
}

async function load () {
  loading.value = true
  try {
    apply(await countrySettingsApi.get())
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function save () {
  saving.value = true
  try {
    apply(await countrySettingsApi.update({
      billingDisallowed: sorted(billingOff.value),
      shippingDisallowed: sorted(shippingOff.value)
    }))
    notify.success('Country settings updated successfully')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>
