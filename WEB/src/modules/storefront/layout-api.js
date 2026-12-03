/*
 * Storefront Layout content (PHP Layout menu, rendered on the website): content blocks, marketing panels,
 * CTAs, component entries, page widgets and overlay campaigns. All public (anonApi); only active,
 * in-window content comes back.
 */
import { anonApi, unwrap, qsSerializer, mediaUrl } from 'services/api'

const BASE = '/api/storefront/layout'

// Component security (PHP Classes/RestrictedFiles) checks a visitor cookie. Cross-origin API calls carry no
// cookies, so the page's cookies go along in a header on the requests that return component entries.
function cookieHeaders () {
  return typeof document !== 'undefined' && document.cookie ? { 'X-Storefront-Cookies': document.cookie } : {}
}

export const layoutApi = {
  // [{ alias, name, body, imageUrl, imageAlt }] for the given aliases (unknown / inactive ones are skipped).
  blocks (aliases) {
    return anonApi.get(BASE + '/blocks', { params: { aliases: aliases.join(',') } }).then(unwrap)
  },
  marketingPanels () {
    return anonApi.get(BASE + '/marketing-panels').then(unwrap)
  },
  // pageSlug → CTAs linked to that CMS page; location narrows to one placement (left, product_left, …).
  ctas (params = {}) {
    return anonApi.get(BASE + '/ctas', { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  entries (alias, params = {}) {
    return anonApi.get(BASE + '/components/' + encodeURIComponent(alias) + '/entries', { params, paramsSerializer: qsSerializer, headers: cookieHeaders() }).then(unwrap)
  },
  entry (alias, slug) {
    return anonApi.get(BASE + '/components/' + encodeURIComponent(alias) + '/entries/by-slug/' + encodeURIComponent(slug), { headers: cookieHeaders() }).then(unwrap)
  },
  componentCategories (alias) {
    return anonApi.get(BASE + '/components/' + encodeURIComponent(alias) + '/categories').then(unwrap)
  },
  // Widgets placed on a CMS page (each carries its location and live entries).
  widgets (pageSlug) {
    return anonApi.get(BASE + '/widgets', { params: { pageSlug }, headers: cookieHeaders() }).then(unwrap)
  },
  // The first active widget with this template, outside any page (null when none).
  widgetByTemplate (template) {
    return anonApi.get(BASE + '/widgets/by-template/' + encodeURIComponent(template), { headers: cookieHeaders() }).then(unwrap).then((w) => w || null)
  },
  // Approved comments of an entry: [{ id, author, comment, isAdminReply, createdOnUtc, replies: [...] }]
  comments (alias, slug) {
    return anonApi.get(BASE + '/components/' + encodeURIComponent(alias) + '/entries/by-slug/' + encodeURIComponent(slug) + '/comments').then(unwrap)
  },
  // Held for approval: { author, comment, email? }
  postComment (alias, slug, payload) {
    return anonApi.post(BASE + '/components/' + encodeURIComponent(alias) + '/entries/by-slug/' + encodeURIComponent(slug) + '/comments', payload).then(unwrap)
  },
  overlays (params = {}) {
    return anonApi.get(BASE + '/overlays', { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  trackOverlayView (overlayId) {
    return anonApi.post(BASE + '/overlays/' + overlayId + '/view').catch(() => {})
  },
  trackOverlayConversion (overlayId) {
    return anonApi.post(BASE + '/overlays/' + overlayId + '/conversion').catch(() => {})
  }
}

// PHP root paths that were renamed on this site; everything else one segment deep is resolved by the
// catch-all (CMS page → category → product), see pages/referral.vue.
const LEGACY_PATHS = {
  '/shipping': '/shop/page/shipping-returns',
  '/privacy--terms': '/shop/page/privacy-policy',
  '/customer/dashboard': '/shop/account',
  '/customer/login': '/auth/login',
  '/cart': '/shop/cart',
  '/checkout': '/shop/checkout',
  '/media-center': '/shop/media-center'
}

/** Maps a PHP-era site URL to this storefront's route path (absolute URLs are returned unchanged). */
export function siteUrl (url) {
  if (!url || typeof url !== 'string') return url
  const u = url.trim()
  if (/^(https?:|mailto:|tel:|#)/i.test(u)) return u
  const path = u.startsWith('/') ? u : '/' + u
  const [p, rest = ''] = path.split(/(?=[?#])/)
  const clean = p.replace(/\/+$/, '') || '/'
  if (LEGACY_PATHS[clean]) return LEGACY_PATHS[clean] + rest
  if (clean.startsWith('/media/')) return '/shop' + clean + rest
  if (clean.startsWith('/media-category/')) return '/shop' + clean + rest
  return path
}

/** True for a URL that should open in the SPA router (same-site path, not a file under /uploads). */
export function isInternalUrl (url) {
  return typeof url === 'string' && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/uploads/')
}

/** Points <img>/<a> URLs under /uploads/ at the API origin, where uploaded media is served. */
export function absolutizeMedia (html) {
  if (!html || typeof html !== 'string') return html || ''
  return html.replace(/(\s(?:src|href)=["'])(\/uploads\/[^"']*)/gi, (m, attr, url) => attr + mediaUrl(url))
}

/** Font Awesome classes from PHP content ("fa-truck", "fas fa-plus") → a Quasar icon name. */
export function faIcon (cls) {
  const c = (cls || '').trim()
  if (!c) return null
  return c.startsWith('fa-') ? 'fas ' + c : c
}

/** YouTube video id from any youtu.be / youtube.com URL, or null. */
export function youtubeId (url) {
  const m = /(?:youtu\.be\/|v=|embed\/|shorts\/)([\w-]{11})/.exec(url || '')
  return m ? m[1] : null
}
