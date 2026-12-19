<template>
  <q-dialog
    :model-value="modelValue"
    position="right"
    class="sf-cart-dialog"
    @update:model-value="$emit('update:modelValue', $event)"
  >
    <q-card class="storefront-root sf-cart-drawer column no-wrap">
      <!-- Header: fixed -->
      <div class="sf-cart-drawer__head">
        <span class="sf-cart-drawer__title">My Cart</span>
        <span class="sf-cart-drawer__count">{{ itemCount }}</span>
        <q-space />
        <button type="button" class="sf-cart-drawer__close" aria-label="Close cart" @click="close">
          <q-icon name="o_close" size="18px" />
        </button>
      </div>

      <!-- Items: the only part that scrolls -->
      <div class="sf-cart-drawer__body col">
        <div v-if="loading && !items.length" class="q-pa-lg text-center">
          <q-spinner size="28px" color="primary" />
        </div>

        <div v-else-if="!items.length" class="sf-cart-empty">
          <q-icon name="o_remove_shopping_cart" size="44px" />
          <div>Your cart is empty.</div>
          <router-link :to="{ name: 'shop-home' }" class="sf-btn sf-btn--primary sf-cart-btn" @click="close">Start shopping</router-link>
        </div>

        <ul v-else class="sf-cart-list">
          <li v-for="item in items" :key="item.id" class="sf-cart-item">
            <router-link :to="productTo(item)" class="sf-cart-item__media" :aria-label="item.productName" @click="close">
              <img v-if="item.imageUrl || item.primaryImageUrl" :src="$media(item.imageUrl || item.primaryImageUrl)" :alt="item.productName">
              <q-icon v-else name="o_image" size="28px" color="grey-5" />
            </router-link>

            <div class="sf-cart-item__info">
              <div class="sf-cart-item__top">
                <router-link class="sf-cart-item__name" :to="productTo(item)" @click="close">{{ item.productName }}</router-link>
                <button type="button" class="sf-cart-item__remove" :aria-label="`Remove ${item.productName}`" :disabled="busy[item.id]" @click="remove(item)">
                  <q-icon name="o_delete" size="18px" />
                </button>
              </div>

              <div class="sf-cart-item__unit">{{ format(item.unitPrice) }} each</div>
              <AppLineCustomAttributes :attributes="item.customAttributes" />
              <div v-if="!item.available" class="sf-cart-item__unavailable">Unavailable</div>

              <div class="sf-cart-item__bottom">
                <!-- Quantity stepper (capped by available stock) -->
                <div class="sf-qtybox">
                  <button type="button" aria-label="Decrease quantity" :disabled="busy[item.id] || item.quantity <= 1 || !withinQtyLimits(items, item, item.quantity - 1)" @click="setQty(item, item.quantity - 1)">
                    <q-icon name="o_remove" size="16px" />
                  </button>
                  <span class="sf-qtybox__val">{{ item.quantity }}</span>
                  <button type="button" aria-label="Increase quantity" :disabled="busy[item.id] || !canIncrease(item)" @click="setQty(item, item.quantity + 1)">
                    <q-icon name="o_add" size="16px" />
                  </button>
                </div>
                <span class="sf-cart-item__total">{{ format(item.lineTotal) }}</span>
              </div>

              <div v-if="atMaxStock(item)" class="sf-cart-item__note">Max available stock</div>
              <div v-else-if="qtyLimitNote(items, item)" class="sf-cart-item__note">{{ qtyLimitNote(items, item) }}</div>
            </div>
          </li>
        </ul>
      </div>

      <!-- Footer: fixed -->
      <div v-if="items.length" class="sf-cart-drawer__footer">
        <div class="sf-cart-drawer__subtotal">
          <span>Subtotal</span>
          <strong>{{ format(subtotal) }}</strong>
        </div>
        <router-link :to="{ name: 'shop-checkout' }" class="sf-btn sf-btn--primary sf-cart-btn" @click="close">
          {{ checkoutLabel }}
          <q-icon v-if="isInquiryCart" name="o_send" size="16px" />
        </router-link>
        <router-link :to="{ name: 'shop-cart' }" class="sf-btn sf-cart-btn sf-cart-btn--outline" @click="close">View cart</router-link>
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
import { reactive, computed, onMounted } from 'vue'
import { useCart } from 'modules/storefront/composables/useCart'
import { withinQtyLimits, qtyLimitNote, stockMessage } from 'modules/storefront/composables/orderQtyLimits'
import { useCurrency } from 'modules/storefront/composables/useCurrency'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'

defineProps({ modelValue: { type: Boolean, default: false } })
const emit = defineEmits(['update:modelValue'])

const { items, itemCount, subtotal, loading, ensureLoaded, removeItem, updateItem } = useCart()
const notify = useNotify()
const { format } = useCurrency()
const { isInquiryOnly, inquiryButtonLabel } = useCommerceMode()
console.log("Cart Items:", items.value);
// Inquiry checkout (REQ-INQ-001): the CTA reads as the request the buyer is making,
// using the same label as the product-page request button.
const isInquiryCart = computed(() =>
  isInquiryOnly.value || items.value.some((i) => i.isInquiryOnly === true)
)
const checkoutLabel = computed(() => (isInquiryCart.value ? inquiryButtonLabel.value : 'Checkout'))

const busy = reactive({})

function close () {
  emit('update:modelValue', false)
}

// Link a line to its product detail page.
function productTo (item) {
  return { name: 'shop-product', params: { idOrSlug: item.productId } }
}

// A quote line is not sold from stock (REQ-INQ-001), so no quantity cap applies to it.
function isQuoteLine (item) {
  return isInquiryOnly.value || item.isInquiryOnly === true
}

// Whether the + button may increase the quantity (respecting available stock unless backorder is allowed).
function canIncrease (item) {
  if (!withinQtyLimits(items.value, item, item.quantity + 1)) return false
  if (isQuoteLine(item)) return true
  if (item.allowBackorder) return true
  if (item.stockQuantity == null) return true
  return item.quantity < item.stockQuantity
}
function atMaxStock (item) {
  if (isQuoteLine(item)) return false
  return !item.allowBackorder && item.stockQuantity != null && item.quantity >= item.stockQuantity
}

async function setQty (item, qty) {
  const next = Math.max(1, qty)
  if (next === item.quantity || busy[item.id]) return
  if (!isQuoteLine(item) && !item.allowBackorder && item.stockQuantity != null && next > item.stockQuantity) {
    notify.warning(stockMessage(item))
    return
  }
  if (!withinQtyLimits(items.value, item, next)) return
  busy[item.id] = true
  try {
    await updateItem(item.id, next)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy[item.id] = false
  }
}

async function remove (item) {
  if (busy[item.id]) return
  busy[item.id] = true
  try {
    await removeItem(item.id)
  } finally {
    busy[item.id] = false
  }
}

onMounted(ensureLoaded)
</script>