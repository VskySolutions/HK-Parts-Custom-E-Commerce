<template>
  <q-page class="storefront-root">
    <!-- Layout → Marketing Panels (PHP home flexslider). When any panel is live it takes the hero's
         place: HeroBanner sections and the fallback hero are skipped. -->
    <MarketingSlider @loaded="panelCount = $event" />
    <!-- Layout → Widgets placed "upper_body" on the home-page system page -->
    <CmsWidgets page-slug="home-page" location="upper_body" />

    <!-- Loading skeleton -->
    <template v-if="loading">
      <div v-if="!panelCount" class="sf-section">
        <div class="sf-container">
          <q-skeleton height="clamp(280px, 42vw, 520px)" class="sf-skeleton-card" />
        </div>
      </div>
      <div class="sf-section">
        <div class="sf-container">
          <div class="row q-col-gutter-md">
            <div v-for="n in 4" :key="n" class="col-6 col-md-3">
              <q-skeleton height="260px" class="sf-skeleton-card" />
            </div>
          </div>
        </div>
      </div>
    </template>

    <!-- Dynamic Home Page Sections (CMSHomePageSection), rendered in order by type -->
    <template v-else-if="visibleSections.length">
      <template v-for="(section, index) in visibleSections" :key="section.id ?? index">
        <!-- Hero Banner -->
        <HeroCarousel
          v-if="section.type === 'HeroBanner' && !panelCount"
          :slides="toHeroSlides(section.banners)"
        />

        <!-- Featured Categories -->
        <CategoryGrid
          v-else-if="section.type === 'FeaturedCategories'"
          :categories="section.categories"
          :heading="section.displayName || 'Shop by Category'"
          :limit="(section.categories && section.categories.length) || 8"
        />

        <!-- Product Row (collection or auto-generated) -->
        <div v-else-if="section.type === 'ProductRow'" class="sf-section">
          <div class="sf-container">
            <div class="sf-section__head">
              <h2 class="sf-section__title">{{ section.displayName || 'Products' }}</h2>
            </div>
            <ProductCarousel :products="section.products" />
          </div>
        </div>

        <!-- Blog Posts Row -->
        <BlogPostsRow
          v-else-if="section.type === 'BlogPostsRow'"
          :heading="section.displayName || 'From the Blog'"
          :posts="section.posts"
        />

        <!-- Custom HTML Block -->
        <CustomHtmlBlock
          v-else-if="section.type === 'CustomHtmlBlock'"
          :html="section.html"
        />
      </template>
    </template>

    <!-- Empty state / fetch failure — never blank (WO-100 AC-CNT-008.6).
         Falls back to an empty hero + featured categories over the static trust
         bar, each degrading gracefully on its own. -->
    <template v-else>
      <HeroCarousel v-if="!panelCount" />
      <FeatureBar />
      <CategoryGrid :limit="8" />
    </template>

    <!-- CMS → Pages → "Home Page": its "H1 tag text" (SEO tab, else the title) as an <h4> and body, as PHP home.blade's content
         section — shown only when the body has something in it. -->
    <section v-if="!loading && homeBody" class="sf-section sf-home-content">
      <div class="sf-container text-center">
        <h4 class="sf-home-content__title">{{ heading }}</h4>
        <!-- eslint-disable-next-line vue/no-v-html -->
        <div class="sf-cms-body" v-html="homeBody" @click="onBodyClick" />
      </div>
    </section>

    <!-- Layout → Widgets on the home-page system page (PHP page 33 → layouts/home widgets include) -->
    <template v-if="!loading">
      <CmsWidgets page-slug="home-page" location="middle_body" />
      <!-- Layout → Product Blocks linked to the Home Page (entry → Page Assn.) -->
      <PageProductBlocks page-slug="home-page" />
      <!-- Layout → Media entries linked to the Home Page (entry → Page Assn.) -->
      <PageMedia page-slug="home-page" />
      <CmsWidgets page-slug="home-page" location="after_content" />
      <CmsWidgets page-slug="home-page" location="lower_body" />
    </template>

    <!-- Recently viewed (client-side history) — a personalisation strip appended
         below the CMS content, independent of the configured sections. -->
    <div v-if="!loading && showRecent" class="sf-section">
      <div class="sf-container">
        <RecentlyViewed />
      </div>
    </div>
  </q-page>
</template>

<script setup>
/*
 * Dynamic storefront home page (WO-100).
 *
 * Fetches the enabled Home Page Sections (GET /api/storefront/home) on mount and
 * renders each one IN ORDER by `type`:
 *   HeroBanner        -> HeroCarousel (banners mapped to its slide shape)
 *   FeaturedCategories-> CategoryGrid (injected categories, imageUrl when present)
 *   ProductRow        -> ProductCarousel under a .sf-section head (displayName)
 *   BlogPostsRow      -> BlogPostsRow rail
 *   CustomHtmlBlock   -> CustomHtmlBlock (sanitised HTML)
 *
 * Sections whose payload resolves to nothing (empty product/blog/html) self-skip.
 * When NO section renders — zero configured sections OR a failed fetch — a
 * graceful hero + featured-categories fallback keeps the page from ever being
 * blank (AC-CNT-008.6). Each underlying section component keeps its own derived
 * fallback for when its data source is empty.
 */
import { ref, computed, onMounted } from 'vue'
import { mediaUrl } from 'services/api'
import { homeApi } from 'modules/storefront/home-api'
import { useRecentlyViewed } from 'modules/storefront/composables/useStorefrontStorage'
import HeroCarousel from 'modules/storefront/components/home/HeroCarousel.vue'
import FeatureBar from 'modules/storefront/components/home/FeatureBar.vue'
import CategoryGrid from 'modules/storefront/components/home/CategoryGrid.vue'
import BlogPostsRow from 'modules/storefront/components/home/BlogPostsRow.vue'
import CustomHtmlBlock from 'modules/storefront/components/home/CustomHtmlBlock.vue'
import ProductCarousel from 'modules/storefront/components/ProductCarousel.vue'
import RecentlyViewed from 'modules/storefront/components/RecentlyViewed.vue'
import MarketingSlider from 'modules/storefront/components/layout/MarketingSlider.vue'
import CmsWidgets from 'modules/storefront/components/layout/CmsWidgets.vue'
import PageProductBlocks from 'modules/storefront/components/layout/PageProductBlocks.vue'
import PageMedia from 'modules/storefront/components/layout/PageMedia.vue'
import { useRouter } from 'vue-router'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { cmsApi, sanitizeCmsHtml } from 'modules/storefront/cms-api'
import { absolutizeMedia, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'

const router = useRouter()
const sections = ref([])

// CMS → Pages → "Home Page" (system page, slug home-page): H1 + body + the home <head> SEO, as PHP.
const homePage = ref(null)
const homeBody = computed(() => {
  const html = homePage.value && homePage.value.body
  // PHP showed the section whenever the body was set; markup with no text and no image counts as empty here.
  if (!html || (!html.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, '').trim() && !/<(img|iframe|video)\b/i.test(html))) return ''
  return absolutizeMedia(sanitizeCmsHtml(html))
})
const { heading } = useStorefrontSeo(() => homePage.value && {
  seo: homePage.value.seo,
  title: homePage.value.title,
  description: homePage.value.body
})

// Same-site links in the page body (PHP-era paths like /contact-us) open through the router.
function onBodyClick (e) {
  if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return
  const a = e.target.closest && e.target.closest('a[href]')
  if (!a || (a.target && a.target !== '_self')) return
  const href = a.getAttribute('href')
  if (!isInternalUrl(href)) return
  e.preventDefault()
  router.push(siteUrl(href))
}

async function loadHomePage () {
  try { homePage.value = (await cmsApi.page('home-page')) || null } catch { homePage.value = null }
}
const loading = ref(true)
const panelCount = ref(0)

const { recentlyViewedIds } = useRecentlyViewed()
const showRecent = computed(() => (recentlyViewedIds.value || []).length > 0)

// Branded gradient backdrops for hero banners without an image.
const HERO_GRADIENTS = [
  'linear-gradient(120deg, #f5f6fb 0%, #e8ebf6 100%)',
  'linear-gradient(120deg, #f8f3f7 0%, #eee2ee 100%)',
  'linear-gradient(120deg, #eff5f4 0%, #e0efec 100%)'
]

// A section is renderable when it carries content. HeroBanner/FeaturedCategories
// always render (they have derived fallbacks), the content rows only when non-empty.
// Unknown types are skipped. Used to decide the empty-state fallback.
function sectionHasContent (s) {
  if (!s || typeof s !== 'object') return false
  switch (s.type) {
    case 'HeroBanner':
    case 'FeaturedCategories':
      return true
    case 'ProductRow':
      return Array.isArray(s.products) && s.products.length > 0
    case 'BlogPostsRow':
      return Array.isArray(s.posts) && s.posts.length > 0
    case 'CustomHtmlBlock':
      return typeof s.html === 'string' && s.html.trim().length > 0
    default:
      return false
  }
}

const visibleSections = computed(() => (sections.value || []).filter(sectionHasContent))

// Map HeroBanner banners ({ title, subtitle, imageUrl, linkUrl, ctaLabel }) onto the
// HeroCarousel slide shape. The image becomes the slide backdrop under a light scrim
// (the hero text is dark), falling back to a branded gradient when imageless. Returns
// null for an empty list so HeroCarousel uses its own category-derived fallback.
function toHeroSlides (banners) {
  if (!Array.isArray(banners) || !banners.length) return null
  return banners.map((b, i) => ({
    title: b.title,
    subtitle: b.subtitle,
    align: 'left',
    background: b.imageUrl
      ? `linear-gradient(rgba(255,255,255,0), rgba(255,255,255,0)), url("${mediaUrl(b.imageUrl)}") center / cover no-repeat`
      : HERO_GRADIENTS[i % HERO_GRADIENTS.length],
    primaryLabel: b.ctaLabel || (b.linkUrl ? 'Shop now' : null),
    // linkUrl is treated as an internal storefront path (e.g. /shop/category/x);
    // HeroCarousel binds it via router-link :to.
    primaryTo: b.linkUrl || null
  }))
}

async function load () {
  loading.value = true
  try {
    const payload = await homeApi.get()
    sections.value = Array.isArray(payload?.sections) ? payload.sections : []
    console.log("Featured Categories Section:", sections.value)
  } catch (e) {
    // Endpoint unavailable / error: leave sections empty so the graceful fallback
    // renders rather than an error (AC-CNT-008.6).
    sections.value = []
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  load()
  loadHomePage()
})
</script>

<style scoped lang="scss">
// PHP home.blade content section: <section class="section dark-bg" style="padding-top:60px"> —
// moment skin .section.dark-bg { background: #212121; color: #FFF }, centred uppercase H1.
.sf-home-content { background: #212121; color: #fff; padding: 60px 0 40px; }
.sf-home-content__title {
  color: #fff; text-transform: uppercase; letter-spacing: 1px;
  margin: 0 0 16px; font-size: clamp(22px, 3vw, 32px); font-weight: 600; line-height: 1.2;
}
.sf-home-content .sf-cms-body {
  font-size: 15px;
  line-height: 1.75;
  color: #fff;
  // v-html content is not scoped — reach it with :deep().
  :deep(img) { max-width: 100%; height: auto; display: inline-block; }
  :deep(figure) { margin: 0; }
  :deep(h1), :deep(h2), :deep(h3), :deep(h4), :deep(h5), :deep(h6) { color: #fff; margin: 0 0 15px; }
  // PHP look: Raleway, semi-bold, 1px letter-spacing — main lines 18px, the small print (pasted <pre>, or
  // PHP's <h2><span 14px>) 14px with a tall line height. font-family beats pasted inline fonts.
  letter-spacing: 1px;
  :deep(*) { font-family: var(--sf-font) !important; letter-spacing: inherit !important; }
  :deep(h4), :deep(h5), :deep(h6) { font-size: 18px; font-weight: 600; line-height: 1.8; margin: 0 0 4px; }
  :deep(h2), :deep(pre) { font-size: 14px; font-weight: 600; line-height: 2.4; letter-spacing: 1.5px !important; }
  :deep(b), :deep(strong) { font-weight: 600; }
  :deep(p) { margin: 0 0 1em; }
  :deep(p:empty) { margin: 0; }
  :deep(hr) { border: 0 !important; height: 0 !important; background: none !important; border-top: 1px solid rgba(255, 255, 255, 0.7) !important; margin: 10px 0 20px !important; }
  :deep(a) { color: #fff; text-decoration: underline; }
  // Text pasted into the editor from other pages carries inline dark colours (rgb(17,17,17), rgb(51,51,51))
  // that vanish on this dark section; everything in it is white, as on PHP.
  :deep(*) { color: #fff !important; }
  // Pasted <pre> blocks: wrap like normal text instead of a monospace one-liner.
  :deep(pre) { white-space: pre-wrap; background: none; border: 0; }
}
</style>
