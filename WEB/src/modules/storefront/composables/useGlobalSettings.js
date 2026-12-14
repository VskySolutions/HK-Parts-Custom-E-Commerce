/*
 * Settings → Global on the storefront (PHP master layout, GlobalScriptsComposer and checkout confirmation):
 *
 *  - useGlobalSeoDefaults(): title suffix ("Meta Title Always Append"), default description / keywords / share
 *    image and og:site_name. Page-level useStorefrontSeo tags use the same keys, so a record's own SEO wins.
 *  - installGlobalScripts(): "Head Scripts" into <head>, "Footer Scripts" at the end of <body>, and gtag.js for
 *    the GA ID when GA is enabled and the head scripts do not already load it. Once per page load.
 *  - trackOrderConfirmation(orderId): "Order Confirmation Scripts" (variables filled in by the API) and, with
 *    ecommerce tracking on, a GA4 purchase event. Once per order per browser session.
 *
 * Admin script markup is inserted as-is (it is what the admin typed, as on the old site); <script> elements are
 * re-created so the browser runs them.
 */
import { computed, ref } from 'vue'
import { useMeta } from 'quasar'
import { anonApi, unwrap, mediaUrl } from 'services/api'

const config = ref(null)
let configPromise = null
let scriptsInstalled = false

export function loadGlobalConfig () {
  if (!configPromise) {
    configPromise = anonApi.get('/api/storefront/config/global')
      .then(unwrap)
      .then((c) => { config.value = c || {}; return config.value })
      .catch(() => { configPromise = null; config.value = {}; return config.value })
  }
  return configPromise
}

function absolute (url) {
  if (!url) return null
  const resolved = /^(https?:)?\/\//i.test(url) ? url : mediaUrl(url.startsWith('/') ? url : '/' + url)
  if (/^https?:\/\//i.test(resolved)) return resolved
  return typeof window !== 'undefined' ? new URL(resolved, window.location.origin).href : resolved
}

/** Call once in the storefront layout. */
export function useGlobalSeoDefaults () {
  loadGlobalConfig()
  const c = computed(() => config.value || {})
  useMeta(() => {
    const g = c.value
    const append = (g.metaTitleAppend || '').trim()
    const meta = {}
    if (g.metaDescription) {
      meta.description = { name: 'description', content: g.metaDescription }
      meta.ogDescription = { property: 'og:description', content: g.metaDescription }
    }
    if (g.metaKeywords) meta.keywords = { name: 'keywords', content: g.metaKeywords }
    const image = absolute(g.metaImage)
    if (image) meta.ogImage = { property: 'og:image', content: image }
    if (g.ogSiteName) meta.ogSiteName = { property: 'og:site_name', content: g.ogSiteName }
    const result = { meta }
    if (append) {
      // PHP: title + ' ' + suffix on every page; skip when the page title already ends with it.
      result.titleTemplate = (title) => {
        const t = (title || '').trim()
        if (!t) return append
        return t.endsWith(append) ? t : t + ' ' + append
      }
    }
    return result
  })
}

/** Inserts admin HTML into `target`, re-creating <script> elements so they execute. */
function injectHtml (html, target, marker) {
  if (!html || typeof document === 'undefined') return
  const tpl = document.createElement('template')
  tpl.innerHTML = html
  for (const node of Array.from(tpl.content.childNodes)) {
    let el
    if (node.nodeName === 'SCRIPT') {
      el = document.createElement('script')
      for (const attr of Array.from(node.attributes)) el.setAttribute(attr.name, attr.value)
      el.text = node.textContent
    } else {
      el = node
    }
    if (el.nodeType === 1) el.setAttribute('data-global-script', marker)
    target.appendChild(el)
  }
}

function installGtag (gaId) {
  if (window.gtag) return
  window.dataLayer = window.dataLayer || []
  window.gtag = function gtag () { window.dataLayer.push(arguments) }
  window.gtag('js', new Date())
  window.gtag('config', gaId)
  const s = document.createElement('script')
  s.async = true
  s.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(gaId)}`
  s.setAttribute('data-global-script', 'ga')
  document.head.appendChild(s)
}

/** Call once from the storefront layout (client only). */
export async function installGlobalScripts () {
  if (scriptsInstalled || typeof document === 'undefined') return
  scriptsInstalled = true
  const g = await loadGlobalConfig()
  const head = g.headScripts || ''
  if (g.gaEnabled && g.gaId && !/googletagmanager\.com\/gtag\/js/i.test(head)) installGtag(g.gaId)
  injectHtml(head, document.head, 'head')
  injectHtml(g.footerScripts, document.body, 'footer')
}

/** Order confirmation tracking (call when the confirmation panel shows an order). */
export async function trackOrderConfirmation (orderId) {
  if (!orderId || typeof window === 'undefined') return
  const key = `hk.order-tracked.${orderId}`
  try { if (window.sessionStorage.getItem(key)) return } catch (e) { /* storage blocked: track anyway */ }
  let data
  try {
    data = await anonApi.get(`/api/storefront/config/global/order-tracking/${encodeURIComponent(orderId)}`).then(unwrap)
  } catch (e) {
    return // old / unknown order: nothing to track
  }
  try { window.sessionStorage.setItem(key, '1') } catch (e) { /* ignore */ }
  if (!data) return

  if (data.purchase && typeof window.gtag === 'function') {
    const p = data.purchase
    window.gtag('event', 'purchase', {
      transaction_id: p.transactionId,
      affiliation: p.affiliation || undefined,
      value: p.value,
      currency: p.currency,
      tax: p.tax,
      shipping: p.shipping,
      coupon: p.coupon || undefined,
      items: (p.items || []).map((i) => ({
        item_id: i.itemId || undefined,
        item_name: i.itemName,
        price: i.price,
        quantity: i.quantity
      }))
    })
  }
  injectHtml(data.scripts, document.body, 'confirm')
}
