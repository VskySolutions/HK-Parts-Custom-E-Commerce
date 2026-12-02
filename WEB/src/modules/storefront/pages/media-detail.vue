<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-lg">
      <div v-if="loading" class="row justify-center q-py-xl"><q-spinner color="primary" size="42px" /></div>

      <q-banner v-else-if="notFound" class="bg-grey-2 rounded-borders q-my-md">
        This article was not found.
        <template #action>
          <q-btn flat no-caps color="primary" label="Media Center" :to="{ name: 'shop-media-center' }" />
        </template>
      </q-banner>

      <article v-else-if="entry" class="cms-media-detail">
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-media-center' }">Media Center</router-link>
          <template v-if="entry.categoryName">
            <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
            <router-link class="sf-crumbs__link" :to="{ name: 'shop-media-category', params: { slug: entry.categorySlug } }">{{ entry.categoryName }}</router-link>
          </template>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <h1 class="sf-crumbs__current">{{ heading || entry.name }}</h1>
        </nav>

        <div v-if="postedOn" class="text-caption text-grey-7 q-mb-md">Posted {{ postedOn }}</div>

        <div v-if="videoId" class="cms-media-detail__video q-mb-lg">
          <iframe
            :src="'https://www.youtube-nocookie.com/embed/' + videoId"
            title="Video"
            frameborder="0"
            allow="accelerometer; encrypted-media; gyroscope; picture-in-picture"
            allowfullscreen
          />
        </div>
        <img v-else-if="entry.imageUrl" :src="$media(entry.imageUrl)" :alt="entry.imageAlt || entry.name" class="cms-media-detail__img q-mb-lg">

        <CmsHtml :html="entry.body || entry.summary" class="cms-media-detail__body" />

        <div class="row q-gutter-sm q-mt-lg">
          <q-btn v-if="entry.documentUrl" unelevated no-caps color="primary" icon="o_cloud_download" label="Download" :href="$media(entry.documentUrl)" target="_blank" />
          <q-btn v-if="entry.url" outline no-caps color="primary" icon="o_open_in_new" :label="entry.urlLabel || 'Read more'" :href="entry.url" target="_blank" rel="noopener" />
          <q-btn flat no-caps color="primary" icon="o_arrow_back" label="Back to Media Center" :to="{ name: 'shop-media-center' }" />
        </div>
      </article>
    </div>
  </q-page>
</template>

<script setup>
/* Media Center article (PHP DefaultController::buildMediaDetail, /media/{slug}). */
import { ref, computed, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { layoutApi, youtubeId } from 'modules/storefront/layout-api'
import CmsHtml from 'modules/storefront/components/layout/CmsHtml.vue'

const route = useRoute()
const entry = ref(null)
const loading = ref(true)
const notFound = ref(false)

const videoId = computed(() => youtubeId(entry.value?.videoUrl))
const postedOn = computed(() => {
  if (!entry.value?.date) return ''
  const d = new Date(entry.value.date)
  return isNaN(d) ? '' : d.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' })
})

const { heading } = useStorefrontSeo(() => entry.value && {
  title: entry.value.name,
  description: entry.value.summary || entry.value.body || ''
})

watch(() => route.params.slug, async (slug) => {
  loading.value = true
  notFound.value = false
  entry.value = null
  try {
    entry.value = await layoutApi.entry('media', slug)
  } catch {
    notFound.value = true
  } finally {
    loading.value = false
  }
}, { immediate: true })
</script>

<style scoped lang="scss">
.cms-media-detail__video { position: relative; aspect-ratio: 16 / 9; max-width: 900px; iframe { position: absolute; inset: 0; width: 100%; height: 100%; } }
.cms-media-detail__img { max-width: 100%; display: block; }
.cms-media-detail__body { font-size: 15px; line-height: 1.75; :deep(img) { max-width: 100%; height: auto; } }
</style>
