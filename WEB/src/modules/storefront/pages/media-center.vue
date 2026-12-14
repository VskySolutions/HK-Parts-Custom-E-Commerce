<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-lg" :class="category?.cssClass">
      <nav class="sf-crumbs" aria-label="Breadcrumb">
        <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
          <q-icon name="o_home" size="15px" /> Home
        </router-link>
        <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
        <template v-if="category">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-media-center' }">Media Center</router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
        </template>
        <h1 class="sf-crumbs__current">{{ heading || (category ? category.name : 'Media Center') }}</h1>
      </nav>

      <div v-if="notFound" class="text-grey-7 q-py-lg">
        This media category was not found.
        <router-link :to="{ name: 'shop-media-center' }">Back to the Media Center</router-link>
      </div>

      <div v-else class="row q-col-gutter-lg">
        <!-- Category nav (PHP "MEDIA CENTER" left column: the top-level categories) -->
        <div v-if="categories.length" class="col-12 col-md-3">
          <q-card flat bordered>
            <q-card-section class="text-subtitle2 text-weight-bold text-uppercase">Media Center</q-card-section>
            <q-separator />
            <q-list dense class="q-py-sm">
              <q-item
                v-for="c in categories"
                :key="c.id"
                clickable
                :to="categoryRoute(c)"
                :active="category && category.id === c.id"
                active-class="text-primary text-weight-medium"
              >
                <q-item-section>{{ c.name }}</q-item-section>
              </q-item>
            </q-list>
          </q-card>
        </div>

        <div class="col-12" :class="{ 'col-md-9': categories.length }">
          <!-- Category header (PHP list.blade: image and summary; the name is the H1 in the breadcrumb) -->
          <div v-if="category && (category.imageUrl || category.summary || category.body)" class="cms-media-center__head q-mb-lg">
            <img v-if="category.imageUrl" :src="$media(category.imageUrl)" :alt="category.imageAlt || category.name" class="cms-media-center__img q-mb-md">
            <CmsHtml v-if="category.summary" :html="category.summary" class="q-mb-sm" />
            <CmsHtml v-if="category.body" :html="category.body" />
          </div>

          <div v-if="loading" class="row justify-center q-py-xl"><q-spinner color="primary" size="42px" /></div>
          <div v-else-if="!entries.length" class="text-grey-7 q-py-lg">No media has been posted here yet.</div>
          <template v-else>
            <div class="row q-col-gutter-lg">
              <div v-for="e in pageEntries" :key="e.id" class="col-12 col-sm-6 col-lg-4">
                <MediaCard :entry="e" />
              </div>
            </div>
            <!-- PHP paginate(10) -->
            <div v-if="pageCount > 1" class="row justify-end q-mt-lg">
              <q-pagination :model-value="page" :max="pageCount" :max-pages="7" direction-links boundary-links color="primary" @update:model-value="goToPage" />
            </div>
          </template>
        </div>
      </div>
    </div>
  </q-page>
</template>

<script setup>
/*
 * Media Center (PHP DefaultController::buildMediaCenter: /media-center and /media-category/{slug}).
 * Like PHP, the Media Center opens on the first category (by sort order) and each category page shows its
 * image, name and summary, then its live entries newest first (the component's order), 10 to a page.
 * Category SEO comes from the category's SEO section (Layout → Media → Categories).
 */
import { ref, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { layoutApi } from 'modules/storefront/layout-api'
import MediaCard from 'modules/storefront/components/layout/MediaCard.vue'
import CmsHtml from 'modules/storefront/components/layout/CmsHtml.vue'

const PAGE_SIZE = 10

const route = useRoute()
const router = useRouter()
const categories = ref([])
const entries = ref([])
const loading = ref(true)

function categoryRoute (c) {
  return { name: 'shop-media-category', params: { slug: c.slug || c.id } }
}

// /shop/media-center = the first category (PHP: parent_id 0, lowest sort); /media-category/{slug} = that one.
const category = computed(() => {
  const slug = route.params.slug
  if (!slug) return categories.value[0] || null
  return categories.value.find((c) => c.slug === slug || c.id === slug) || null
})
const notFound = computed(() => !loading.value && !!route.params.slug && !category.value)

const page = computed(() => Math.max(1, parseInt(route.query.page, 10) || 1))
const pageCount = computed(() => Math.ceil(entries.value.length / PAGE_SIZE))
const pageEntries = computed(() => entries.value.slice((page.value - 1) * PAGE_SIZE, page.value * PAGE_SIZE))

function goToPage (p) {
  router.push({ query: { ...route.query, page: p > 1 ? p : undefined } })
  if (typeof window !== 'undefined') window.scrollTo({ top: 0, behavior: 'smooth' })
}

const { heading } = useStorefrontSeo(() => ({
  seo: category.value?.seo,
  title: category.value ? category.value.name : 'Media Center',
  description: category.value?.summary || category.value?.body || '',
  image: category.value?.imageUrl
}))

let categoriesLoaded = null
function loadCategories () {
  if (!categoriesLoaded) {
    categoriesLoaded = layoutApi.componentCategories('media')
      .then((rows) => { categories.value = Array.isArray(rows) ? rows : [] })
      .catch(() => { categories.value = [] })
  }
  return categoriesLoaded
}

watch(() => route.params.slug, async (slug) => {
  loading.value = true
  await loadCategories()
  const current = category.value
  try {
    // No categories at all: show every entry rather than an empty page.
    const categorySlug = current ? (current.slug || undefined) : undefined
    if (slug && !current) { entries.value = []; return }
    const rows = await layoutApi.entries('media', { categorySlug, limit: 500 })
    if (slug === route.params.slug) entries.value = Array.isArray(rows) ? rows : []
  } catch {
    entries.value = []
  } finally {
    loading.value = false
  }
}, { immediate: true })
</script>

<style scoped lang="scss">
.cms-media-center__img { display: block; max-width: 100%; height: auto; }
</style>
