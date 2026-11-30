/*
 * Order Attributes (PHP parity): the active extra questions the checkout asks (dropdown / text field /
 * text area, optionally required). Fetched once per session; empty when none are set up.
 */
import { ref } from 'vue'
import { anonApi, unwrap } from 'services/api'

const attributes = ref([])
let promise = null

function ensure () {
  if (!promise) {
    promise = anonApi.get('/api/storefront/config/order-attributes')
      .then(unwrap)
      .then((list) => { attributes.value = Array.isArray(list) ? list : [] })
      .catch(() => { promise = null })
  }
  return promise
}

export function useOrderAttributes () {
  ensure()
  return { attributes, ready: ensure }
}
