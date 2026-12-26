<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-md">
      <q-banner v-if="!loading && notFound" class="bg-grey-2 rounded-borders q-my-md">
        This category was not found.
        <template #action>
          <q-btn flat no-caps color="primary" label="Back to shop" :to="{ name: 'shop-home' }" />
        </template>
      </q-banner>

      <template v-if="!notFound">
        <!-- Configurable category banner (WO-101) — above the breadcrumb/description block -->
        <!-- Layout → Components "Category Banners" attached to this category (PHP ctg-banners); when
             any exist they replace the configured banner image, as on the PHP site. -->
        <CategoryBanners :category-id="categoryId" @loaded="cmsBannerCount = $event" />
        <div v-if="bannerImageUrl && !cmsBannerCount" class="sf-cat-banner q-mb-md">
          <img :src="$media(bannerImageUrl)" :alt="(category.name || 'Category') + ' banner'" class="sf-cat-banner__img">
        </div>

        <!-- Breadcrumb doubles as the page heading — no separate repeated title (REQ-CNT-012.3) -->
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <h1 class="sf-crumbs__current">{{ heading || category.name || 'Category' }}</h1>
        </nav>
        <div v-if="category.description" class="text-body2 text-grey-7 q-mb-md" v-html="absolutizeMedia(category.description)" />

        <div class="row q-col-gutter-lg">
          <!-- ===== Sidebar ===== -->
          <div class="col-12 col-md-3">
            <!-- Mobile: toggle -->
            <q-btn
              class="lt-md q-mb-md full-width"
              outline
              color="dark"
              no-caps
              icon="o_tune"
              label="Filters"
              @click="filtersOpen = !filtersOpen"
            />

            <div v-show="filtersOpen || $q.screen.gt.sm">
              <!-- Category tree -->
              <q-card flat bordered class="q-mb-md">
                <q-card-section class="text-subtitle2 text-weight-bold">Categories</q-card-section>
                <q-separator />
                <q-list dense class="q-py-sm">
                  <template v-for="top in categoryTree" :key="top.id">
                    <q-item
                      clickable
                      :active="isActive(top)"
                      active-class="text-primary text-weight-medium"
                      :to="categoryTo(top)"
                      style="display: none;"
                    >
                      <q-item-section>{{ top.name }}</q-item-section>
                      <!-- <q-item-section side><span class="text-caption text-grey-6">{{ top.productCount }}</span></q-item-section> -->
                      <q-item-section side>
                        <q-icon name="o_arrow_right" class="text-grey-6" size="17px" />
                      </q-item-section>
                    </q-item>
                    <template v-if="top.children && top.children.length">
                      <!-- <q-item
                        v-for="child in top.children"
                        :key="child.id"
                        clickable
                        class="q-pl-lg"
                        :active="isActive(child)"
                        active-class="text-primary text-weight-medium"
                        :to="categoryTo(child)"
                      >
                        <q-item-section>{{ child.name }}</q-item-section>
                        <q-item-section side><span class="text-caption text-grey-6">{{ child.productCount }}</span></q-item-section>
                      </q-item> -->
                      <!-- <div class="q-px-sm" v-for="child in top.children" :key="child.id">
                        <q-item
                          clickable
                          class="q-pl-lg"
                          :active="isActive(child)"
                          active-class="text-primary text-weight-medium"
                          :to="categoryTo(child)"
                          >
                          <q-item-section>{{ child.name }}</q-item-section>
                          <q-item-section side><span class="text-caption text-grey-6">{{ child.productCount }}</span></q-item-section>
                        </q-item>
                        <q-item class="q-ml-sm" v-for="s in child.children" :key="s.id" :to="categoryTo(s)">
                          <q-item-section>{{ s.name }}</q-item-section>
                          <q-item-section side><span class="text-caption text-grey-6">{{ s.productCount }}</span></q-item-section>
                        </q-item>
                      </div> -->
                      <div class="product-filter-expansion q-px-sm" v-for="child in top.children" :key="child.id">
                        <!-- Render q-expansion-item if child has nested children -->
                        <q-expansion-item
                          v-if="child.children && child.children.length"
                          :header-inset-level="0.5"
                          :content-inset-level="1"
                          expand-separator class="product-filter-expansion"
                          expand-icon="o_add"
                        >
                          <template v-slot:header>
                            <q-item-section>
                              <router-link
                                :to="categoryTo(child)"
                                class="text-decoration-none"
                                :class="isActive(child) ? 'text-primary text-weight-medium' : 'text-dark'"
                                @click.stop
                              >
                                {{ child.name }}
                              </router-link>
                            </q-item-section>
                            <q-item-section side>
                              <!-- <span class="text-caption text-grey-6">{{ child.productCount }}</span> -->
                            </q-item-section>
                          </template>

                          <!-- Nested child items -->
                          <q-item
                            v-for="s in child.children"
                            :key="s.id"
                            clickable
                            :active="isActive(s)"
                            active-class="text-primary text-weight-medium"
                            :to="categoryTo(s)"
                            class="q-ml-sm"
                          >
                            <q-item-section>{{ s.name }}</q-item-section>
                            <q-item-section side>
                              <!-- <span class="text-caption text-grey-6">{{ s.productCount }}</span> -->
                              <q-icon name="o_arrow_right" class="text-grey-6" size="17px" />
                            </q-item-section>
                          </q-item>
                        </q-expansion-item>

                        <!-- Render standard q-item if there are no nested children -->
                        <q-item
                          v-else
                          clickable
                          class="q-pl-lg"
                          :active="isActive(child)"
                          active-class="text-primary text-weight-medium"
                          :to="categoryTo(child)"
                        >
                          <q-item-section>{{ child.name }}</q-item-section>
                          <!-- <q-item-section side>
                            <span class="text-caption text-grey-6">{{ child.productCount }}</span>
                          </q-item-section> -->
                          <q-item-section side>
                          <q-icon name="o_arrow_right" class="text-grey-6" />
                        </q-item-section>
                        </q-item>
                      </div>
                    </template>
                  </template>
                </q-list>
              </q-card>

              <!-- Active filter chips -->
              <div v-if="activeChips.length" class="q-mb-md">
                <div class="row items-center q-mb-xs">
                  <span class="text-caption text-grey-7 col">Active filters</span>
                  <q-btn flat dense no-caps size="sm" color="primary" label="Clear all" @click="clearFilters" />
                </div>
                <q-chip
                  v-for="chip in activeChips"
                  :key="chip.optionId"
                  removable
                  dense
                  color="grey-3"
                  @remove="removeOption(chip.optionId)"
                >
                  {{ chip.value }}
                </q-chip>
              </div>

              <!-- Price + spec facets -->
              <q-card flat bordered class="q-pa-md">
                <FilterPanel
                  :facets="facetGroups"
                  :model-value="selectedOptionIds"
                  show-price
                  show-stock
                  :min-price="minPrice"
                  :max-price="maxPrice"
                  :in-stock-only="inStockOnly"
                  @update:model-value="onFiltersChange"
                  @update:min-price="onPriceChange('min', $event)"
                  @update:max-price="onPriceChange('max', $event)"
                  @update:in-stock-only="onStockChange"
                  @clear="clearFilters"
                />
              </q-card>
            </div>
            <!-- Layout → CTAs, location "product_left" (PHP ctaEcom include in the category left column) -->
            <CmsCtas location="product_left" />
          </div>

          <!-- ===== Main ===== -->
          <div class="col-12 col-md-9">
            <!-- Configurable promotional description (WO-101) — above the product grid -->
            <!-- eslint-disable-next-line vue/no-v-html -->
            <div v-if="promoHtml" class="storefront-rich-text sf-cat-promo q-mb-md" v-html="promoHtml" />

            <!-- Top bar (PHP parity): "630 Items  ‹ 1 of 27 ›   Show [24]   Sort By [...]" + view toggle -->
            <ListingToolbar
              v-model:page="page"
              v-model:page-size="pageSize"
              v-model:sort="sort"
              :total-count="totalCount"
              :total-pages="totalPages"
              :sort-options="sortOptions"
              @page-change="onPageChange"
              @page-size-change="onPageSizeChange"
              @sort-change="onSortChange"
            >
              <template #extra>
                <q-btn-toggle
                  v-model="view"
                  dense
                  unelevated
                  toggle-color="primary"
                  color="white"
                  text-color="grey-8"
                  :options="[
                    { value: 'grid4', icon: 'o_grid_view' },
                    { value: 'grid3', icon: 'o_grid_on' },
                    { value: 'list', icon: 'o_view_list' }
                  ]"
                />
              </template>
            </ListingToolbar>

            <q-inner-loading :showing="loading" color="primary" />

            <div v-if="!loading && !displayItems.length" class="text-grey-6 q-py-xl text-center">
              No products match your selection.
            </div>

            <!-- Grid view — pinned products (WO-101) lead, then the regular page -->
            <div v-if="view !== 'list'" class="row q-col-gutter-md">
              <div
                v-for="p in displayItems"
                :key="p.id"
                :class="view === 'grid3' ? 'col-6 col-sm-4' : 'col-6 col-sm-4 col-md-3'"
              >
                <StorefrontProductCard :product="p" />
              </div>
            </div>

            <!-- List view -->
            <!-- <div v-else class="q-gutter-md q-mt-sm">
              <q-card v-for="p in displayItems" :key="p.id" flat bordered class="row no-wrap sf-list-row">
                <router-link :to="productTo(p)" class="sf-list-row__media">
                  <div class="sf-card__badges"><ProductBadges :product="p" /></div>
                  <img v-if="productImage(p)" :src="$media(productImage(p))" :alt="p.name">
                  <div v-else class="full-height row items-center justify-center bg-grey-2 text-grey-5"><q-icon name="o_image" size="36px" /></div>
                </router-link>
                <q-card-section class="col">
                  <router-link :to="productTo(p)" class="text-subtitle1 text-weight-medium sf-list-row__title">{{ p.name }}</router-link>

                  <div class="row items-center q-mt-md q-gutter-md">
                    <div v-if="guestMsrp(p)" class="sf-msrp"><div class="sf-msrp__was">MSRP: {{ formatPrice(guestMsrp(p)) }}</div><div class="sf-msrp__msg">{{ SEE_YOUR_PRICE_TEXT }}</div></div>
                    <span v-else class="sf-card__price-now">{{ formatPrice(p.price) }} <span v-if="p.oldPrice" class="sf-card__price-old">{{ formatPrice(p.oldPrice) }}</span></span>
                    <button v-if="!isOutOfStock(p)" class="sf-btn sf-btn--primary" @click="quickAdd(p)">Add to Cart</button>
                    <button type="button" class="sf-btn sf-btn--outline" :aria-label="`Quick view: ${p.name}`" @click="openQuickView(p)">
                      <q-icon name="o_visibility" size="16px" /> Quick View
                    </button>
                  </div>
                  <q-badge v-if="isOutOfStock(p)" label="Out of stock" class="q-pb-xs bg-24 text-white" />
                </q-card-section>
              </q-card>
            </div> -->
            <!-- List view -->
            <div v-else class="sf-list q-mt-sm">
              <StorefrontProductCard
                v-for="p in displayItems"
                :key="p.id"
                :product="p"
                class="sf-card--list"
              />
            </div>

            <!-- Bottom bar: item count + pager, same as the top bar but without Show / Sort By. -->
            <ListingToolbar
              v-if="!loading && displayItems.length"
              v-model:page="page"
              pager-only
              class="q-mt-lg"
              :total-count="totalCount"
              :total-pages="totalPages"
              @page-change="onPageChange"
            />
          </div>
        </div>

        <!-- YMAL rail (REQ-CNT-012.5) — configured YMAL collection (WO-101) when present,
             otherwise the recently-viewed fallback -->
        <div v-if="commerce.commerce.value.showYouMayAlsoLike !== false && ymalDisplay.length" class="sf-section">
          <div class="sf-section__head"><h2 class="sf-section__title">You May Also Like</h2></div>
          <ProductCarousel :products="ymalDisplay" />
        </div>
      </template>
    </div>

    <!-- Layout → Media entries linked to this category (entry → Catalog Assn. → Categories) -->
    <PageMedia v-if="!notFound" :product-category-id="categoryId" />

    <!-- PHP category.blade: the Features section on the "All" category, Testimonials on every other one. -->
    <TemplateWidget v-if="categoryId" :template="bottomWidgetTemplate" />
  </q-page>
</template>

<script setup>
/*
 * Porto storefront category page (WO-111, builds on WO-19). Left sidebar =
 * category tree + price + spec-attribute facets + active-filter chips; main =
 * breadcrumbs, count, sort, grid(3/4)/list toggle, product grid, pagination, and
 * a "You May Also Like" rail. Preserves WO-19's data flow: the catalog category
 * endpoint can't filter by spec, so an active facet selection re-queries the
 * faceted search endpoint scoped to the resolved categoryId.
 *
 * WO-101 wires in the CategoryPageConfig content (GET /api/storefront/category-config/{id}):
 * a top banner (REQ-CNT-012.1), a promotional HTML description above the grid, pinned
 * products (REQ-CNT-012.2) that lead the listing ahead of the regular page regardless of
 * sort, and a configured "You May Also Like" collection. Each element renders only when
 * configured; with nothing configured the page is exactly the plain WO-111 grid, and the
 * YMAL rail falls back to recently-viewed.
 */
import { ref, computed, watch, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { useQuasar } from 'quasar'
import { storefrontApi, normalizeFacets, listingSortOptions, formatPrice, productImage, productRouteParam } from 'modules/storefront/api'
import { catalogCmsApi, sanitizeCmsHtml } from 'modules/storefront/catalog-cms-api'
import { absolutizeMedia } from 'modules/storefront/layout-api'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { useCategories } from 'modules/storefront/composables/useCategories'
import { useRecentlyViewed } from 'modules/storefront/composables/useStorefrontStorage'
import { useCart } from 'modules/storefront/composables/useCart'
import { useMsrpPricing, SEE_YOUR_PRICE_TEXT } from 'modules/storefront/composables/useMsrpPricing'
import FilterPanel from 'modules/storefront/components/FilterPanel.vue'
import CategoryBanners from 'modules/storefront/components/layout/CategoryBanners.vue'
import CmsCtas from 'modules/storefront/components/layout/CmsCtas.vue'
import ListingToolbar from 'modules/storefront/components/ListingToolbar.vue'
import TemplateWidget from 'modules/storefront/components/layout/TemplateWidget.vue'
import PageMedia from 'modules/storefront/components/layout/PageMedia.vue'
import { useQuickView } from 'modules/storefront/composables/useQuickView'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import ProductBadges from 'modules/storefront/components/ProductBadges.vue'
import StorefrontProductCard from 'modules/storefront/components/StorefrontProductCard.vue'
import ProductCarousel from 'modules/storefront/components/ProductCarousel.vue'

const route = useRoute()
const $q = useQuasar()
const notify = useNotify()
const { categories: categoryTree, loadCategories } = useCategories()
const { recentlyViewedIds } = useRecentlyViewed()
const { addItem } = useCart()
const { guestMsrp } = useMsrpPricing()

// Products per page — the toolbar's "Show" (PHP default 24), remembered in this browser.
const PAGE_SIZES = [12, 24, 48, 96]
const storedSize = Number(typeof localStorage !== 'undefined' && localStorage.getItem('sf.listing.pageSize'))
const pageSize = ref(PAGE_SIZES.includes(storedSize) ? storedSize : 24)
const sortOptions = listingSortOptions

console.log("Category Tree Details:", categoryTree)

const category = ref({})
const bottomWidgetTemplate = computed(() => (category.value.name || '').trim().toLowerCase() === 'all' ? 'features-section' : 'testimonials-full-fader')

// <head> SEO from the central SEO record, falling back to the category's name / description.
const { heading } = useStorefrontSeo(() => category.value.categoryId && {
  seo: category.value.seo,
  title: category.value.name,
  description: category.value.description
})
const categoryId = ref(null)
const cmsBannerCount = ref(0)
const items = ref([])
const totalCount = ref(0)
const page = ref(1)
const sort = ref('')
const view = ref('grid4')
const selectedOptionIds = ref([])
const minPrice = ref(null)
const maxPrice = ref(null)
const inStockOnly = ref(false)
const baseFacets = ref([])
const searchFacets = ref([])
const loading = ref(false)
const notFound = ref(false)
const filtersOpen = ref(false)
const ymal = ref([])

// WO-101 configurable category content (banner / promo / pinned / YMAL). Keyed by
// resolved categoryId so it is fetched once per category, not on every page/sort/filter.
const categoryConfig = ref(null)
const configCategoryId = ref(null)

const totalPages = computed(() => Math.max(1, Math.ceil(totalCount.value / pageSize.value)))

const bannerImageUrl = computed(() => (categoryConfig.value && categoryConfig.value.bannerImageUrl) || null)
const promoHtml = computed(() => absolutizeMedia(sanitizeCmsHtml(categoryConfig.value && categoryConfig.value.promotionalDescription)))
const pinnedProducts = computed(() =>
  Array.isArray(categoryConfig.value && categoryConfig.value.pinnedProducts) ? categoryConfig.value.pinnedProducts : []
)

// Pinned products lead the listing (page 1 only) ahead of the regular grid regardless of
// the active sort; de-duped so a pinned product never also appears in the normal results.
const displayItems = computed(() => {
  const pinned = page.value === 1 ? pinnedProducts.value : []
  if (!pinned.length) return items.value
  const pinnedIds = new Set(pinned.map((p) => p.id))
  return [...pinned, ...items.value.filter((p) => !pinnedIds.has(p.id))]
})

// A configured YMAL collection wins; otherwise fall back to the recently-viewed rail.
const ymalConfigured = computed(() =>
  Array.isArray(categoryConfig.value && categoryConfig.value.ymalProducts) ? categoryConfig.value.ymalProducts : []
)
const ymalDisplay = computed(() => (ymalConfigured.value.length ? ymalConfigured.value : ymal.value))
console.log("You May Also Like", ymalConfigured.value.length + ymalConfigured.value)

const facetGroups = computed(() => {
  if (!searchFacets.value.length) return baseFacets.value
  const counts = {}
  for (const g of searchFacets.value) {
    for (const o of g.options) counts[o.optionId] = o.count
  }
  return baseFacets.value.map((g) => ({
    ...g,
    options: g.options.map((o) => ({ ...o, count: counts[o.optionId] ?? 0 }))
  }))
})

// Map selected option ids → { optionId, value } chips using the facet universe.
const activeChips = computed(() => {
  const lookup = {}
  for (const g of facetGroups.value) {
    for (const o of g.options) lookup[o.optionId] = o.value
  }
  return selectedOptionIds.value.map((id) => ({ optionId: id, value: lookup[id] || 'Filter' }))
})

function categoryTo (cat) {
  return { name: 'shop-category', params: { idOrSlug: cat.slug || cat.id } }
}
function productTo (p) {
  return { name: 'shop-product', params: { idOrSlug: productRouteParam(p) } }
}

const activeKey = computed(() => route.params.idOrSlug)
function isActive (cat) {
  return String(cat.id) === String(activeKey.value) || (cat.slug && cat.slug === activeKey.value)
}
function isBranchActive (top) {
  if (isActive(top)) return true
  return (top.children || []).some((c) => isActive(c))
}

async function loadCategory () {
  loading.value = true
  notFound.value = false
  try {
    const res = await storefrontApi.categoryPage(route.params.idOrSlug, {
      page: page.value,
      pageSize: pageSize.value,
      sort: sort.value || undefined
    })
    category.value = res || {}
    categoryId.value = res?.categoryId || null
    baseFacets.value = normalizeFacets(res?.filters)
    searchFacets.value = []
    items.value = Array.isArray(res?.items) ? res.items : []
    totalCount.value = res?.totalCount || 0
    // Fetch the configurable content once the category id is known (guarded per category).
    loadCategoryConfig()
  } catch (err) {
    notFound.value = true
    category.value = {}
    items.value = []
    totalCount.value = 0
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

// WO-101: load the category's configurable content (banner/promo/pinned/YMAL). Guarded
// so it fetches only when the resolved categoryId changes; degrades to a plain grid on
// an unconfigured category or a missing endpoint.
async function loadCategoryConfig () {
  const id = categoryId.value
  if (!id) {
    categoryConfig.value = null
    configCategoryId.value = null
    return
  }
  if (configCategoryId.value === id) return
  configCategoryId.value = id
  try {
    categoryConfig.value = await catalogCmsApi.categoryConfig(id)
  } catch (e) {
    categoryConfig.value = null
  }
}

// Re-query the faceted search when any spec option / price filter is active.
async function runQuery () {
  const hasFilters = selectedOptionIds.value.length || minPrice.value != null || maxPrice.value != null || inStockOnly.value
  if (!hasFilters) {
    await loadCategory()
    return
  }
  loading.value = true
  try {
    const res = await storefrontApi.search({
      categoryId: categoryId.value,
      specificationOptionIds: selectedOptionIds.value,
      minPrice: minPrice.value ?? undefined,
      maxPrice: maxPrice.value ?? undefined,
      inStockOnly: inStockOnly.value,
      sort: sort.value || undefined,
      page: page.value,
      pageSize: pageSize.value
    })
    items.value = Array.isArray(res?.items) ? res.items : []
    totalCount.value = res?.totalCount || 0
    searchFacets.value = normalizeFacets(res?.facets)
  } catch (err) {
    items.value = []
    totalCount.value = 0
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function onFiltersChange (ids) {
  selectedOptionIds.value = ids
  page.value = 1
  runQuery()
}
function onPriceChange (which, val) {
  if (which === 'min') minPrice.value = val
  else maxPrice.value = val
  page.value = 1
  runQuery()
}
function onStockChange (value) {
  inStockOnly.value = value
  page.value = 1
  runQuery()
}
function removeOption (optionId) {
  selectedOptionIds.value = selectedOptionIds.value.filter((id) => id !== optionId)
  page.value = 1
  runQuery()
}
function clearFilters () {
  selectedOptionIds.value = []
  minPrice.value = null
  maxPrice.value = null
  inStockOnly.value = false
  page.value = 1
  loadCategory()
}
function onSortChange () {
  page.value = 1
  runQuery()
}
function onPageSizeChange (n) {
  try { localStorage.setItem('sf.listing.pageSize', String(n)) } catch (e) { /* private mode */ }
  page.value = 1
  runQuery()
}
function onPageChange () {
  runQuery()
  if (typeof window !== 'undefined') window.scrollTo({ top: 0, behavior: 'smooth' })
}

const { openQuickView } = useQuickView()
const commerce = useCommerceMode()
const isOutOfStock = (p) => commerce.isOutOfStock(p)

async function quickAdd (p) {
  try {
    await addItem({ productId: p.id, quantity: 1 })
    $q.notify({ type: 'positive', message: `${p.name} added to cart`, timeout: 1500 })
  } catch (e) {
    // Out of stock (409 OUT_OF_STOCK): not added — show the server's message ("Sorry, X is out of stock.").
    if (e?.response?.data?.code === 'OUT_OF_STOCK') $q.notify({ type: 'negative', message: getApiErrorMessage(e) })
    else $q.notify({ type: 'info', message: 'Please choose options for this product.' })
  }
}

async function loadYmal () {
  const ids = (recentlyViewedIds.value || []).slice(0, 8)
  if (!ids.length) { ymal.value = []; return }
  try {
    ymal.value = await storefrontApi.recentlyViewed(ids)
  } catch (e) {
    ymal.value = []
  }
}

watch(
  () => route.params.idOrSlug,
  () => {
    page.value = 1
    sort.value = ''
    selectedOptionIds.value = []
    minPrice.value = null
    maxPrice.value = null
    inStockOnly.value = false
    searchFacets.value = []
    categoryConfig.value = null
    configCategoryId.value = null
    loadCategory()
  }
)

onMounted(() => {
  loadCategories()
  loadCategory()
  loadYmal()
})
</script>

<style scoped lang="scss">
.sf-list-row { overflow: hidden; }
.sf-list-row__media {
  position: relative;
  width: 200px;
  min-height: 160px;
  flex: 0 0 200px;
  img { width: 100%; height: 100%; object-fit: contain; display: block; }
}
.sf-list-row__title { text-decoration: none; color: var(--sf-heading); }
.sf-list-row__title:hover { color: var(--sf-accent); }
.sf-list-row__desc {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

/* WO-101 configurable category banner */
.sf-cat-banner__img {
  display: block;
  width: 100%;
  height: auto;
  border-radius: 6px;
}
/* WO-101 promotional description sits above the grid */
.sf-cat-promo { color: var(--sf-body, inherit); }

@media (max-width: 599px) {
  .sf-list-row__media { width: 120px; flex-basis: 120px; }
}
</style>
