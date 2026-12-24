<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-md">
      <q-inner-loading :showing="loading" color="primary" />

      <q-banner v-if="!loading && !product" class="bg-grey-2 rounded-borders q-my-md">
        This product was not found.
        <template #action>
          <q-btn flat no-caps color="primary" label="Back to shop" :to="{ name: 'shop-home' }" />
        </template>
      </q-banner>

      <template v-if="product">
        <!-- Admin preview of an unpublished draft (only reachable through the admin "Preview in store") -->
        <q-banner v-if="!product.isPublished" dense class="bg-amber-1 text-amber-10 rounded-borders q-mb-md">
          <template #avatar><q-icon name="o_visibility_off" color="amber-9" /></template>
          Preview — this product is <strong>unpublished</strong>. Only admins can see this page; shoppers get “not found” until it is published.
        </q-banner>

        <!-- Breadcrumb (the product name is the H1 in the info column, so keep it compact here) -->
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <span class="sf-crumbs__here">{{ product.name }}</span>
        </nav>

        <div class="row q-col-gutter-xl">
          <!-- Gallery -->
          <div class="col-12 col-md-7">
            <ProductGalleryView
              :images="galleryImages"
              :variant-id="variantId"
              :product-name="product.name"
              zoom
              lightbox
            />
          </div>

          <!-- Info -->
          <div class="col-12 col-md-5">
            <h1 class="text-h4 text-weight-bold q-mb-xs" style="line-height: 1.2">{{ heading || product.name }}</h1>

            <!-- Rating bar (no rating data yet — invites the first review) -->
            <div class="row items-center q-gutter-sm q-mb-md">
              <StarRating v-if="rating != null" :value="rating" :count="reviewCount" />
              <a v-else class="text-caption text-primary cursor-pointer" @click="scrollToReviewTab">Be the first to review</a>
            </div>

            <div class="row q-gutter-xs q-mb-sm"><ProductBadges :product="product" sale-label="On Sale" /></div>

            <!-- Price block -->
            <!-- PHP parity: guests see the struck-through MSRP and "log in or add to cart" instead of the price. -->
            <div v-if="msrp" class="sf-msrp sf-msrp--lg q-mb-md">
              <div class="sf-msrp__was">MSRP: {{ formatPrice(msrp) }}</div>
              <div class="sf-msrp__msg">{{ SEE_YOUR_PRICE_TEXT }}</div>
            </div>
            <div v-if="strikeMsrp" class="sf-card__price-old">MSRP: {{ formatPrice(strikeMsrp) }}</div>
            <div v-if="!msrp" class="row items-baseline q-gutter-sm">
              <span class="text-h4 text-weight-bold" style="color: var(--sf-price)">{{ formatPrice(displayPrice) }}</span>
              <span v-if="oldPrice" class="text-h6 sf-card__price-old">{{ formatPrice(oldPrice) }}</span>
              <q-badge v-if="savings" color="red" :label="`Save ${formatPrice(savings)}`" class="q-py-xs q-px-sm" />
            </div>
            <div v-if="!msrp" class="text-caption text-grey-6 q-mb-md">
              {{ isInquiryProduct ? 'Indicative price — the final figure is confirmed in your quote.' : 'Price includes applicable taxes at checkout.' }}
            </div>

            <div class="row items-center q-gutter-sm q-mb-md">
              <q-badge :color="availability.color" :label="availability.label" class="q-pb-xs q-px-sm" />
              <span v-if="stockNote" class="text-caption row items-center" :class="stockNote.cls">
                <q-icon name="o_inventory_2" size="14px" class="q-mr-xs" />{{ stockNote.text }}
              </span>
            </div>
            <div v-if="restockNote" class="text-caption text-orange-9 q-mb-sm">{{ restockNote }}</div>

            <!-- <div v-if="product.shortDescription" class="text-body1 text-grey-8 q-mb-md">{{ product.shortDescription }}</div> -->
            <!-- One description (client R3): the Short description is no longer edited in admin, so it is not shown. -->

            <q-separator class="q-my-md" />

            <!-- Rendered whenever the product has variants OR attributes — a custom-input attribute
                 drives no variant but still has to be filled in here. -->
            <VariantSelector
              v-if="hasOptions"
              ref="optionsRef"
              v-model="variantId"
              :variants="product.variants || []"
              :attributes="product.attributes || []"
              :hide-prices="!!guestMsrp(product)"
              class="q-mb-md"
              @update:custom-values="customValues = $event"
            />

            <!-- Online gift certificate: who it is from / for (emailed on purchase) -->
            <GiftCertificateDetailsForm v-if="isOnlineGiftCertificate" ref="gcDetailsRef" />

            <!-- Out of stock: "Notify Me" takes the place of the buy buttons (PHP parity). -->
            <div v-if="isOutOfStock" class="sf-notify q-mb-md">
              <div class="text-weight-bold q-mb-xs">Product is currently out of stock :(</div>
              <div v-if="notifyRequested" class="text-positive" role="status">
                <q-icon name="o_check_circle" size="18px" class="q-mr-xs" />You will be notified once this item is back in stock
              </div>
              <template v-else>
                <div>Click below to be notified when this item is back in stock.</div>
                <div v-if="!authStore.isAuthenticated">You must be logged into your account to receive notifications.</div>
                <button class="sf-btn sf-btn--dark q-mt-md" :disabled="requestingNotify" @click="onNotifyMe">
                  <q-icon v-if="!requestingNotify" name="o_mail" size="18px" />
                  <q-spinner v-else size="16px" />
                  Notify Me
                </button>
              </template>
            </div>

            <template v-else>
            <!-- Quantity + actions -->
            <div class="row items-center q-gutter-md q-mb-sm">
              <div class="sf-qty row items-center no-wrap">
                <q-btn flat dense icon="o_remove" :disable="quantity <= minQty" @click="quantity = clampQty(quantity - 1)" />
                <input
                  v-model.number="quantity"
                  type="number"
                  :min="minQty"
                  :max="maxQty || undefined"
                  class="sf-qty__input"
                  @change="quantity = clampQty(quantity)"
                >
                <q-btn flat dense icon="o_add" :disable="maxQty != null && quantity >= maxQty" @click="quantity = clampQty(quantity + 1)" />
              </div>
              <button
                class="sf-btn sf-btn--primary col"
                :disabled="addingToCart || buyingNow || needsSelection || availability.color === 'grey'"
                @click="onAddToCart"
              >
                <q-icon v-if="!addingToCart" name="o_shopping_cart" size="18px" />
                <q-spinner v-else size="16px" />
                {{ needsSelection ? 'Select options' : 'Add to Cart' }}
              </button>
            </div>
            <div v-if="qtyLimitNote" class="text-caption text-grey-7 q-mb-sm">{{ qtyLimitNote }}</div>

            <!-- Inquiry mode (REQ-INQ-001): the second CTA adds the selection and lands straight on the
                 quote form; Standard mode keeps Buy Now. Neither forces the buyer through the cart. -->
            <button
              v-if="isInquiryProduct"
              class="sf-btn sf-btn--dark sf-btn--block q-mb-md"
              :disabled="addingToCart || buyingNow || needsSelection || availability.color === 'grey'"
              @click="onBuyNow"
            >
              <q-icon v-if="!buyingNow" name="o_request_quote" size="18px" />
              <q-spinner v-else size="16px" />
              {{ needsSelection ? 'Select options' : requestLabel }}
            </button>

            <!-- Buy Now: add the current selection and jump straight to checkout. -->
            <button
              v-else
              class="sf-btn sf-btn--dark sf-btn--block q-mb-md"
              :disabled="addingToCart || buyingNow || needsSelection || availability.color === 'grey'"
              @click="onBuyNow"
            >
              <q-icon v-if="!buyingNow" name="o_bolt" size="18px" />
              <q-spinner v-else size="16px" />
              {{ needsSelection ? 'Select options' : 'Buy Now' }}
            </button>
            </template>

            <div class="row q-gutter-sm q-mb-lg">
              <!-- Wishlist hidden -->
              <q-btn outline color="pink-6" icon="o_favorite_border" label="Wishlist" no-caps :loading="addingToWishlist" @click="onAddToWishlist" />

              <q-btn outline color="dark" :icon="inCompare ? 'o_compare_arrows' : 'o_compare'" :label="inCompare ? 'In compare' : 'Compare'" no-caps @click="onToggleCompare" />
            </div>

            <!-- Meta -->
            <q-list dense class="text-body2 sf-meta">
              <div v-if="product.sku" class="row" style="display: none !important;"><span class="sf-meta__k">SKU</span><span>{{ product.sku }}</span></div>
              <div v-if="product.manufacturerId" class="row">
                <span class="sf-meta__k">Brand</span>
                <router-link :to="{ name: 'shop-search', query: { manufacturerId: product.manufacturerId } }" class="text-primary">View brand</router-link>
              </div>
              <div v-if="product.tagNames && product.tagNames.length" class="row">
                <span class="sf-meta__k">Tags</span>
                <span>
                  <q-chip v-for="tag in product.tagNames" :key="tag" dense outline size="sm" color="grey-7" :label="tag" />
                </span>
              </div>
            </q-list>

            <!-- Share: ShareThis buttons + share count (PHP parity) -->
            <div class="row items-center  no-wrap q-gutter-sm q-mt-md" :class="$q.screen.width < 430 ? 'column' : ''">
              <div v-if="!isOutOfStock" class="col">
                <q-icon name="fa fa-truck" class="q-mr-sm" /> <span>In stock and ready to ship</span>
              </div>
              <!-- <q-btn round dense flat size="sm" icon="fab fa-facebook-f" type="a" :href="shareUrl('facebook')" target="_blank" />
              <q-btn round dense flat size="sm" icon="fab fa-x-twitter" type="a" :href="shareUrl('twitter')" target="_blank" />
              <q-btn round dense flat size="sm" icon="fa-brands fa-linkedin-in" type="a" :href="shareUrl('linkedin')" target="_blank" />
              <q-btn round dense flat size="sm"  icon="fa-brands fa-reddit-alien" type="a" :href="shareUrl('reddit')" target="_blank" /> -->
              <!-- <q-btn round dense flat size="sm" icon="o_link" @click="copyLink" /> -->
              <span class="text-caption text-grey-7">Share:</span>
              <ShareThisButtons v-if="product" :url="shareLink" :title="shareTitle" />
            </div>
          </div>
        </div>

        <!-- ===== Tabs ===== -->
        <div class="q-mt-xl">
          <q-tabs v-model="tab" dense no-caps align="left" active-color="primary" indicator-color="primary" class="text-grey-7 sf-tabs">
            <q-tab name="description" label="Details" />
            <q-tab v-if="product.specifications && product.specifications.length" name="specifications" label="Specifications" />
            <q-tab v-if="product.attachments && product.attachments.length" name="attachments" :label="'Attachments (' + product.attachments.length + ')'" />
            <q-tab name="reviews" :label="`Reviews${reviewCount != null ? ' (' + reviewCount + ')' : ''}`" />
            <q-tab name="qa" label="Q&A" />
          </q-tabs>
          <q-separator />
          <q-tab-panels v-model="tab" animated class="bg-transparent q-mt-md">
            <!-- Description -->
            <q-tab-panel name="description" class="q-px-none">
              <!-- eslint-disable-next-line vue/no-v-html -->
              <div v-if="product.fullDescription" class="storefront-rich-text" v-html="absolutizeMedia(product.fullDescription)" />
              <div v-else class="text-grey-6">No description available.</div>
            </q-tab-panel>

            <!-- Specifications (PHP parity: "Name: value" per spec attribute / custom field with a value) -->
            <q-tab-panel v-if="product.specifications && product.specifications.length" name="specifications" class="q-px-none">
              <div class="sf-specs">
                <div v-for="spec in product.specifications" :key="spec.name" class="sf-specs__row"><b>{{ spec.name }}:</b> {{ spec.value }}</div>
              </div>
            </q-tab-panel>

            <!-- Attachments: public files (manuals, spec sheets…) set on the admin Media tab -->
            <q-tab-panel v-if="product.attachments && product.attachments.length" name="attachments" class="q-px-none">
              <q-list bordered separator class="rounded-borders">
                <q-item v-for="att in product.attachments" :key="att.url" clickable tag="a" :href="$media(att.url)" target="_blank" rel="noopener">
                  <q-item-section avatar><q-icon :name="att.mimeType && att.mimeType.includes('pdf') ? 'o_picture_as_pdf' : 'o_insert_drive_file'" color="grey-7" /></q-item-section>
                  <q-item-section>
                    <q-item-label>{{ att.title }}</q-item-label>
                    <q-item-label v-if="att.fileSizeBytes" caption>{{ att.fileSizeBytes < 1048576 ? Math.max(1, Math.round(att.fileSizeBytes / 1024)) + ' KB' : (att.fileSizeBytes / 1048576).toFixed(1) + ' MB' }}</q-item-label>
                  </q-item-section>
                  <q-item-section side><q-icon name="o_download" /></q-item-section>
                </q-item>
              </q-list>
            </q-tab-panel>

            <!-- Reviews (WO-14) -->
            <q-tab-panel name="reviews" class="q-px-none" ref="contentRef">
              <ReviewsSection :product-id="product.id" @summary="onReviewSummary" />
            </q-tab-panel>
            <!-- Q&A (WO-58) -->
            <q-tab-panel name="qa" class="q-px-none">
              <QASection :product-id="product.id" />
            </q-tab-panel>
          </q-tab-panels>
        </div>

        <!-- Relationship carousels -->
        <div v-for="section in sections" :key="section.title" class="sf-section">
          <div class="sf-section__head"><h2 class="sf-section__title">{{ section.title }}</h2></div>
          <ProductCarousel :products="section.products" />
        </div>

        <div class="q-mt-xl">
          <RecentlyViewed :exclude-id="product.id" />
        </div>
      </template>
    </div>
    <!-- Layout → Media entries linked to this product (entry → Catalog Assn. → Products) -->
    <PageMedia v-if="product" :product-id="product.id" />
  </q-page>
</template>

<script setup>
/*
 * Porto storefront product detail (WO-111, builds on WO-19). Gallery (reused
 * ProductGalleryView, with WO-74 hover-zoom + fullscreen lightbox enabled here)
 * + info column (title, price block with savings, variant selectors, quantity,
 * add-to-cart / wishlist / compare, meta, share), a Description / Reviews / Q&A
 * tab set, and Related / Cross-sell / Up-sell rails.
 *
 * Tabs: Details, Specifications (PHP parity), Attachments, Reviews. Q&A was removed from the page
 * (2026-12-11); Reviews (WO-14) is a self-contained section (ReviewsSection)
 * that loads its own data from the storefront engagement API; the
 * header rating bar reflects the review summary once that section has loaded.
 * The DTO carries no category (so no category breadcrumb) and only a
 * manufacturerId (no name), and variant option labels are ids only
 * (VariantSelector labels by SKU + price).
 */
import { ref, computed, watch, nextTick, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { storefrontApi, wishlistApi, stockNotificationApi, formatPrice } from 'modules/storefront/api'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import { useRecentlyViewed, useCompare } from 'modules/storefront/composables/useStorefrontStorage'
import { useCart } from 'modules/storefront/composables/useCart'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'
import { useMsrpPricing, SEE_YOUR_PRICE_TEXT } from 'modules/storefront/composables/useMsrpPricing'
import { absolutizeMedia } from 'modules/storefront/layout-api'
import { useAuthStore } from 'stores/auth'
import { usePermissions } from 'composables/usePermissions'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { useStorefront } from 'modules/storefront/composables/useStorefront'
import ShareThisButtons from 'modules/storefront/components/ShareThisButtons.vue'
import { formatDate } from 'src/utils/datetime'
import ProductGalleryView from 'modules/catalog/components/ProductGalleryView.vue'
import VariantSelector from 'modules/storefront/components/VariantSelector.vue'
import GiftCertificateDetailsForm from 'modules/storefront/components/GiftCertificateDetailsForm.vue'
import ProductCarousel from 'modules/storefront/components/ProductCarousel.vue'
import RecentlyViewed from 'modules/storefront/components/RecentlyViewed.vue'
import ProductBadges from 'modules/storefront/components/ProductBadges.vue'
import StarRating from 'modules/storefront/components/StarRating.vue'
import ReviewsSection from 'modules/storefront/components/ReviewsSection.vue'
<<<<<<< HEAD
import PageMedia from 'modules/storefront/components/layout/PageMedia.vue'
=======
import QASection from 'modules/storefront/components/QASection.vue'
>>>>>>> fdbe90a508aa6fe8936cd0fd06133903c63528c3

const route = useRoute()
const router = useRouter()
const $q = useQuasar()
const notify = useNotify()
const { record } = useRecentlyViewed()
const { has, toggle, max } = useCompare()
const { addItem } = useCart()

const product = ref(null)
const loading = ref(false)
const variantId = ref(null)
// The values typed into the product's custom-input attributes, keyed by attribute id. The selector
// owns the fields; the page holds the result, asks it to validate, and sends the values with the
// cart item — they are snapshotted onto the cart line and carried through to the order.
const customValues = ref({})
const optionsRef = ref(null)
const gcDetailsRef = ref(null)
const isOnlineGiftCertificate = computed(() => product.value?.productType === 'GiftCard' && product.value?.giftCertificateOnline !== false)
const quantity = ref(1)
const addingToCart = ref(false)
const buyingNow = ref(false)
const addingToWishlist = ref(false)
const tab = ref('description')

// Rating summary reported up by ReviewsSection (WO-14) — reflected in the header
// rating bar + the Reviews tab count once the section has loaded.
const reviewSummary = ref(null)
function onReviewSummary (s) {
  reviewSummary.value = s || null
}

const galleryImages = computed(() =>
  (product.value?.images || []).map((img, i) => ({ ...img, id: 'img-' + i }))
)

// <head> SEO from the central SEO record, falling back to the product's own fields.
const schema = ref(null)
const { heading } = useStorefrontSeo(() => product.value && {
  seo: product.value.seo,
  title: product.value.name,
  description: product.value.shortDescription || product.value.fullDescription,
  image: (product.value.images || []).find((i) => i.mediaType === 'Image' && !i.productVariantId)?.url,
  type: 'product',
  jsonLd: schema.value
})

const selectedVariant = computed(
  () => (product.value?.variants || []).find((v) => v.id === variantId.value) || null
)

const { guestMsrp, customerMsrp } = useMsrpPricing()
// Guest + MSRP: show the MSRP and the "log in or add to cart" message instead of the price (PHP parity).
const msrp = computed(() => guestMsrp(product.value, selectedVariant.value))
const strikeMsrp = computed(() => customerMsrp(product.value, selectedVariant.value))
const displayPrice = computed(() => {
  if (selectedVariant.value && selectedVariant.value.price != null) return selectedVariant.value.price
  return product.value?.price
})

// The normal price, when the shopper pays less. A variant has its own price, so the product's does not apply to it.
const oldPrice = computed(() => (selectedVariant.value?.price != null ? null : product.value?.oldPrice || null))

// Quote-only product (REQ-INQ-001): the CTA requests a quote instead of buying. True either because
// the product carries the flag, or because the whole tenant sells by inquiry.
const commerce = useCommerceMode()
const isInquiryProduct = computed(() => commerce.isInquiryProduct(product.value))
const requestLabel = computed(() => commerce.buttonLabelFor(product.value))
const savings = computed(() => (oldPrice.value && displayPrice.value ? oldPrice.value - displayPrice.value : null))
const rating = computed(() => {
  // Prefer the live summary from ReviewsSection (once the Reviews tab has loaded).
  const s = reviewSummary.value
  if (s && s.enabled !== false && s.totalCount > 0 && typeof s.averageRating === 'number') return s.averageRating
  const r = product.value?.averageRating ?? product.value?.rating
  return typeof r === 'number' ? r : null
})
const reviewCount = computed(() => {
  const s = reviewSummary.value
  if (s && s.enabled !== false && typeof s.totalCount === 'number') return s.totalCount
  return product.value?.reviewCount ?? null
})

const hasVariants = computed(() => (product.value?.variants || []).length > 0)
const hasOptions = computed(() => hasVariants.value || (product.value?.attributes || []).length > 0)

// Marked "Out of stock" by staff counts as no stock whatever the quantity (the cart refuses it too).
const stock = computed(() => {
  if (product.value?.markedOutOfStock) return 0
  return selectedVariant.value ? selectedVariant.value.stockQuantity : (product.value?.stockQuantity ?? 0)
})

// "Min qty allowed" / "Max qty allowed" from the product's Inventory tab. The API enforces them on the
// product's total in the cart; the picker just keeps the buyer inside the range up front.
const minQty = computed(() => Math.max(1, Number(product.value?.minOrderQuantity) || 1))
const maxQty = computed(() => {
  const max = Number(product.value?.maxOrderQuantity)
  return max > 0 ? Math.max(max, minQty.value) : null
})
function clampQty (value) {
  let qty = Math.floor(Number(value)) || minQty.value
  if (qty < minQty.value) qty = minQty.value
  if (maxQty.value != null && qty > maxQty.value) qty = maxQty.value
  return qty
}
const qtyLimitNote = computed(() => {
  const parts = []
  if (minQty.value > 1) parts.push(`Minimum order: ${minQty.value}`)
  if (maxQty.value != null) parts.push(`Maximum order: ${maxQty.value}`)
  return parts.join(' · ')
})

// For variant products, availability/stock only make sense once a variant is chosen.
const needsSelection = computed(() => hasVariants.value && !selectedVariant.value)

// A quote-only product is never sold from stock (REQ-INQ-001), so no availability state is shown or
// enforced for it — only the variant selection still has to be made.
const availability = computed(() => {
  if (needsSelection.value) return { label: 'Select options', color: 'grey-6' }
  if (isInquiryProduct.value) return { label: 'Available to order', color: 'primary' }
  if (commerce.isOutOfStock(product.value, stock.value)) return { label: 'Out of stock', color: 'grey' }
  if (stock.value > 0) return { label: 'In stock', color: 'positive' }
  if (product.value?.allowBackorder || commerce.commerce.value.allowBackorders) return { label: 'Available on backorder', color: 'warning' }
  return { label: 'Available', color: 'positive' }
})

const isOutOfStock = computed(() => availability.value.color === 'grey')

// The available-quantity hint shown next to the badge (once a variant is picked, or for simple products).
const stockNote = computed(() => {
  if (isInquiryProduct.value || needsSelection.value || stock.value <= 0) return null
  return stock.value <= 5
    ? { text: `Only ${stock.value} left`, cls: 'text-orange-9' }
    : { text: `${stock.value} in stock`, cls: 'text-grey-7' }
})
const restockNote = computed(() => {
  if (isInquiryProduct.value) return null
  if (stock.value > 0 || !product.value?.allowBackorder || !product.value?.estimatedRestockDate) return null
  return `Estimated restock: ${formatDate(product.value.estimatedRestockDate)}`
})

const inCompare = computed(() => (product.value ? has(product.value.id) : false))

const sections = computed(() =>
  [
    { title: 'Related Products', products: product.value?.relatedProducts || [] },
    { title: 'Customers Also Bought', products: product.value?.crossSells || [] },
    // Hidden by Catalog Config "Show You May Also Like" = off.
    { title: 'You May Also Like', products: commerce.commerce.value.showYouMayAlsoLike === false ? [] : (product.value?.upSells || []) }
  ].filter((s) => s.products.length)
)

const { branding } = useStorefront()

// Shared page = this product's address without query/hash; title = "Product | Store" (as the PHP site).
const shareLink = computed(() => (typeof window !== 'undefined' && product.value ? window.location.origin + window.location.pathname : ''))
const shareTitle = computed(() => [product.value?.name, branding.value?.brandName].filter(Boolean).join(' | '))

// schema.org JSON-LD is best-effort: a failure only drops the structured data, never the page.
async function loadSchema (productId) {
  schema.value = null
  try {
    schema.value = await storefrontApi.productSchema(productId)
  } catch (e) {
    schema.value = null
  }
}

// Draft preview: when an admin with catalog access is signed in on this browser, product pages load
// through the Catalog-gated admin preview endpoint, so unpublished drafts render (with a banner) by ANY
// link — "Preview in store", an old tab, a typed URL. Everyone else uses the public, published-only
// endpoint. If the preview call fails for any reason other than "not found" (no catalog access,
// expired session…), the page quietly falls back to the public endpoint.
const authStore = useAuthStore()
const { has: hasPermission } = usePermissions()
const canPreviewDrafts = computed(() => authStore.isAuthenticated && hasPermission('Catalog.Read'))

async function fetchProduct (idOrSlug) {
  if (!canPreviewDrafts.value) return storefrontApi.productDetail(idOrSlug)
  try {
    return await storefrontApi.productPreview(idOrSlug)
  } catch (err) {
    if (err?.response?.status === 404) throw err
    return storefrontApi.productDetail(idOrSlug)
  }
}

async function load () {
  loading.value = true
  variantId.value = null
  customValues.value = {}
  quantity.value = 1
  tab.value = 'description'
  reviewSummary.value = null
  notifyRequested.value = false
  try {
    product.value = await fetchProduct(route.params.idOrSlug)
    quantity.value = minQty.value
    if (product.value?.id && product.value.isPublished !== false) {
      record(product.value.id)
      loadSchema(product.value.id)
    }
  } catch (err) {
    product.value = null
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
  await nextTick()
  await resumeNotify()
}

// Mandatory custom-input attributes must be filled in first; the selector surfaces the errors.
function optionsValid () {
  if (optionsRef.value && !optionsRef.value.validate()) {
    notify.warning('Fill in the required options first')
    return false
  }
  return true
}

// The cart payload for the typed values; blank (optional) ones are simply not recorded.
function cartPayload () {
  return {
    productId: product.value.id,
    productVariantId: variantId.value || null,
    quantity: clampQty(quantity.value),
    customAttributes: Object.entries(customValues.value)
      .filter(([, value]) => String(value ?? '').trim())
      .map(([attributeId, value]) => ({ attributeId, value: String(value).trim() })),
    // Online gift certificate: sender / recipient details (validated again by the server).
    ...(isOnlineGiftCertificate.value && gcDetailsRef.value ? gcDetailsRef.value.payload() : {})
  }
}

async function giftCertificateDetailsValid () {
  if (!isOnlineGiftCertificate.value) return true
  if (gcDetailsRef.value && await gcDetailsRef.value.validate()) return true
  notify.warning('Fill in the gift certificate details first')
  return false
}

async function onAddToCart () {
  if (!product.value || addingToCart.value) return
  if (!optionsValid()) return
  if (!(await giftCertificateDetailsValid())) return
  addingToCart.value = true
  try {
    await addItem(cartPayload())
    // Each certificate is its own cart line: clear the recipient so the next one starts fresh.
    if (isOnlineGiftCertificate.value) gcDetailsRef.value?.resetRecipient()
    notify.success('Added to cart')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    addingToCart.value = false
  }
}

// Buy Now — add the current selection to the cart, then go straight to checkout.
// On success the component unmounts on navigation, so the spinner is only cleared on error.
async function onBuyNow () {
  if (!product.value || buyingNow.value || addingToCart.value) return
  if (!optionsValid()) return
  if (!(await giftCertificateDetailsValid())) return
  buyingNow.value = true
  try {
    await addItem(cartPayload())
    router.push({ name: 'shop-checkout' })
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    buyingNow.value = false
  }
}

// "Notify Me" (PHP parity): a guest signs in first and is signed up on the way back, via ?notify=<variant id or 1>.
const requestingNotify = ref(false)
const notifyRequested = ref(false)
watch(variantId, () => { notifyRequested.value = false })

async function onNotifyMe () {
  if (!product.value || requestingNotify.value) return
  if (!authStore.isAuthenticated) return goToLoginForNotify()
  requestingNotify.value = true
  try {
    await stockNotificationApi.request({ productId: product.value.id, productVariantId: variantId.value || null })
    notifyRequested.value = true
    notify.success('You will be notified once this item is back in stock')
  } catch (err) {
    if (err?.response?.status === 401) goToLoginForNotify()
    else notify.error(getApiErrorMessage(err))
  } finally {
    requestingNotify.value = false
  }
}

function goToLoginForNotify () {
  const back = router.resolve({ path: route.path, query: { ...route.query, notify: variantId.value || '1' } })
  router.push({ name: 'shop-login', query: { redirect: back.fullPath } })
}

async function resumeNotify () {
  const wanted = route.query.notify
  if (!wanted || !product.value) return
  const { notify: _done, ...query } = route.query
  await router.replace({ path: route.path, query })
  if (!authStore.isAuthenticated) return
  if (wanted !== '1') {
    variantId.value = wanted
    await nextTick()
  }
  if (isOutOfStock.value) await onNotifyMe()
}

async function onAddToWishlist () {
  if (!product.value) return
  addingToWishlist.value = true
  try {
    await wishlistApi.addItem({ productId: product.value.id, productVariantId: variantId.value || null })
    notify.success('Saved to your wishlist')
  } catch (err) {
    if (err?.response?.status === 401) notify.warning('Sign in to save items to your wishlist')
    else notify.error(getApiErrorMessage(err))
  } finally {
    addingToWishlist.value = false
  }
}

function onToggleCompare () {
  if (!product.value) return
  const result = toggle(product.value.id)
  if (result.full) notify.warning('You can compare up to ' + max + ' products.')
  else if (result.removed) notify.info('Removed from compare')
  else notify.success('Added to compare')
}

watch(() => route.params.idOrSlug, load)
onMounted(load)

const contentRef = ref(null)

async function scrollToReviewTab () {
  tab.value = 'reviews'
  await nextTick()
  contentRef.value?.$el?.scrollIntoView({
    behavior: 'smooth',
    block: 'nearest'
  })
}
</script>

<style scoped lang="scss">
.storefront-rich-text {
  :deep(img) { max-width: 100%; height: auto; }
}
.sf-notify {
  border: 1px solid var(--sf-border);
  border-radius: var(--sf-radius);
  padding: 20px;
  line-height: 1.7;
}
.sf-qty {
  border: 1px solid var(--sf-border);
  border-radius: var(--sf-radius);
}
.sf-qty__input {
  width: 48px;
  border: none;
  text-align: center;
  font-size: 15px;
  outline: none;
  -moz-appearance: textfield;
}
.sf-qty__input::-webkit-outer-spin-button,
.sf-qty__input::-webkit-inner-spin-button { -webkit-appearance: none; margin: 0; }
.sf-meta__k {
  display: inline-block;
  width: 90px;
  color: var(--sf-muted);
  text-transform: uppercase;
  font-size: 11px;
  letter-spacing: 0.4px;
}
.sf-tabs { border-bottom: 1px solid var(--sf-border); }
</style>
