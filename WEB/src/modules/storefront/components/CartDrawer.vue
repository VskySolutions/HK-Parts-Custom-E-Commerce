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

<style scoped lang="scss">
// Full-height right slide-over (q-dialog position="right" stretches to the viewport height).
.sf-cart-drawer {
  width: 420px;
  max-width: 94vw;
  height: 100vh;
  height: 100dvh; // keeps the footer above mobile browser bars
  max-height: 100dvh;
  border-radius: 0;
  background: #fff;
}
.sf-cart-drawer__head,
.sf-cart-drawer__footer { flex: 0 0 auto; }
.sf-cart-drawer__head {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 14px 16px;
  border-bottom: 1px solid var(--sf-border);
}
.sf-cart-drawer__title { font-size: 17px; font-weight: 700; color: var(--sf-heading); }
.sf-cart-drawer__count {
  min-width: 22px;
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 11.5px;
  font-weight: 700;
  text-align: center;
  color: #fff;
  background: var(--sf-accent);
}
.sf-cart-drawer__close,
.sf-cart-item__remove,
.sf-qtybox button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 0;
  background: transparent;
  cursor: pointer;
  &:disabled { opacity: .35; cursor: default; }
}
.sf-cart-drawer__close {
  width: 36px;
  height: 36px;
  color: var(--sf-heading);
  border: 1px solid var(--sf-border);
  border-radius: 10px;
}

.sf-cart-drawer__body { min-height: 0; overflow-y: auto; overscroll-behavior: contain; }
.sf-cart-list { display: flex; flex-direction: column; gap: 12px; margin: 0; padding: 16px; list-style: none; }
.sf-cart-item {
  display: flex;
  gap: 12px;
  padding: 12px;
  border: 1px solid var(--sf-border);
  border-radius: 14px;
}
.sf-cart-item__media {
  flex: 0 0 76px;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 76px;
  height: 76px;
  overflow: hidden;
  border: 1px solid var(--sf-border);
  border-radius: 10px;
  img { width: 100%; height: 100%; padding: 4px; object-fit: contain; }
}
.sf-cart-item__info { flex: 1; min-width: 0; display: flex; flex-direction: column; gap: 4px; overflow-wrap: anywhere; }
.sf-cart-item__top { display: flex; align-items: flex-start; gap: 8px; }
.sf-cart-item__name {
  flex: 1;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.4;
  color: var(--sf-heading);
  text-decoration: none;
  &:hover { color: var(--sf-accent); }
}
.sf-cart-item__remove {
  width: 28px;
  height: 28px;
  color: var(--sf-muted);
  border: 0;
  border-radius: 8px;
  &:hover:not(:disabled) { color: #b42318; background: #fef3f2; }
}
.sf-cart-item__unit { font-size: 12px; color: var(--sf-muted); }
.sf-cart-item__unavailable { font-size: 12px; font-weight: 600; color: #b42318; }
.sf-cart-item__bottom { display: flex; align-items: center; justify-content: space-between; gap: 8px; margin-top: 6px; }
.sf-cart-item__total { font-size: 15px; font-weight: 700; color: var(--sf-price); }
.sf-cart-item__note { font-size: 12px; color: #b54708; }

.sf-qtybox {
  display: inline-flex;
  align-items: center;
  border: 1px solid var(--sf-border);
  border-radius: 10px;
  button { width: 32px; height: 32px; color: var(--sf-heading); border: 0; }
}
.sf-qtybox__val { min-width: 28px; text-align: center; font-size: 13px; font-weight: 600; }

.sf-cart-empty {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 12px;
  padding: 48px 24px;
  color: var(--sf-muted);
}

.sf-cart-drawer__footer {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 16px;
  border-top: 1px solid var(--sf-border);
  box-shadow: 0 -6px 18px rgba(15, 23, 42, .06);
}
.sf-cart-drawer__subtotal {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  margin-bottom: 6px;
  color: var(--sf-muted);
  strong { font-size: 22px; color: var(--sf-price); }
}
.sf-cart-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 44px;
  padding: 0 20px;
  border-radius: 9px;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
}
.sf-cart-btn--outline { color: var(--sf-heading); border: 1px solid var(--sf-heading); }
</style>