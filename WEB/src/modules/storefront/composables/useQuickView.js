/*
 * Quick View (PHP parity: the eye button on product listings). One dialog lives in the storefront layout;
 * any product card opens it with the product it already has.
 */
import { ref } from 'vue'

const isOpen = ref(false)
const product = ref(null)

export function useQuickView () {
  function openQuickView (p) {
    product.value = p
    isOpen.value = true
  }
  return { isOpen, product, openQuickView }
}
