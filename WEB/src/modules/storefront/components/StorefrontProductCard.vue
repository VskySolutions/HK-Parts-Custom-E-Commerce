<template>
  <div class="sf-card" :class="{ 'sf-card--oos': outOfStock }">
    <!-- Media -->
    <div class="sf-card__media">
      <router-link :to="detailTo" :aria-label="product.name">
        <img v-if="image" :src="$media(image)" :alt="product.name" class="sf-card__img" loading="lazy">
        <div v-else class="sf-card__img row items-center justify-center text-grey-5">
          <q-icon name="o_image" size="42px" />
        </div>
        <img v-if="hoverImage" :src="$media(hoverImage)" :alt="product.name" class="sf-card__img-alt" loading="lazy">
      </router-link>

      <div class="sf-card__badges"><ProductBadges :product="product" /></div>

      <!-- Icon rail: hover on desktop, always visible on touch -->
      <div class="sf-card__actions">
        <!-- Wishlist hidden -->
        <!-- <button type="button" class="sf-card__action-btn" aria-label="Add to wishlist" @click.prevent="addToWishlist">
          <q-icon name="o_favorite_border" size="18px" />
          <q-tooltip>Wishlist</q-tooltip>
        </button> -->
        
        <button type="button" class="sf-card__action-btn" :aria-label="`Quick view: ${product.name}`" @click.prevent="openQuickView(product)">
          <q-icon name="o_visibility" size="18px" />
          <q-tooltip anchor="center left" self="center right">Quick view</q-tooltip>
        </button>
        <button
          type="button"
          class="sf-card__action-btn"
          :class="{ 'is-active': inCompare }"
          :aria-label="inCompare ? 'Remove from compare' : 'Compare'"
          :aria-pressed="!!inCompare"
          @click.prevent="toggleCompare"
        >
          <q-icon name="o_compare_arrows" size="18px" />
          <q-tooltip anchor="center left" self="center right">{{ inCompare ? 'Remove from compare' : 'Compare' }}</q-tooltip>
        </button>
      </div>
    </div>

    <!-- Body -->
    <div class="sf-card__body">
      <span v-if="brandName" class="sf-card__brand">{{ brandName }}asdfasdf</span>
      <router-link :to="detailTo" class="sf-card__title">{{ product.name }}</router-link>
      <StarRating v-if="rating != null" :value="rating" :count="reviewCount" />

      <div v-if="msrp" class="sf-msrp">
        <div class="sf-msrp__was">MSRP: {{ formatPrice(msrp) }}</div>
        <div class="sf-msrp__msg">{{ SEE_YOUR_PRICE_TEXT }}</div>
      </div>
      <div v-else class="sf-card__price">
        <span class="sf-card__price-now">{{ formatPrice(product.price) }}</span>
        <span v-if="oldPrice" class="sf-card__price-old">{{ formatPrice(oldPrice) }}</span>
        <span v-if="oldPrice > product.price" class="sf-card__save">Save {{ formatPrice(oldPrice - product.price) }}</span>
      </div>

      <div class="sf-card__stock">{{ outOfStock ? 'Out of stock' : 'In stock' }}</div>
      <div v-if="restockNote" class="sf-card__restock">{{ restockNote }}</div>
    </div>

    <!-- Buy actions. Desktop: slide over the image on hover. Touch: sit at the card bottom.
         Out of stock: no buy buttons (products with options keep "Choose Options"). -->
    <div v-if="!outOfStock || isVariation" class="sf-card__cart">
      <button v-if="isVariation" type="button" class="sf-btn sf-btn--dark sf-btn--block" @click.prevent="chooseOptions">
        <q-icon name="o_tune" size="16px" />
        Choose Options
      </button>
      <template v-else>
        <button type="button" class="sf-btn sf-btn--primary sf-btn--block" :disabled="adding || buying" @click.prevent="addToCart">
          <q-icon v-if="!adding" name="o_add_shopping_cart" size="16px" />
          <q-spinner v-else size="14px" />
          Add to Cart
        </button>
        <button type="button" class="sf-btn sf-btn--dark sf-btn--block" :disabled="adding || buying" @click.prevent="buyNow">
          <q-icon v-if="!buying" :name="isInquiryProduct ? 'o_request_quote' : 'o_bolt'" size="16px" />
          <q-spinner v-else size="14px" />
          {{ isInquiryProduct ? requestLabel : 'Buy Now' }}
        </button>
      </template>
    </div>
    <!-- Touch only: fills the button slot so cards stay balanced -->
    <div v-else class="sf-card__cart sf-card__cart--empty">Currently unavailable</div>
  </div>
</template>
<script setup>
/*
 * Porto-style product card (WO-111) — used on category, search, home rows and
 * relationship rails. Renders the real summary DTO fields (name, price, image)
 * and DEGRADES GRACEFULLY for data the catalog DTOs don't carry yet (flagged on
 * WO-111): star rating, hover second image, and
 * stock/backorder only render when the corresponding fields are present.
 */
import { ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { formatPrice, productImage, productRouteParam } from 'modules/storefront/api'
import { wishlistApi } from 'modules/storefront/api'
import { useCart } from 'modules/storefront/composables/useCart'
import { useQuickView } from 'modules/storefront/composables/useQuickView'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import { formatDate } from 'src/utils/datetime'
import { useCompare } from 'modules/storefront/composables/useStorefrontStorage'
import { useCustomerAuthStore } from 'stores/customerAuth'
import ProductBadges from 'modules/storefront/components/ProductBadges.vue'
import StarRating from 'modules/storefront/components/StarRating.vue'
import { getApiErrorMessage } from 'services/api'
import { useMsrpPricing, SEE_YOUR_PRICE_TEXT } from 'modules/storefront/composables/useMsrpPricing'

const props = defineProps({
  product: { type: Object, required: true }
})

const router = useRouter()
const $q = useQuasar()
const { addItem } = useCart()
const { openQuickView } = useQuickView()
const { guestMsrp } = useMsrpPricing()
// PHP parity: guests see the struck-through MSRP and "log in or add to cart" instead of the price.
const msrp = computed(() => guestMsrp(props.product))
const { has, toggle, max } = useCompare()
const customerAuth = useCustomerAuthStore()

const adding = ref(false)
const buying = ref(false)

const detailTo = computed(() => ({ name: 'shop-product', params: { idOrSlug: productRouteParam(props.product) } }))
const image = computed(() => productImage(props.product))
// Defensive: no hover/secondary image field exists on the summary DTO yet.
const hoverImage = computed(() => props.product.hoverImageUrl || props.product.secondaryImageUrl || null)
const brandName = computed(() => props.product.manufacturerName || props.product.brandName || null)

// The normal price, when the shopper pays less (sale, customer group or price rule).
const oldPrice = computed(() => props.product.oldPrice || null)

// Defensive: rating not in the summary DTO yet.
const rating = computed(() => {
  const r = props.product.averageRating ?? props.product.rating
  return typeof r === 'number' ? r : null
})
const reviewCount = computed(() => props.product.reviewCount ?? null)

const inCompare = computed(() => has(props.product.id))

// Variation and grouped products can't be added straight from a card — the customer
// must pick options/items on the detail page first, so the primary action becomes
// "Choose Options".
const isVariation = computed(() =>
  props.product.productType === 'WithVariants' || props.product.productType === 'Grouped'
)

// Quote-only product (REQ-INQ-001): the card sells AND takes quote requests — Add to Cart keeps
// collecting items, the request CTA sends this one straight to checkout.
const commerce = useCommerceMode()
const isInquiryProduct = computed(() => commerce.isInquiryProduct(props.product))
const requestLabel = computed(() => commerce.buttonLabelFor(props.product))

const restockNote = computed(() => {
  // A quote-only product isn't sold from stock (REQ-INQ-001) — never show an availability note for it.
  if (isInquiryProduct.value) return null
  if (props.product.stockQuantity > 0) return null
  if (props.product.allowBackorder && props.product.estimatedRestockDate) {
    return `Backordered — restock ${formatDate(props.product.estimatedRestockDate)}`
  }
  return null
})

const outOfStock = computed(() => commerce.isOutOfStock(props.product))

// Out of stock (409 OUT_OF_STOCK, same rule as checkout): the item is not added — show the server's message
// ("Sorry, X is out of stock.") and stay on the page instead of the choose-options fallback.
function showStockError (e) {
  if (e?.response?.data?.code !== 'OUT_OF_STOCK') return false
  $q.notify({ type: 'negative', message: getApiErrorMessage(e) })
  return true
}

async function addToCart () {
  adding.value = true
  try {
    await addItem({ productId: props.product.id, quantity: 1 })
    console.log("Selected Add To Cart Product Id:", props.product.id)
    $q.notify({ type: 'positive', message: `${props.product.name} added to cart`, timeout: 1500 })
  } catch (e) {
    if (showStockError(e)) return
    // Variant-required or unavailable products can't be added from a card — send to detail.
    $q.notify({ type: 'info', message: 'Please choose options for this product.' })
    router.push(detailTo.value)
  } finally {
    adding.value = false
  }
}

// Buy Now — add one to the cart and go straight to checkout. Same variant-required
// fallback as addToCart: if the product needs options, route to the detail page instead.
async function buyNow () {
  buying.value = true
  try {
    await addItem({ productId: props.product.id, quantity: 1 })
    router.push({ name: 'shop-checkout' })
  } catch (e) {
    if (showStockError(e)) return
    $q.notify({ type: 'info', message: 'Please choose options for this product.' })
    router.push(detailTo.value)
  } finally {
    buying.value = false
  }
}

// Variation products route to the detail page so the customer can pick a variant.
function chooseOptions () {
  router.push(detailTo.value)
}

function toggleCompare () {
  const result = toggle(props.product.id)
  if (result.full) $q.notify({ type: 'warning', message: `You can compare up to ${max} products.` })
  else if (result.removed) $q.notify({ type: 'info', message: 'Removed from compare', timeout: 1200 })
  else $q.notify({ type: 'positive', message: 'Added to compare', timeout: 1200 })
}

async function addToWishlist () {
  if (!customerAuth.isAuthenticated) {
    $q.notify({ type: 'info', message: 'Please sign in to save to your wishlist.' })
    router.push({ name: 'shop-login', query: { redirect: router.currentRoute.value.fullPath } })
    return
  }
  try {
    await wishlistApi.addItem({ productId: props.product.id })
    $q.notify({ type: 'positive', message: 'Saved to wishlist', timeout: 1500 })
  } catch (e) {
    $q.notify({ type: 'negative', message: 'Could not save to wishlist.' })
  }
}
</script>
