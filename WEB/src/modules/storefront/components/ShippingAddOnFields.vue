<template>
  <!-- Shipping add-ons laid out like the legacy shipping-method step: a No/Yes question per add-on, the
       liability note under insurance and (non-FFL only, as before) the admin-authored USPS fee schedule. -->
  <div class="sf-addons">
    <div v-if="addOns.signatureAvailable" class="q-mb-md">
      <div class="text-body2 q-mb-xs">Require Signature? {{ format(addOns.signatureFee) }}</div>
      <q-select
        :model-value="signature"
        :options="yesNo"
        emit-value
        map-options
        outlined
        dense
        :disable="disable"
        @update:model-value="$emit('change', 'signature', $event)"
      />
    </div>

    <div v-if="addOns.insuranceAvailable">
      <div class="text-body2 q-mb-xs">
        Add USPS Shipping Insurance? +{{ format(addOns.insuranceFee) }} (Based On Declared Value)
      </div>
      <q-select
        :model-value="insurance"
        :options="yesNo"
        emit-value
        map-options
        outlined
        dense
        :disable="disable"
        @update:model-value="$emit('change', 'insurance', $event)"
      />
      <div v-if="addOns.insuranceNote" class="text-caption text-grey-6 q-mt-sm">{{ addOns.insuranceNote }}</div>
      <!-- eslint-disable-next-line vue/no-v-html -->
      <div v-if="showSchedule && scheduleHtml" class="sf-addons__schedule text-body2 q-mt-xs" v-html="scheduleHtml" />
    </div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
import { useCurrency } from 'modules/storefront/composables/useCurrency'
import { sanitizeCmsHtml } from 'modules/storefront/catalog-cms-api'

const props = defineProps({
  addOns: { type: Object, required: true },
  signature: { type: Boolean, default: false },
  insurance: { type: Boolean, default: false },
  disable: { type: Boolean, default: false },
  // The legacy site printed the schedule under the non-FFL question only.
  showSchedule: { type: Boolean, default: false }
})
defineEmits(['change'])

const { format } = useCurrency()
const yesNo = [
  { label: 'No', value: false },
  { label: 'Yes', value: true }
]
const scheduleHtml = computed(() => sanitizeCmsHtml(props.addOns.insuranceScheduleHtml || ''))
</script>

<style scoped>
.sf-addons__schedule :deep(table) {
  width: 100%;
  border-collapse: collapse;
}
.sf-addons__schedule :deep(td) {
  padding: 2px 0;
  vertical-align: top;
}
</style>
