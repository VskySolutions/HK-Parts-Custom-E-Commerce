<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-lg">
      <!-- Loading -->
      <div v-if="loading" class="row justify-center q-py-xl">
        <q-spinner color="primary" size="42px" />
      </div>

      <!-- 404 / unpublished -->
      <q-banner v-else-if="notFound" class="bg-grey-2 rounded-borders q-my-md">
        This page was not found.
        <template #action>
          <q-btn flat no-caps color="primary" label="Back to shop" :to="{ name: 'shop-home' }" />
        </template>
      </q-banner>

      <!-- Page -->
      <article v-else-if="page">
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <h1 class="sf-crumbs__current">{{ heading || page.title }}</h1>
        </nav>

        <!-- Layout → Widgets placed "upper_body" on this page -->
        <CmsWidgets :page-slug="page.slug" location="upper_body" />

        <div class="row q-col-gutter-lg">
          <!-- Layout → CTAs, location "left", linked to this page (PHP content-left / ctas include) -->
          <div v-show="ctaCount" class="col-12 col-md-3">
            <CmsCtas location="left" :page-slug="page.slug" @loaded="ctaCount = $event" />
          </div>
          <div class="col-12" :class="{ 'col-md-9': ctaCount }">
            <!-- eslint-disable-next-line vue/no-v-html -->
            <div class="sf-cms-body" v-html="safeBody" @click="onBodyClick" />
            <CmsWidgets :page-slug="page.slug" location="middle_body" />
          </div>
        </div>
      </article>
    </div>
    <ContactUsForm v-if="page && page.slug === 'contact-us'" />
    <!-- Layout → Widgets placed "after_content" / "lower_body" (PHP layouts/default widgets include) -->
    <template v-if="page">
      <CmsWidgets :page-slug="page.slug" location="after_content" />
      <CmsWidgets :page-slug="page.slug" location="lower_body" />
    </template>
  </q-page>
</template>

<script setup>
/*
 * Storefront CMS page viewer (WO-54). Fetches a single published page by slug and
 * renders its title + rich `body` HTML. The body is passed through the minimal
 * client-side sanitiser before v-html; a missing/unpublished page (404) shows a
 * friendly not-found state. metaTitle/metaDescription drive the document head.
 */
import { ref, computed, watch, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { cmsApi, sanitizeCmsHtml } from 'modules/storefront/cms-api'
import { absolutizeMedia, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'
import CmsWidgets from 'modules/storefront/components/layout/CmsWidgets.vue'
import CmsCtas from 'modules/storefront/components/layout/CmsCtas.vue'

import ContactUsForm from 'modules/contact-us/components/contact-us.vue'

const route = useRoute()
const router = useRouter()

const page = ref(null)
const loading = ref(true)
const notFound = ref(false)
const ctaCount = ref(0)

const safeBody = computed(() => absolutizeMedia(sanitizeCmsHtml(page.value && page.value.body)))

// Same-site links in the page body (often PHP-era paths like /contact-us) open through the router.
function onBodyClick (e) {
  if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return
  const a = e.target.closest && e.target.closest('a[href]')
  if (!a || (a.target && a.target !== '_self')) return
  const href = a.getAttribute('href')
  if (!isInternalUrl(href)) return
  e.preventDefault()
  router.push(siteUrl(href))
}

// <head> SEO from the central SEO record, falling back to the page title / body.
const { heading } = useStorefrontSeo(() => page.value && {
  seo: page.value.seo,
  title: page.value.title,
  description: page.value.body
})

async function load () {
  loading.value = true
  notFound.value = false
  page.value = null
  ctaCount.value = 0
  try {
    const data = await cmsApi.page(route.params.slug)
    if (data) page.value = data
    else notFound.value = true
  } catch (e) {
    notFound.value = true
  } finally {
    loading.value = false
  }
}

watch(() => route.params.slug, load)
onMounted(load)
</script>

<style scoped lang="scss">
.sf-cms-body {
  font-size: 15px;
  line-height: 1.75;
  color: var(--sf-text);

  // v-html content is not scoped — reach it with :deep().
  :deep(img) { max-width: 100%; height: auto; border-radius: var(--sf-radius); }
  :deep(h2), :deep(h3), :deep(h4) { margin-top: 1.4em; }
  :deep(p) { margin: 0 0 1em; }
  :deep(ul), :deep(ol) { margin: 0 0 1em; padding-left: 1.4em; }
  :deep(table) { width: 100%; border-collapse: collapse; margin: 0 0 1em; }
  :deep(th), :deep(td) { border: 1px solid var(--sf-border); padding: 8px 10px; text-align: left; }
  :deep(a) { color: var(--sf-accent); }
  :deep(blockquote) {
    margin: 0 0 1em;
    padding: 8px 16px;
    border-left: 3px solid var(--sf-accent);
    color: var(--sf-muted);
    background: var(--sf-surface-alt);
  }
}
</style>
