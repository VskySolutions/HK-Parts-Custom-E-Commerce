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
      <article v-else-if="page" :class="['sf-cms-page', 'sf-cms-page--' + page.template, page.cssClass]">
        <!-- Custom page styles (PHP {!! $page->styles !!}) -->
        <CmsRawHtml v-if="page.styles" :html="page.styles" />
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <template v-if="page.parent">
            <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
            <router-link class="sf-crumbs__link" :to="{ name: 'shop-cms-page', params: { slug: page.parent.slug } }">{{ page.parent.title }}</router-link>
          </template>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <h1 class="sf-crumbs__current">{{ heading || page.title }}</h1>
        </nav>

        <img v-if="page.imageUrl" :src="$media(page.imageUrl)" :alt="page.imageAlt || page.title" class="sf-cms-page__header-img q-mb-md">

        <!-- Layout → Widgets placed "upper_body" on this page -->
        <CmsWidgets :page-slug="page.slug" location="upper_body" />

        <div class="row q-col-gutter-lg">
          <!-- "content" template: side navigation (sub-pages) + CTAs on the left (PHP content-left);
               CTAs, location "left", linked to this page show on every template as before. -->
          <div v-show="hasLeft" class="col-12 col-md-3">
            <nav v-if="sideNav.length" class="sf-side-nav q-mb-md" aria-label="Section">
              <router-link
                v-for="p in sideNav"
                :key="p.slug"
                :to="{ name: 'shop-cms-page', params: { slug: p.slug } }"
                class="sf-side-nav__link"
                :class="{ 'sf-side-nav__link--active': p.slug === page.slug }"
              >{{ p.title }}</router-link>
            </nav>
            <CmsCtas location="left" :page-slug="page.slug" @loaded="ctaCount = $event" />
          </div>
          <div class="col-12" :class="{ 'col-md-9': hasLeft }">
            <!-- eslint-disable-next-line vue/no-v-html -->
            <div v-if="safeShort" class="sf-cms-body sf-cms-page__short" v-html="safeShort" @click="onBodyClick" />
            <!-- eslint-disable-next-line vue/no-v-html -->
            <div class="sf-cms-body" v-html="safeBody" @click="onBodyClick" />
            <CmsWidgets :page-slug="page.slug" location="middle_body" />

            <img v-if="page.image2Url" :src="$media(page.image2Url)" :alt="page.image2Alt || page.title" class="sf-cms-page__img2 q-mt-md">
            <CmsRawHtml v-if="page.embed" :html="page.embed" class="sf-cms-page__embed q-mt-md" />

            <!-- Tabs (Page attributes → Has Tabs?) -->
            <div v-if="page.tabs && page.tabs.length" class="q-mt-lg">
              <q-tabs v-model="activeTab" dense align="left" no-caps active-color="primary" indicator-color="primary" class="text-grey-8">
                <q-tab v-for="t in page.tabs" :key="t.sort" :name="t.sort" :label="t.label || 'Tab ' + t.sort" />
              </q-tabs>
              <q-separator />
              <q-tab-panels v-model="activeTab" animated>
                <q-tab-panel v-for="t in page.tabs" :key="t.sort" :name="t.sort" class="q-px-none">
                  <!-- eslint-disable-next-line vue/no-v-html -->
                  <div class="sf-cms-body" v-html="safeHtml(t.body)" @click="onBodyClick" />
                </q-tab-panel>
              </q-tab-panels>
            </div>

            <!-- Page attributes -->
            <EntryExtras v-if="page.extraFields && page.extraFields.length" :entry="{ extraFields: page.extraFields }" class="q-mt-lg" />

            <!-- "sitemap" template: page navigation + top categories (PHP sitemap.blade.php) -->
            <div v-if="page.template === 'sitemap'" class="row q-col-gutter-lg q-mt-md">
              <div class="col-12 col-md-6">
                <h3 class="sf-sitemap__title">Page Navigation</h3>
                <ul class="sf-sitemap__list">
                  <li v-for="p in page.sitemapPages" :key="p.slug">
                    <router-link :to="{ name: 'shop-cms-page', params: { slug: p.slug } }"><b>{{ p.title }}</b></router-link>
                    <ul v-if="p.children.length">
                      <li v-for="c in p.children" :key="c.slug">
                        <router-link :to="{ name: 'shop-cms-page', params: { slug: c.slug } }">{{ c.title }}</router-link>
                        <ul v-if="c.children.length">
                          <li v-for="g in c.children" :key="g.slug"><router-link :to="{ name: 'shop-cms-page', params: { slug: g.slug } }">{{ g.title }}</router-link></li>
                        </ul>
                      </li>
                    </ul>
                  </li>
                </ul>
              </div>
              <div class="col-12 col-md-6">
                <h3 class="sf-sitemap__title">Product Categories</h3>
                <ul class="sf-sitemap__list">
                  <li v-for="c in sitemapCategories" :key="c.id">
                    <router-link :to="{ name: 'shop-category', params: { idOrSlug: c.slug || c.id } }">{{ c.name }}</router-link>
                  </li>
                </ul>
              </div>
            </div>
          </div>
        </div>
      </article>
    </div>
    <template v-if="page && page.slug === 'contact-us'">
      <ContactUsForm />
    </template>
    <!-- Layout → Widgets placed "after_content" / "lower_body" (PHP layouts/default widgets include) -->
    <template v-if="page">
      <!-- Layout → Product Blocks linked to this page (entry → Page Assn.) -->
      <PageProductBlocks :page-slug="page.slug" />
      <!-- Layout → Media entries linked to this page (entry → Page Assn.) -->
      <PageMedia :page-slug="page.slug" />
      <CmsWidgets :page-slug="page.slug" location="after_content" />
      <CmsWidgets :page-slug="page.slug" location="lower_body" />
      <!-- Custom page scripts (PHP {!! $page->scripts !!}) -->
      <CmsRawHtml v-if="page.scripts" :key="'scripts-' + page.id" :html="page.scripts" />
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
import PageProductBlocks from 'modules/storefront/components/layout/PageProductBlocks.vue'
import PageMedia from 'modules/storefront/components/layout/PageMedia.vue'
import CmsCtas from 'modules/storefront/components/layout/CmsCtas.vue'
import CmsRawHtml from 'modules/storefront/components/layout/CmsRawHtml.vue'
import EntryExtras from 'modules/storefront/components/layout/EntryExtras.vue'
import { storefrontApi } from 'modules/storefront/api'

import ContactUsForm from 'modules/contact-us/components/contact-us.vue'

const route = useRoute()
const router = useRouter()

const page = ref(null)
const loading = ref(true)
const notFound = ref(false)
const ctaCount = ref(0)

const safeBody = computed(() => absolutizeMedia(sanitizeCmsHtml(page.value && page.value.body)))
const safeShort = computed(() => {
  const html = page.value && page.value.shortDescription
  // PHP pages often kept an empty "<p><br></p>" short description — treat markup without text as empty.
  if (!html || !html.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, '').trim()) return ''
  return absolutizeMedia(sanitizeCmsHtml(html))
})
function safeHtml (html) { return absolutizeMedia(sanitizeCmsHtml(html || '')) }
const activeTab = ref(1)
const sideNav = computed(() => (page.value && page.value.template === 'content' ? page.value.sideNavigation || [] : []))
const hasLeft = computed(() => ctaCount.value > 0 || sideNav.value.length > 0)

// "sitemap" template: the top-level product categories (PHP root category children).
const sitemapCategories = ref([])
async function loadSitemapCategories () {
  try {
    const data = await storefrontApi.categories()
    const list = Array.isArray(data) ? data : data?.items || []
    const roots = list.filter((c) => !c.parentId)
    // A single root category (PHP getRootCategory) → list its children, as the PHP sitemap did.
    sitemapCategories.value = roots.length === 1 && (roots[0].children || []).length ? roots[0].children : roots
  } catch { sitemapCategories.value = [] }
}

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
    if (data) {
      page.value = data
      activeTab.value = data.tabs && data.tabs.length ? data.tabs[0].sort : 1
      if (data.template === 'sitemap' && !sitemapCategories.value.length) loadSitemapCategories()
    } else notFound.value = true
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
.sf-cms-page__header-img, .sf-cms-page__img2 { max-width: 100%; height: auto; border-radius: var(--sf-radius); display: block; }
.sf-cms-page__short { font-weight: 500; }
.sf-side-nav { display: flex; flex-direction: column; border: 1px solid var(--sf-border); border-radius: var(--sf-radius); overflow: hidden; }
.sf-side-nav__link { padding: 10px 14px; color: var(--sf-text); text-decoration: none; border-bottom: 1px solid var(--sf-border); }
.sf-side-nav__link:last-child { border-bottom: 0; }
.sf-side-nav__link:hover { background: var(--sf-surface-alt); }
.sf-side-nav__link--active { color: var(--sf-accent); font-weight: 600; }
.sf-sitemap__title { font-size: 18px; margin: 0 0 8px; }
.sf-sitemap__list { padding-left: 1.2em; line-height: 1.9; }
.sf-sitemap__list a { color: var(--sf-accent); }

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
