/*
 * MSRP / "see your price" display — PHP parity (theme productList / detail: `@if(!Session::has('customer_id'))`).
 *
 * A visitor who is NOT signed in and looks at a product that has an MSRP sees
 *   MSRP: $3,679.00   (struck through)
 *   LOG IN OR ADD TO CART TO SEE YOUR PRICE
 * instead of the price. Signed-in customers, and products without an MSRP, show the normal price; on the
 * product page, Quick View and Compare a signed-in customer also sees an MSRP that is above the normal price.
 * The cart and checkout always show the real price ("add to cart to see your price").
 */
import { computed } from 'vue'
import { useCustomerAuthStore } from 'stores/customerAuth'

export const SEE_YOUR_PRICE_TEXT = 'Log in or add to cart to see your price'

export function useMsrpPricing () {
  const auth = useCustomerAuthStore()
  const signedIn = computed(() => !!auth.isAuthenticated)

  /** The MSRP to show instead of the price, or null when the price should show (signed in / no MSRP). */
  function guestMsrp (product, variant = null) {
    if (signedIn.value || !product) return null
    const msrp = Number((variant && variant.msrp) || product.msrp)
    return msrp > 0 ? msrp : null
  }

  /** The MSRP to strike through above a signed-in customer's price: only when it is above the normal price. */
  function customerMsrp (product, variant = null) {
    if (!signedIn.value || !product) return null
    const msrp = Number((variant && variant.msrp) || product.msrp)
    const normal = Number((variant && variant.price) ?? product.listPrice ?? product.price)
    return msrp > normal ? msrp : null
  }

  return { signedIn, guestMsrp, customerMsrp }
}

export default useMsrpPricing
