<template>
  <q-page class="flex flex-center q-pa-lg">
    <div v-if="notFound" class="text-center">
      <q-icon name="o_error_outline" size="64px" color="grey-7" />
      <div class="text-h4 q-mt-md">404</div>
      <div class="text-subtitle1 text-grey-8 q-mb-md">The page you are looking for does not exist.</div>
      <q-btn unelevated color="primary" label="Back to home" :to="{ name: 'shop-home' }" no-caps />
    </div>
    <q-spinner v-else size="40px" color="primary" />
  </q-page>
</template>

<script setup>
/*
 * Referral → Programs, public side (PHP Referral\Classes\Handler::process). A referral URL is /{slug} (as on the
 * PHP site) or /r/{slug}. The visit is logged against this browser's long-lived referral id, the guest cart is
 * tagged (and gets the coupon for a Coupon Code program), then the visitor is sent to the program's Redirect URL.
 * Any other single-segment URL that is not a program is resolved like PHP's catch-all route — renamed PHP
 * paths, then CMS page, category and product slugs — and only then shows the 404 message here.
 */
import { ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { anonApi, unwrap } from 'services/api'
import { useCart } from 'modules/storefront/composables/useCart'
import { cmsApi } from 'modules/storefront/cms-api'
import { storefrontApi } from 'modules/storefront/api'
import { siteUrl } from 'modules/storefront/layout-api'

const VISITOR_KEY = 'storefront.referralVisitor'

const route = useRoute()
const router = useRouter()
const { sessionId, refresh } = useCart()
const notFound = ref(false)

function uuidV4 () {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') return crypto.randomUUID()
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0
    return (c === 'x' ? r : (r & 0x3) | 0x8).toString(16)
  })
}

// PHP kept the visitor id in a 360-day cookie; localStorage keeps it until the browser data is cleared.
function visitorId () {
  try {
    let id = localStorage.getItem(VISITOR_KEY)
    if (!id) {
      id = uuidV4()
      localStorage.setItem(VISITOR_KEY, id)
    }
    return id
  } catch {
    return uuidV4()
  }
}

onMounted(async () => {
  const slug = route.params.referralSlug || route.params.slug
  if (!slug) { notFound.value = true; return }
  try {
    const result = await anonApi
      .post(`/api/storefront/referrals/${encodeURIComponent(slug)}/visit`, { visitorId: visitorId(), sessionId: sessionId.value })
      .then(unwrap)
    if (result?.appliedCouponCode) refresh().catch(() => {})
    const target = (result?.redirectTo || '/').trim()
    if (/^https?:\/\//i.test(target)) {
      const url = new URL(target)
      if (url.origin !== window.location.origin) { window.location.replace(target); return }
      router.replace(url.pathname + url.search + url.hash)
    } else {
      router.replace(target)
    }
  } catch {
    // Not a referral program. On the bare /{slug} form, resolve the slug like PHP's catch-all route did,
    // so PHP-era links in imported content (/about-us, /hk-parts, /shipping) keep working.
    if (route.params.referralSlug && await resolveSiteSlug(slug)) return
    notFound.value = true
  }
})

async function resolveSiteSlug (slug) {
  const legacy = siteUrl('/' + slug)
  if (legacy !== '/' + slug) { router.replace(legacy); return true }
  const tries = [
    () => cmsApi.page(slug).then((p) => p && { name: 'shop-cms-page', params: { slug } }),
    () => storefrontApi.categoryPage(slug, { page: 1, pageSize: 1 }).then((c) => c && { name: 'shop-category', params: { idOrSlug: slug } }),
    () => storefrontApi.productDetail(slug).then((p) => p && { name: 'shop-product', params: { idOrSlug: slug } })
  ]
  for (const attempt of tries) {
    try {
      const to = await attempt()
      if (to) { router.replace({ ...to, query: route.query, hash: route.hash }); return true }
    } catch { /* not this kind of page */ }
  }
  return false
}
</script>
