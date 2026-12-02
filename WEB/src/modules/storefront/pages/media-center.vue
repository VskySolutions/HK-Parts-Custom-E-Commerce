<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-lg">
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

      <div class="row q-col-gutter-lg">
        <!-- Category nav (PHP media left column) -->
        <div v-if="categories.length" class="col-12 col-md-3">
          <q-card flat bordered>
            <q-card-section class="text-subtitle2 text-weight-bold">Categories</q-card-section>
            <q-separator />
            <q-list dense class="q-py-sm">
              <q-item clickable :to="{ name: 'shop-media-center' }" :active="!category" active-class="text-primary text-weight-medium" exact>
                <q-item-section>All Media</q-item-section>
              </q-item>
              <q-item
                v-for="c in categories"
                :key="c.id"
                clickable
                :to="{ name: 'shop-media-category', params: { slug: c.slug || c.id } }"
                :active="category && category.id === c.id"
                active-class="text-primary text-weight-medium"
              >
                <q-item-section>{{ c.name }}</q-item-section>
              </q-item>
            </q-list>
          </q-card>
        </div>

        <div class="col-12" :class="{ 'col-md-9': categories.length }">
          <CmsHtml v-if="category && category.summary" :html="category.summary" class="q-mb-md" />
          <div v-if="loading" class="row justify-center q-py-xl"><q-spinner color="primary" size="42px" /></div>
          <div v-else-if="!entries.length" class="text-grey-7 q-py-lg">No media has been posted here yet.</div>
          <div v-else class="row q-col-gutter-lg">
            <div v-for="e in entries" :key="e.id" class="col-12 col-sm-6 col-lg-4">
              <MediaCard :entry="e" />
            </div>
          </div>
        </div>
      </div>
    </div>
  </q-page>
</template>

<script setup>
/*
 * Media Center (PHP DefaultController media list: /media-center and /media-category/{slug}) — entries of
 * the "media" component, newest first, optionally narrowed to one of its categories.
 */
import { ref, computed, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { layoutApi } from 'modules/storefront/layout-api'
import MediaCard from 'modules/storefront/components/layout/MediaCard.vue'
import CmsHtml from 'modules/storefront/components/layout/CmsHtml.vue'

const route = useRoute()
const categories = ref([])
const entries = ref([])
const loading = ref(true)

const category = computed(() => {
  const slug = route.params.slug
  return slug ? categories.value.find((c) => c.slug === slug || c.id === slug) || null : null
})

const { heading } = useStorefrontSeo(() => ({
  title: category.value ? category.value.name + ' | Media Center' : 'Media Center',
  description: category.value?.summary || ''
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
  try {
    const rows = await layoutApi.entries('media', { categorySlug: slug || undefined, limit: 200 })
    if (slug === route.params.slug) entries.value = Array.isArray(rows) ? rows : []
  } catch {
    entries.value = []
  } finally {
    loading.value = false
  }
}, { immediate: true })
</script>
