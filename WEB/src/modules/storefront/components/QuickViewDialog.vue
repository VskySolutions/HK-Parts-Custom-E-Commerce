<template>
  <q-dialog v-model="isOpen" aria-labelledby="sf-quick-view-title">
    <q-card v-if="shown" class="storefront-root sf-quick-view">
      <q-btn v-close-popup round flat dense icon="o_close" aria-label="Close" class="sf-quick-view__close" />
      <div class="row">
        <div class="col-12 col-sm-6 sf-quick-view__media">
          <img v-if="image" :src="$media(image)" :alt="shown.name">
          <q-icon v-else name="o_image" size="72px" color="grey-5" />
        </div>

        <div class="col-12 col-sm-6 q-pa-lg sf-quick-view__info">
          <h2 id="sf-quick-view-title" class="text-h6 text-weight-bold q-ma-none q-mb-sm q-pr-lg">{{ shown.name }}</h2>

          <div class="row q-gutter-xs q-mb-sm"><ProductBadges :product="shown" /></div>

          <div v-if="rating" class="row items-center q-gutter-xs q-mb-sm">
            <StarRating :value="rating.averageRating" :show-count="false" />
            <span class="text-caption text-grey-7">{{ Number(rating.averageRating.toFixed(1)) }} out of 5 stars from {{ rating.totalCount }} review(s)</span>
          </div>

          <div v-if="detail?.sku" class="q-mb-xs"><b>SKU:</b> {{ detail.sku }}</div>

          <!-- Guests see the MSRP instead of the price, as on the cards and the product page. -->
          <div v-if="msrp" class="sf-msrp sf-msrp--lg">
            <div class="sf-msrp__was">MSRP: {{ formatPrice(msrp) }}</div>
            <div class="sf-msrp__msg">{{ SEE_YOUR_PRICE_TEXT }}</div>
          </div>
          <div v-else-if="price != null">
            <div v-if="customerMsrp(shown)" class="sf-card__price-old">MSRP: {{ formatPrice(customerMsrp(shown)) }}</div>
            <div v-if="shown.oldPrice" class="sf-card__price-old">Was: {{ formatPrice(shown.oldPrice) }}</div>
            <div class="text-h5 text-weight-bold" style="color: var(--sf-price)">{{ formatPrice(price) }}</div>
          </div>
          <q-badge v-if="commerce.isOutOfStock(shown)" label="Out of stock" class="q-pb-xs q-mt-xs bg-24 text-white" />

          <div v-if="loading" class="q-py-lg text-center"><q-spinner size="28px" color="primary" /></div>
          <div v-else-if="failed" class="q-my-md text-grey-7">The details could not be loaded. Open the product page to see them.</div>
          <template v-else-if="detail">
            <!-- eslint-disable-next-line vue/no-v-html -->
            <!-- Short description not shown (client R3: one description, on the product page). -->
            <div v-if="detail.specifications?.length" class="q-mt-md">
              <div v-for="s in detail.specifications" :key="s.name"><b>{{ s.name }}:</b> {{ s.value }}</div>
            </div>
            <div v-if="detail.fullDescription" class="q-mt-md">
              <b>Product Description:</b>
              <!-- eslint-disable-next-line vue/no-v-html -->
              <div class="sf-quick-view__html" v-html="absolutizeMedia(detail.fullDescription)" />
            </div>
          </template>

          <router-link :to="detailTo" class="sf-btn sf-btn--primary sf-btn--block q-mt-lg" @click="isOpen = false">View Product</router-link>
        </div>
      </div>
    </q-card>
  </q-dialog>
</template>

<script setup>
/*
 * Quick View popup (PHP product-quick-view.blade.php): image, name, rating, SKU, price, short description,
 * attributes, description and "View Product". Opens at once with what the card knows, then loads the rest.
 */
import { ref, computed, watch } from 'vue'
import { useRoute } from 'vue-router'
import { storefrontApi, formatPrice, productImage, productRouteParam } from 'modules/storefront/api'
import { reviewsApi } from 'modules/storefront/product-engagement-api'
import { absolutizeMedia } from 'modules/storefront/layout-api'
import { useQuickView } from 'modules/storefront/composables/useQuickView'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import { useMsrpPricing, SEE_YOUR_PRICE_TEXT } from 'modules/storefront/composables/useMsrpPricing'
import ProductBadges from 'modules/storefront/components/ProductBadges.vue'
import StarRating from 'modules/storefront/components/StarRating.vue'

const route = useRoute()
const { isOpen, product } = useQuickView()
const commerce = useCommerceMode()
const { guestMsrp, customerMsrp } = useMsrpPricing()

const detail = ref(null)
const rating = ref(null)
const loading = ref(false)
const failed = ref(false)

const shown = computed(() => detail.value || product.value)
const msrp = computed(() => guestMsrp(shown.value))
// A product sold in variants may have no price of its own; the card then carries the lowest one.
const price = computed(() => detail.value?.price ?? product.value?.price ?? null)
const image = computed(() => productImage(product.value) ||
  (detail.value?.images || []).find((i) => i.mediaType === 'Image' && !i.productVariantId)?.url || null)
const detailTo = computed(() => ({ name: 'shop-product', params: { idOrSlug: productRouteParam(product.value) } }))

// Another product may be opened before the first one has loaded: only the latest answer counts.
let request = 0
watch(isOpen, async (open) => {
  const mine = ++request
  if (!open) return
  detail.value = null
  rating.value = null
  failed.value = false
  loading.value = true
  const id = product.value.id
  reviewsApi.list(id).then((res) => {
    const s = res?.summary
    if (mine === request && s && s.enabled !== false && s.totalCount > 0) rating.value = s
  }).catch(() => {})
  try {
    const d = await storefrontApi.productDetail(id)
    if (mine === request) detail.value = d
  } catch (e) {
    if (mine === request) failed.value = true
  } finally {
    if (mine === request) loading.value = false
  }
})

// Browser back / any navigation closes the popup.
watch(() => route.fullPath, () => { isOpen.value = false })
</script>

<style scoped lang="scss">
.sf-quick-view {
  position: relative;
  width: 900px;
  max-width: 95vw;
  min-height: 0;
}
.sf-quick-view__close { position: absolute; top: 8px; right: 8px; z-index: 2; }
.sf-quick-view__media {
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 24px;
  min-height: 220px;
  background: #fff;
  img { max-width: 100%; max-height: 420px; object-fit: contain; }
}
.sf-quick-view__info { background: #f5f5f5; overflow-wrap: anywhere; }
.sf-quick-view__html :deep(img) { max-width: 100%; height: auto; }
</style>
