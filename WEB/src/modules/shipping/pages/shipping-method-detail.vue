<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New shipping method' : (entity?.name || 'Shipping method')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Shipping', to: { name: 'admin-shipping' } },
        { label: isCreate ? 'New method' : (entity?.name || 'Shipping method') }
      ]"
      :status="!isCreate && entity ? (form.isEnabled ? 'On' : 'Off') : ''"
      :status-color="form.isEnabled ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'admin-shipping', query: { tab: 'methods' } })"
    >
      <template #actions>
        <q-chip
          v-if="saveStatus"
          :icon="saveStatus.icon"
          :color="saveStatus.chip"
          :text-color="saveStatus.text"
          square
          dense
          class="q-mr-sm text-caption"
        >
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />
          {{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />

    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">
      Shipping method not found.
    </q-banner>

    <template v-if="isCreate || entity">
      <div v-if="!isCreate" class="row items-center text-caption text-grey-5 q-mb-sm q-px-xs">
        <q-icon name="o_cloud_sync" size="16px" class="q-mr-xs" />
        Changes are saved automatically as you edit — no need to press save.
      </div>

      <q-card flat bordered class="app-section">
        <q-tabs
          v-model="tab"
          align="left"
          active-color="primary"
          indicator-color="primary"
          class="text-grey-7 app-detail-tabs"
          no-caps
          inline-label
        >
          <q-tab name="general" icon="o_local_shipping" label="General" />
          <q-tab v-if="!isPhpType" name="zones" icon="o_map" label="Zone rates" :disable="isCreate" />
        </q-tabs>

        <q-separator />

        <q-tab-panels v-model="tab" animated keep-alive>
          <!-- ============ GENERAL: PHP built-in types (Free / Flat / Table / Pickup) ============
               The PHP Settings → Shipping form, as it was on Integrations → Shipping. Transit days,
               display order, the "free over" threshold and zone rates aren't on it and stay as stored. -->
          <q-tab-panel v-if="isPhpType" name="general" class="q-gutter-y-sm">
            <div class="row q-col-gutter-md">
              <div class="col-12 col-md-6">
                <AppSelect v-model="form.isEnabled" label="Active" :options="ACTIVE_OPTIONS" :disable="!canWrite" />
              </div>
              <div class="col-12 col-md-6">
                <AppSelect v-model="form.methodType" label="Type" :options="shippingMethodTypeOptions" :disable="!canWrite" @update:model-value="onTypeChanged" />
              </div>
              <div class="col-12 col-md-6">
                <AppTextField v-model="form.name" label="Display name" required :v="v$.name" maxlength="200" placeholder="e.g. Standard Shipping" :disable="!canWrite">
                  <template #hint><span class="text-caption text-grey-7">What the buyer sees at checkout.</span></template>
                </AppTextField>
              </div>

              <!-- Flat rate: PHP "Per Order / Per Item" + price -->
              <template v-if="form.methodType === 'FlatRate'">
                <div class="col-12 col-md-6">
                  <AppSelect v-model="form.flatRatePerItem" label="Charge" :options="PER_OPTIONS" :disable="!canWrite" />
                </div>
                <div class="col-12 col-md-6">
                  <AppTextField v-model="form.flatRate" label="Price (USD)" type="number" step="0.01" min="0" placeholder="0.00" :disable="!canWrite">
                    <template #hint><span class="text-caption text-grey-7">{{ form.flatRatePerItem ? 'Charged for each shippable item (gift certificates excluded).' : 'Charged once per order.' }}</span></template>
                  </AppTextField>
                </div>
              </template>

              <!-- Table rate: PHP "Weight / Price" -->
              <div v-if="form.methodType === 'TableRate'" class="col-12 col-md-6">
                <AppSelect v-model="form.tableRateBy" label="Rate by" :options="BY_OPTIONS" :disable="!canWrite" @update:model-value="syncTableRates" />
              </div>

              <div class="col-12 col-md-6">
                <AppTextField v-model="form.handlingFee" label="Handling fee (USD)" type="number" step="0.01" min="0" placeholder="0.00" :disable="!canWrite">
                  <template #hint><span class="text-caption text-grey-7">Added to this method's price at checkout.</span></template>
                </AppTextField>
              </div>
              <div class="col-12 col-md-6">
                <AppTextField v-model="form.minimumOrderAmount" label="Minimum order amount (USD)" type="number" step="0.01" min="0" placeholder="No minimum" :disable="!canWrite">
                  <template #hint><span class="text-caption text-grey-7">{{ minimumHint }}</span></template>
                </AppTextField>
              </div>

              <div class="col-12 col-md-6">
                <AppSelect v-model="shipToScope" label="Ship to" :options="SCOPE_OPTIONS" :disable="!canWrite" @update:model-value="onScopeChanged" />
              </div>
              <div v-if="shipToScope === 'specific'" class="col-12 col-md-6">
                <q-select
                  v-model="form.shipToCountries"
                  label="Specific countries"
                  outlined dense multiple use-chips use-input emit-value map-options
                  input-debounce="0"
                  :options="countryList"
                  :disable="!canWrite"
                  :error="!(form.shipToCountries || []).length"
                  error-message="Pick at least one country. Until then the method ships to all countries."
                  @filter="filterCountries"
                />
              </div>
            </div>

            <!-- Table rate rows: PHP table-rates page (min / max / rate) -->
            <template v-if="form.methodType === 'TableRate'">
              <q-separator class="q-my-md" />
              <div class="row items-center justify-between q-mb-xs">
                <div class="text-subtitle2">{{ form.tableRateBy === 'Price' ? 'Rates by order subtotal (USD)' : 'Rates by total weight (lb)' }}</div>
                <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="Add rate" @click="addTableRate" />
              </div>
              <div v-for="(t, i) in tableRates" :key="i" class="row items-center q-col-gutter-sm q-mb-xs no-wrap">
                <div class="col"><q-input v-model="t.min" dense outlined type="number" min="0" step="0.01" label="Min" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col"><q-input v-model="t.max" dense outlined type="number" min="0.01" step="0.01" label="Max" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col"><q-input v-model="t.rate" dense outlined type="number" min="0" step="0.01" label="Rate (USD)" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col-auto"><q-btn v-if="canWrite" flat dense round size="sm" icon="o_delete" color="negative" aria-label="Remove rate" @click="removeTableRate(i)" /></div>
              </div>
              <div v-if="!tableRates.length" class="text-caption text-grey-6">No rates yet. Add at least one range.</div>
              <div v-if="tableRateError" class="text-negative text-caption">{{ tableRateError }}</div>
              <div class="text-caption text-grey-7">An order outside every range is not offered this method.</div>
            </template>

            <div v-if="form.methodType === 'Pickup'" class="text-caption text-grey-7 q-mt-sm">
              Offered as "Pick up in store" at checkout. Which stores take pickups is set on each store.
            </div>
          </q-tab-panel>

          <!-- ============ GENERAL: other types (weight / price tiers, size-based) ============ -->
          <q-tab-panel v-else name="general" class="q-gutter-y-sm">
            <AppTextField v-model="form.name" label="Display name" required :v="v$.name" placeholder="e.g. Standard Shipping" :disable="!canWrite" />
            <AppSelect v-model="form.methodType" label="Type" :options="shippingMethodTypeOptions" :disable="!canWrite" @update:model-value="onTypeChanged" />

            <template v-if="form.methodType === 'FlatRate'">
              <AppSelect
                v-model="form.flatRatePerItem"
                label="Charged"
                :options="[{ label: 'Per order', value: false }, { label: 'Per item (price × quantity, gift certificates excluded)', value: true }]"
                :disable="!canWrite"
              />
              <AppTextField v-model="form.flatRate" label="Price" type="number" step="0.01" placeholder="e.g. 5.00" :disable="!canWrite" />
            </template>

            <!-- Size-based: legacy "Custom" method -->
            <template v-if="form.methodType === 'SizeBased'">
              <div class="text-caption text-grey-7 q-mb-sm">
                Charges the highest tier among the cart's items, read from each product's
                <b>Shipping Package Size</b> specification.
              </div>
              <div class="row items-center justify-between q-mt-sm q-mb-xs">
                <AppFieldLabel label="Size tiers" />
                <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="Add tier" @click="addSizeTier" />
              </div>
              <div v-for="(t, i) in sizeTiers" :key="i" class="row items-center q-col-gutter-sm q-mb-xs no-wrap">
                <div class="col"><q-select v-model="t.size" dense outlined :options="SIZE_OPTIONS" label="Shipping size" use-input new-value-mode="add-unique" hide-dropdown-icon :disable="!canWrite" @update:model-value="syncSizeTiers" /></div>
                <div class="col"><q-input v-model.number="t.rate" dense outlined type="number" step="0.01" label="Rate" :disable="!canWrite" @update:model-value="syncSizeTiers" /></div>
                <div class="col-auto"><q-btn v-if="canWrite" flat dense round size="sm" icon="o_delete" color="negative" @click="removeSizeTier(i)" /></div>
              </div>
              <div class="row q-col-gutter-sm q-mt-xs">
                <div class="col-12 col-md-6"><AppTextField v-model="form.flatRate" label="Rate when size is blank / other" type="number" step="0.01" placeholder="e.g. 9.50" :disable="!canWrite" /></div>
                <div class="col-12 col-md-6"><AppTextField v-model="form.fflFlatRate" label="FFL items flat rate" type="number" step="0.01" placeholder="e.g. 40.00 (blank = price FFL items by size)" :disable="!canWrite" /></div>
              </div>
              <q-toggle v-model="form.internationalViaUsps" label="Outside the US, charge the cheapest USPS international rate as &quot;International Shipping&quot;" color="primary" :disable="!canWrite" />
              <div v-if="form.internationalViaUsps" class="row q-col-gutter-sm">
                <div class="col-12 col-md-6">
                  <AppTextField v-model="form.internationalFallbackRate" label="International fallback rate (USD)" type="number" step="0.01" min="0" placeholder="Blank = hide the method" :disable="!canWrite" />
                  <div class="text-caption text-grey-6 q-mt-xs">Charged when USPS can't quote. Blank hides the method, so checkout says no delivery options rather than shipping free.</div>
                </div>
              </div>
            </template>

            <!-- Table rate: PHP min / max / rate rows -->
            <template v-if="form.methodType === 'TableRate'">
              <AppSelect
                v-model="form.tableRateBy"
                label="Table by"
                :options="[{ label: 'Weight (lb)', value: 'Weight' }, { label: 'Price (order subtotal)', value: 'Price' }]"
                :disable="!canWrite"
              />
              <div class="row items-center justify-between q-mt-sm q-mb-xs">
                <AppFieldLabel :label="form.tableRateBy === 'Weight' ? 'Table rates (total weight, lb)' : 'Table rates (order subtotal, USD)'" />
                <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="Add rate" @click="addTableRate" />
              </div>
              <div v-for="(t, i) in tableRates" :key="i" class="row items-center q-col-gutter-sm q-mb-xs no-wrap">
                <div class="col"><q-input v-model="t.min" dense outlined type="number" min="0" step="0.01" label="Min" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col"><q-input v-model="t.max" dense outlined type="number" min="0.01" step="0.01" label="Max" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col"><q-input v-model="t.rate" dense outlined type="number" min="0" step="0.01" label="Rate" :disable="!canWrite" @update:model-value="syncTableRates" /></div>
                <div class="col-auto"><q-btn v-if="canWrite" flat dense round size="sm" icon="o_delete" color="negative" aria-label="Remove rate" @click="removeTableRate(i)" /></div>
              </div>
              <div v-if="tableRateError" class="text-negative text-caption">{{ tableRateError }}</div>
              <div class="text-caption text-grey-7">An order outside every range is not offered this method.</div>
            </template>

            <div v-if="form.methodType === 'Pickup'" class="text-caption text-grey-7">
              Used for "Pick up in store" at checkout. Which stores offer it is set on each store.
            </div>

            <AppTextField v-if="form.methodType === 'FreeShipping'" v-model="form.freeShippingThreshold" label="Free over" type="number" step="0.01" placeholder="Order total for free shipping" :disable="!canWrite" />

            <!-- Weight/price rate tiers -->
            <template v-if="isTiered">
              <div class="row items-center justify-between q-mt-sm q-mb-xs">
                <AppFieldLabel :label="form.methodType === 'WeightBased' ? 'Weight tiers (kg)' : 'Price tiers (order total)'" />
                <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="Add tier" @click="addTier" />
              </div>
              <div v-for="(t, i) in tiers" :key="i" class="row items-center q-col-gutter-sm q-mb-xs no-wrap">
                <div class="col"><q-input v-model.number="t.upTo" dense outlined type="number" step="0.01" :label="form.methodType === 'WeightBased' ? 'Up to kg' : 'Up to total'" :disable="!canWrite" @update:model-value="syncTiers" /></div>
                <div class="col"><q-input v-model.number="t.rate" dense outlined type="number" step="0.01" label="Rate" :disable="!canWrite" @update:model-value="syncTiers" /></div>
                <div class="col-auto"><q-btn v-if="canWrite" flat dense round size="sm" icon="o_delete" color="negative" @click="removeTier(i)" /></div>
              </div>
              <div v-if="!tiers.length" class="text-grey-6 text-caption q-mb-sm">No tiers yet — add one or more brackets.</div>
            </template>

            <q-separator class="q-my-md" />
            <div class="row q-col-gutter-sm items-center">
              <div class="col-6 col-md-3"><AppTextField v-model="form.transitDays" label="Delivery time (days)" type="number" placeholder="e.g. 5" :disable="!canWrite" /></div>
              <div class="col-6 col-md-3"><AppTextField v-model="form.displayOrder" label="Display order" type="number" :disable="!canWrite" /></div>
              <div class="col-auto q-mt-md"><q-toggle v-model="form.isEnabled" label="Enabled" color="primary" :disable="!canWrite" /></div>
            </div>
            <div class="text-caption text-grey-7">
              Shown to customers at checkout, and used to score this method when shipping selection is automatic.
              Leave blank if unknown.
            </div>

            <!-- Common method settings (AD-04): the same three every carrier method has. -->
            <q-separator class="q-my-md" />
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-md-4">
                <AppTextField v-model="form.handlingFee" label="Handling fee (USD)" type="number" step="0.01" min="0" placeholder="0.00" :disable="!canWrite" />
                <div class="text-caption text-grey-7">Added to this method's price at checkout.</div>
              </div>
              <div class="col-12 col-md-4">
                <AppTextField v-model="form.minimumOrderAmount" label="Minimum order amount (USD)" type="number" step="0.01" min="0" placeholder="No minimum" :disable="!canWrite" />
                <div class="text-caption text-grey-7">Hidden below this order subtotal.</div>
              </div>
              <div class="col-12 col-md-4">
                <q-select
                  v-model="form.shipToCountries"
                  label="Ship-to countries"
                  outlined dense multiple use-chips use-input emit-value map-options
                  input-debounce="0"
                  :options="countryList"
                  :disable="!canWrite"
                  :hint="(form.shipToCountries || []).length ? 'Only these countries.' : 'All countries. Pick some to limit it.'"
                  @filter="filterCountries"
                />
              </div>
            </div>
          </q-tab-panel>

          <!-- ============ ZONE RATES ============ -->
          <q-tab-panel name="zones" class="q-gutter-y-sm">
            <div class="text-body2 text-grey-7 q-mb-sm">Optional per-zone override rate (blank = the method's default rate applies).</div>
            <div v-if="!form.zoneRates.length" class="text-grey-6 text-caption q-mb-sm">No shipping zones defined yet.</div>
            <div v-for="z in form.zoneRates" :key="z.shippingZoneId" class="row items-center q-col-gutter-sm q-mb-xs no-wrap">
              <div class="col text-body2">{{ z.name }}</div>
              <div class="col-4"><q-input v-model.number="z.rate" dense outlined type="number" step="0.01" placeholder="Rate" :disable="!canWrite" /></div>
            </div>
          </q-tab-panel>
        </q-tab-panels>

        <template v-if="isCreate">
          <q-separator />
          <q-card-actions class="q-pa-md">
            <div class="text-caption text-grey-7">Create the method to unlock per-zone rates — all auto-saved from then on.</div>
            <q-space />
            <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create method" :loading="creating" @click="create" />
          </q-card-actions>
        </template>
      </q-card>
    </template>

    <AppRecordMeta entity-type="shipping-method" :record-id="entity?.id" />
  </q-page>
</template>

<script setup>
/*
 * Shipping method create + manage page (full-page auto-save via useDetailForm). Tiers serialize into
 * form.tiersJson and per-zone override rates live in form.zoneRates, so both auto-save via the deep
 * form watch. Zone list is loaded and merged with any existing overrides.
 */
import { ref, computed, watch } from 'vue'
import { useRouter } from 'vue-router'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength } from 'validators'
import { useAddress } from 'composables/useAddress'
import { shippingMethodApi, shippingZoneApi, shippingMethodTypeOptions } from 'modules/shipping/api'
import AppDetailHeader from 'components/common/AppDetailHeader.vue'
import AppTextField from 'components/common/AppTextField.vue'
import AppSelect from 'components/common/AppSelect.vue'
import AppFieldLabel from 'components/common/AppFieldLabel.vue'

const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Stores.Write'))

const tab = ref('general')

function num (v) { if (v === '' || v == null) return null; const n = Number(v); return Number.isFinite(n) ? n : null }

// Tier grid (view) — serialized into form.tiersJson so edits auto-save.
const tiers = ref([])
function parseTiers (json) {
  try { const a = json ? JSON.parse(json) : []; return Array.isArray(a) ? a.map((t) => ({ upTo: t.upTo ?? null, rate: t.rate ?? null })) : [] } catch (e) { return [] }
}
function syncTiers () {
  const clean = tiers.value.filter((t) => t.upTo != null && t.rate != null).map((t) => ({ upTo: Number(t.upTo), rate: Number(t.rate) }))
  form.tiersJson = clean.length ? JSON.stringify(clean) : null
}
function addTier () { tiers.value.push({ upTo: null, rate: null }) }
function removeTier (i) { tiers.value.splice(i, 1); syncTiers() }

// Table rates (PHP): [{ min, max, rate }]. Only a complete, non-overlapping table is written to the form.
const tableRates = ref([])
const tableRateError = ref('')
function parseTableRates (json) {
  try { const a = json ? JSON.parse(json) : []; return Array.isArray(a) ? a.map((t) => ({ min: t.min ?? null, max: t.max ?? null, rate: t.rate ?? null })) : [] } catch (e) { return [] }
}
function syncTableRates () {
  const rows = tableRates.value.map((t) => ({ min: num(t.min), max: num(t.max), rate: num(t.rate) }))
  const sorted = [...rows].sort((a, b) => a.min - b.min)
  if (rows.some((t) => t.min === null || t.max === null || t.rate === null)) tableRateError.value = 'Fill in min, max and rate on every row (saved once complete).'
  else if (rows.some((t) => t.min < 0 || t.max < 0.01 || t.max < t.min || t.rate < 0)) tableRateError.value = 'Max must be at least min, and nothing may be negative.'
  else if (sorted.some((t, i) => i > 0 && t.min < sorted[i - 1].max)) tableRateError.value = 'Two ranges overlap.'
  else {
    tableRateError.value = ''
    form.tiersJson = sorted.length ? JSON.stringify(sorted) : null
  }
}
function addTableRate () { tableRates.value.push({ min: null, max: null, rate: null }) }
function removeTableRate (i) { tableRates.value.splice(i, 1); syncTableRates() }

const { countryOptions } = useAddress()
const countryList = ref(countryOptions)
function filterCountries (val, update) {
  update(() => {
    const q = (val || '').trim().toLowerCase()
    countryList.value = q ? countryOptions.filter((c) => c.label.toLowerCase().includes(q) || String(c.value).toLowerCase() === q) : countryOptions
  })
}

// Size tiers (SizeBased) — [{ size, rate }] keyed by the "Shipping Package Size" option value.
const SIZE_OPTIONS = ['Free', 'Small', 'Medium', 'Large', 'Extra Large']
const LEGACY_SIZE_TIERS = [
  { size: 'Free', rate: 0 }, { size: 'Small', rate: 9.5 }, { size: 'Medium', rate: 16.5 },
  { size: 'Large', rate: 22.5 }, { size: 'Extra Large', rate: 28 }
]
const sizeTiers = ref([])
function parseSizeTiers (json) {
  try { const a = json ? JSON.parse(json) : []; return Array.isArray(a) ? a.filter((t) => t.size != null).map((t) => ({ size: t.size, rate: t.rate ?? null })) : [] } catch (e) { return [] }
}
function syncSizeTiers () {
  const clean = sizeTiers.value.filter((t) => t.size && t.rate != null && t.rate !== '').map((t) => ({ size: String(t.size).trim(), rate: Number(t.rate) }))
  form.tiersJson = clean.length ? JSON.stringify(clean) : null
}
function addSizeTier () { sizeTiers.value.push({ size: null, rate: null }) }
function removeSizeTier (i) { sizeTiers.value.splice(i, 1); syncSizeTiers() }

// Switching type re-serializes the matching grid so a weight tier list never reaches a size-based method
// (or vice versa). A fresh size-based method starts from the legacy site's tiers.
function onTypeChanged (type) {
  if (type === 'SizeBased') {
    if (!sizeTiers.value.length) sizeTiers.value = LEGACY_SIZE_TIERS.map((t) => ({ ...t }))
    syncSizeTiers()
  } else if (type === 'WeightBased' || type === 'PriceBased') {
    syncTiers()
  } else if (type === 'TableRate') {
    form.tableRateBy = form.tableRateBy || 'Weight'
    form.tiersJson = null
    syncTableRates()
  } else {
    form.tiersJson = null
  }
}

// Per-zone rates: form.zoneRates = [{ shippingZoneId, name, rate }], merged from all zones + existing.
const allZones = ref([])
async function loadZones () {
  try {
    const r = await shippingZoneApi.list({ page: 1, pageSize: 200 })
    allZones.value = Array.isArray(r) ? r : r?.items || []
  } catch (e) { allZones.value = [] }
}
function syncZones (existing) {
  const byZone = {}
  for (const zr of existing || []) byZone[zr.shippingZoneId] = zr.rate
  form.zoneRates = allZones.value.map((z) => ({ shippingZoneId: z.id, name: z.name, rate: byZone[z.id] ?? null }))
}

const isTiered = computed(() => form.methodType === 'WeightBased' || form.methodType === 'PriceBased')

// The PHP built-in types get the PHP Settings → Shipping form (formerly Integrations → Shipping).
const PHP_TYPES = ['FreeShipping', 'FlatRate', 'TableRate', 'Pickup']
const isPhpType = computed(() => PHP_TYPES.includes(form.methodType))
const ACTIVE_OPTIONS = [{ label: 'Enabled', value: true }, { label: 'Disabled', value: false }]
const PER_OPTIONS = [{ label: 'Per order', value: false }, { label: 'Per item', value: true }]
const BY_OPTIONS = [{ label: 'Weight', value: 'Weight' }, { label: 'Price', value: 'Price' }]
const SCOPE_OPTIONS = [{ label: 'All countries', value: 'all' }, { label: 'Specific countries', value: 'specific' }]
const minimumHint = computed(() => form.methodType === 'FreeShipping'
  ? 'Free shipping is offered once the order total (after discounts) reaches this.'
  : 'Hidden below this order total (after discounts).')

// "All countries" is stored as an empty list, so the scope is view state: picking All clears the list.
const shipToScope = ref('all')
function onScopeChanged (v) { if (v === 'all') form.shipToCountries = [] }

function buildPayload (f) {
  return {
    name: (f.name || '').trim(),
    methodType: f.methodType,
    flatRate: f.methodType === 'FlatRate' || f.methodType === 'SizeBased' ? num(f.flatRate) : null,
    flatRatePerItem: f.methodType === 'FlatRate' && !!f.flatRatePerItem,
    fflFlatRate: f.methodType === 'SizeBased' ? num(f.fflFlatRate) : null,
    internationalViaUsps: f.methodType === 'SizeBased' && !!f.internationalViaUsps,
    internationalFallbackRate: f.methodType === 'SizeBased' && f.internationalViaUsps ? num(f.internationalFallbackRate) : null,
    tableRateBy: f.methodType === 'TableRate' ? f.tableRateBy || 'Weight' : null,
    freeShippingThreshold: f.methodType === 'FreeShipping' ? num(f.freeShippingThreshold) : null,
    tiersJson: f.tiersJson || null,
    transitDays: num(f.transitDays),
    handlingFee: num(f.handlingFee),
    minimumOrderAmount: num(f.minimumOrderAmount),
    shipToCountries: f.shipToCountries || [],
    isEnabled: f.isEnabled,
    displayOrder: num(f.displayOrder) || 0,
    zoneRates: (f.zoneRates || []).filter((z) => z.rate != null && z.rate !== '').map((z) => ({ shippingZoneId: z.shippingZoneId, rate: Number(z.rate) }))
  }
}

const {
  form, v$, entity, loading, creating, isCreate, saveStatus, create
} = useDetailForm({
  createRouteName: 'shipping-method-new',
  detailRouteName: 'shipping-method-detail',
  entityLabel: 'method',
  api: shippingMethodApi,
  buildPayload,
  empty: {
    name: '', methodType: 'FlatRate', flatRate: null, freeShippingThreshold: null,
    tiersJson: null, transitDays: null, isEnabled: true, displayOrder: 0, zoneRates: [],
    flatRatePerItem: false, tableRateBy: null, fflFlatRate: null, internationalViaUsps: false, internationalFallbackRate: null,
    handlingFee: null, minimumOrderAmount: null, shipToCountries: []
  },
  rules: { name: { required, maxLength: maxLength(200) } },
  afterLoad: async (e) => {
    tableRates.value = e.methodType === 'TableRate' ? parseTableRates(e.tiersJson) : []
    tableRateError.value = ''
    shipToScope.value = (e.shipToCountries || []).length ? 'specific' : 'all'
    if (e.methodType === 'SizeBased') { sizeTiers.value = parseSizeTiers(e.tiersJson); tiers.value = [] } else { tiers.value = parseTiers(e.tiersJson); sizeTiers.value = [] }
    await loadZones()
    syncZones(e.zoneRates || [])
  },
  resetExtra: () => {
    tiers.value = []
    sizeTiers.value = []
    tableRates.value = []
    shipToScope.value = 'all'
    loadZones().then(() => syncZones([]))
  }
})

// A PHP type has no zone-rates tab: leave it if the type changes while it is open.
watch(isPhpType, (php) => { if (php && tab.value === 'zones') tab.value = 'general' })
</script>

<style scoped lang="scss">
.app-detail-tabs {
  :deep(.q-tab) { min-height: 44px; }
}
</style>
