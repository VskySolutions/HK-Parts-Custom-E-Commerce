/*
 * Country Settings (PHP parity: allow_billing / allow_shipping). The countries the admin switched off for
 * billing and for shipping, fetched once per session and shared. The checkout and the address book pass
 * them to AppAddressForm so a switched-off country is never offered; placement refuses it again server-side.
 *
 * Fails open (nothing switched off) if the endpoint is unreachable.
 */
import { ref } from 'vue'
import { anonApi, unwrap } from 'services/api'

const billingDisallowed = ref([])
const shippingDisallowed = ref([])
let promise = null

function ensure () {
  if (!promise) {
    promise = anonApi.get('/api/storefront/config/countries')
      .then(unwrap)
      .then((c) => {
        billingDisallowed.value = c?.billingDisallowed || []
        shippingDisallowed.value = c?.shippingDisallowed || []
      })
      .catch(() => { promise = null })
  }
  return promise
}

export function useCountrySettings () {
  ensure()
  return {
    billingDisallowed,
    shippingDisallowed,
    billingAllowed: (code) => !code || !billingDisallowed.value.includes(code.toUpperCase()),
    shippingAllowed: (code) => !code || !shippingDisallowed.value.includes(code.toUpperCase()),
    ready: ensure
  }
}
