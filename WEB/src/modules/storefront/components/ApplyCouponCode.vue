<template>
  <div class="sf-coupon-code">
    <!-- Applied -->
    <div v-if="appliedCode" class="row items-center no-wrap q-gutter-sm">
      <q-icon name="o_local_offer" color="positive" size="20px" />
      <div class="col">
        <div class="text-weight-medium" style="font-family: monospace; letter-spacing: 1px">{{ appliedCode }}</div>
        <div class="text-caption text-grey-7">Coupon code applied</div>
      </div>
      <q-btn flat dense no-caps color="grey-8" label="Remove" :loading="busy" @click="remove" />
    </div>

    <!-- Entry -->
    <template v-else>
      <q-expansion-item v-if="collapsible" v-model="open" dense dense-toggle icon="o_local_offer" label="Have a coupon code?" header-class="q-px-none text-primary">
        <div class="q-pt-sm"><EntryRow /></div>
      </q-expansion-item>
      <EntryRow v-else />
      <div v-if="error" class="text-negative text-caption q-mt-xs">{{ error }}</div>
    </template>
  </div>
</template>

<script setup>
/*
 * "Have a coupon code?" for the checkout summary (Promotions → coupon codes). Applies the code to the shopper's
 * cart, the same call the cart page uses; the checkout quote and the placed order price the cart's coupon, so
 * the parent re-quotes on `changed`. One coupon per cart: a new code replaces the old one.
 */
import { ref, h } from 'vue'
import { QInput, QBtn } from 'quasar'
import { useCart } from 'modules/storefront/composables/useCart'
import { getApiErrorMessage } from 'services/api'

defineProps({
  /** The cart's applied coupon code, or null. */
  appliedCode: { type: String, default: null },
  collapsible: { type: Boolean, default: false }
})
const emit = defineEmits(['changed'])

const { applyCoupon, removeCoupon } = useCart()
const code = ref('')
const busy = ref(false)
const error = ref('')
const open = ref(false)

async function apply () {
  if (!code.value.trim() || busy.value) return
  busy.value = true
  error.value = ''
  try {
    await applyCoupon(code.value.trim())
    code.value = ''
    emit('changed')
  } catch (err) {
    error.value = getApiErrorMessage(err) || 'This coupon code is not valid.'
  } finally {
    busy.value = false
  }
}

async function remove () {
  busy.value = true
  error.value = ''
  try {
    await removeCoupon()
    emit('changed')
  } catch (err) {
    error.value = getApiErrorMessage(err)
  } finally {
    busy.value = false
  }
}

// Inline render function so the entry row can sit inside or outside the expansion item.
const EntryRow = () => h('div', { class: 'row no-wrap q-gutter-sm items-start' }, [
  h(QInput, {
    class: 'col',
    dense: true,
    outlined: true,
    modelValue: code.value,
    'onUpdate:modelValue': (v) => { code.value = v; error.value = '' },
    placeholder: 'Coupon code',
    autocomplete: 'off',
    spellcheck: false,
    inputStyle: { textTransform: 'uppercase', fontFamily: 'monospace' },
    onKeyup: (e) => { if (e.key === 'Enter') apply() },
    error: !!error.value,
    hideBottomSpace: true
  }),
  h(QBtn, { unelevated: true, noCaps: true, color: 'primary', label: 'Apply', loading: busy.value, disable: !code.value.trim(), onClick: apply })
])
</script>
