/*
 * Storefront module API layer (WO-19).
 *
 * Wraps the PUBLIC storefront endpoints exposed by StorefrontCatalogController
 * (/api/storefront/catalog/*) and ProductSearchController (/api/storefront/search).
 * Uses the ANONYMOUS axios instance (`anonApi`) — these routes are
 * [AllowAnonymous] and must not trigger the authenticated instance's 401
 * refresh interceptor.
 *
 * JSON is camelCase and enums serialize as string names (ProductMediaType =
 * Image|Video, ProductType = Simple|Grouped|WithVariants|Downloadable|GiftCard).
 */
import { api, anonApi, customerApi, unwrap, qsSerializer } from 'services/api'

const CATALOG = '/api/storefront/catalog'
const SEARCH = '/api/storefront/search'

export const storefrontApi = {
  // Where an old (PHP-era) site path lives now: URL redirects, then page/category/product/brand slugs.
  // Resolves to { url, isExternal, statusCode, matchedBy }; rejects with 404 when nothing matches.
  resolvePath (path) {
    return anonApi.get('/api/storefront/redirects/resolve', { params: { path } }).then(unwrap)
  },
  // Public enabled-category tree (nested) with published-product counts — header menu + home grid.
  categories () {
    return anonApi.get(CATALOG + '/categories').then(unwrap)
  },
  // Category landing page: meta + a page of published products + filterable specs.
  categoryPage (idOrSlug, params = {}) {
    return anonApi
      .get(CATALOG + '/category/' + encodeURIComponent(idOrSlug), { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  // Full published product detail (variants, media, specs, relationship sections).
  productDetail (idOrSlug) {
    return anonApi.get(CATALOG + '/product/' + encodeURIComponent(idOrSlug)).then(unwrap)
  },
  // Admin draft preview: same payload, but unpublished drafts resolve too. Uses the ADMIN instance
  // (Catalog module required) — the public endpoint above 404s on drafts. _noAuthRedirect: a stale
  // admin session on a storefront page must fail quietly, never bounce the shopper to the admin login.
  productPreview (idOrSlug) {
    return api.get('/api/admin/products/preview/' + encodeURIComponent(idOrSlug), { _noAuthRedirect: true }).then(unwrap)
  },
  // schema.org Product JSON-LD for the detail page <head>.
  productSchema (idOrSlug) {
    return anonApi.get('/api/storefront/products/' + encodeURIComponent(idOrSlug) + '/schema').then(unwrap)
  },
  // Resolve a client-maintained list of product ids to summaries (published only, order preserved).
  recentlyViewed (productIds) {
    return anonApi.post(CATALOG + '/recently-viewed', productIds || []).then(unwrap)
  },
  // Side-by-side comparison (specs + prices) for the given product ids.
  compare (productIds) {
    return anonApi.post(CATALOG + '/compare', productIds || []).then(unwrap)
  },
  // Paged published products sharing a tag (resolved by slug or name).
  byTag (tagSlug, params = {}) {
    return anonApi
      .get(CATALOG + '/tag/' + encodeURIComponent(tagSlug), { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  // Paged published products for an enabled manufacturer (by id or slug).
  byManufacturer (idOrSlug, params = {}) {
    return anonApi
      .get(CATALOG + '/manufacturer/' + encodeURIComponent(idOrSlug), { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  // Faceted keyword search. Array filters (specificationOptionIds) bind from repeated query params.
  search (params = {}) {
    return anonApi.get(SEARCH, { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Autocomplete suggestions: matching product + category names.
  autocomplete (query, limit = 8) {
    return anonApi
      .get(SEARCH + '/autocomplete', { params: { query, limit }, paramsSerializer: qsSerializer })
      .then(unwrap)
  }
}

// ---- cart resource group (WO-28) --------------------------------------------
// A guest cart is keyed by a client-generated session id (persisted in
// localStorage under 'storefront.cartSession' by useCart), sent as the
// `sessionId` query on every call — the backend also accepts an X-Cart-Session
// header. Every mutation returns the recalculated CartDto.
const CART = '/api/cart'

export const cartApi = {
  // Get (or lazily create) the guest cart for this session.
  get (sessionId) {
    return anonApi.get(CART, { params: { sessionId }, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Add a product/variant (increments the line if it already exists — same product, variant AND
  // custom-input values; a different engraving becomes its own line).
  addItem (sessionId, { productId, productVariantId = null, quantity = 1, customAttributes = [], ...giftCertificate }) {
    return anonApi
      .post(
        CART + '/items',
        // giftCertificate = gcSenderName / gcSenderEmail / gcRecipientName / gcRecipientEmail / gcMessage (online certificates)
        { productId, productVariantId, quantity, customAttributes, ...giftCertificate },
        { params: { sessionId }, paramsSerializer: qsSerializer }
      )
      .then(unwrap)
  },
  // Set a line's quantity (0 removes it).
  updateItem (sessionId, itemId, quantity) {
    return anonApi
      .put(CART + '/items/' + encodeURIComponent(itemId), { quantity }, { params: { sessionId }, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  // Remove a single line.
  removeItem (sessionId, itemId) {
    return anonApi
      .delete(CART + '/items/' + encodeURIComponent(itemId), { params: { sessionId }, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  // Gift certificate: apply a code (422 "Invalid Gift Certificate", 429 when rate-limited), remove it, read totals.
  applyGiftCertificate (sessionId, code) {
    return anonApi.post(CART + '/gift-certificate', { code }, { params: { sessionId }, paramsSerializer: qsSerializer }).then(unwrap)
  },
  removeGiftCertificate (sessionId) {
    return anonApi.delete(CART + '/gift-certificate', { params: { sessionId }, paramsSerializer: qsSerializer }).then(unwrap)
  },
  totals (sessionId) {
    return anonApi.get(CART + '/totals', { params: { sessionId }, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Empty the cart.
  clear (sessionId) {
    return anonApi.delete(CART, { params: { sessionId }, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Coupons are keyed by the cart id (see CartCouponController), not the session id.
  // Returns ApplyCouponResult — re-fetch the cart to reflect the change.
  applyCoupon (cartId, code) {
    return anonApi.post(CART + '/apply-coupon', { cartId, code }).then(unwrap)
  },
  // DELETE with a body — RemoveCouponCommand binds { cartId } from the request body.
  removeCoupon (cartId) {
    return anonApi.delete(CART + '/remove-coupon', { data: { cartId } }).then(unwrap)
  }
}

// ---- wishlist resource group (WO-29) ----------------------------------------
// The wishlist belongs to an authenticated customer, so these use the isolated
// storefront customer instance (`customerApi`) — a bearer token from customer
// login (WO-21). Every mutation returns the recalculated WishlistDto.
const WISHLIST = '/api/wishlist'

export const wishlistApi = {
  get () {
    return customerApi.get(WISHLIST).then(unwrap)
  },
  addItem ({ productId, productVariantId = null }) {
    return customerApi.post(WISHLIST + '/items', { productId, productVariantId }).then(unwrap)
  },
  removeItem (itemId) {
    return customerApi.delete(WISHLIST + '/items/' + encodeURIComponent(itemId)).then(unwrap)
  },
  moveToCart (itemId, quantity = 1) {
    return customerApi.post(WISHLIST + '/items/' + encodeURIComponent(itemId) + '/move-to-cart', { itemId, quantity }).then(unwrap)
  }
}

// "Notify Me" on an out-of-stock product: one email when it is back (signed-in customers only).
export const stockNotificationApi = {
  request ({ productId, productVariantId = null }) {
    return customerApi.post('/api/customer/stock-notifications', { productId, productVariantId }).then(unwrap)
  }
}

// ---- checkout resource group (WO-30) ----------------------------------------
const CHECKOUT = '/api/checkout'

export const checkoutApi = {
  // Uses `customerApi` so a logged-in shopper's bearer token flows through — the backend then treats
  // the buyer as authenticated (bypassing the store's guest-ordering gate and linking the order to the
  // customer). For a guest no token is sent, so it behaves exactly like the anonymous instance.

  // Read-only price preview for a delivery address. Returns CheckoutQuote
  // (subtotal, discounts, shippingOptions, tax, total, isRoutable, guestOrderingAllowed).
  quote (payload) {
    return customerApi.post(CHECKOUT + '/quote', payload).then(unwrap)
  },
  // Finalize the order + authorize payment. Returns CheckoutResult — a declined
  // payment comes back with success=false and a retryable pending order. For a redirect
  // gateway (Stripe Checkout) the result carries a redirectUrl to send the buyer to.
  place (payload) {
    return customerApi.post(CHECKOUT + '/place', payload).then(unwrap)
  },
  // "Pay with Gift Certificate": places the order paid entirely by the cart's certificate (same payload as place).
  payWithGiftCertificate (payload) {
    return customerApi.post(CHECKOUT + '/pay-with-gift-certificate', { ...payload, paymentMethod: 'GiftCertificate', payWithGiftCertificate: true }).then(unwrap)
  },
  // "No payment required": the total is 0.00 (e.g. a 100 % coupon). Same payload as place; 409 TOTAL_CHANGED
  // when the total is no longer 0.00 at placement (PY-42).
  payNone (payload) {
    return customerApi.post(CHECKOUT + '/pay-none', { ...payload, paymentMethod: 'NoPaymentRequired', payWithGiftCertificate: false }).then(unwrap)
  },
  // Address verification (docs/shipstation-verification-requirements.md §6.1): { cartId, sessionId, shipTo } →
  // { status: valid|suggested|invalid|unavailable|poBox|notChecked, canContinue, message, messages[], suggestion }.
  verifyAddress (payload) {
    return customerApi.post(CHECKOUT + '/address/verify', payload).then(unwrap)
  },
  // The buyer's answer to "We suggest: …": { cartId, sessionId, shipTo, keepMine }. keepMine=false sends the suggestion.
  acceptAddress (payload) {
    return customerApi.post(CHECKOUT + '/address/accept', payload).then(unwrap)
  },
  // Release the cart's low-stock checkout lock when the countdown runs out (CK-23). Body { cartId, sessionId }.
  releaseLock (payload) {
    return customerApi.post(CHECKOUT + '/lock/release', payload).then(unwrap)
  },
  // Confirm a redirect payment on return: verifies the gateway session and finalizes on success.
  confirm (orderId) {
    return customerApi.post(CHECKOUT + '/confirm', { orderId }).then(unwrap)
  },
  // Confirm an on-site widget payment (Razorpay Checkout): posts the tokens the widget returned for
  // server-side signature verification + capture. `gatewayData` is the provider's raw response
  // (e.g. { razorpay_payment_id, razorpay_order_id, razorpay_signature }).
  confirmClientPayment (orderId, gatewayData) {
    return customerApi.post(CHECKOUT + '/confirm-client-payment', { orderId, gatewayData }).then(unwrap)
  },
  // Re-open a payment session for a still-pending order (retry after a cancelled redirect payment).
  retryPayment (orderId) {
    return customerApi.post(CHECKOUT + '/retry-payment', { orderId }).then(unwrap)
  },
  // Submit an inquiry (quote request) instead of paying (REQ-INQ-001). Returns InquiryResult
  // { inquiryId, referenceNumber, status, estimatedTotal, currencyCode }. No payment is taken.
  submitInquiry (payload) {
    return customerApi.post(CHECKOUT + '/inquiry', payload).then(unwrap)
  },
  // Stores a buyer may collect from (AC-SHP-004.1): id, name, address, operating hours. Anonymous —
  // the choice is offered before any sign-in, and it carries no buyer identity.
  // Pickup method settings: { available, name, handlingFee, minimumOrderAmount, shipToCountries }.
  pickupMethod () {
    return anonApi.get('/api/storefront/pickup-stores/method').then(unwrap)
  },
  pickupStores () {
    return anonApi.get('/api/storefront/pickup-stores').then(unwrap)
  },
  // Guest checkout U-01/U-05: { signedIn, guestAllowed, guestBlockedCode, guestBlockedReason } for this cart.
  options (params) {
    return customerApi.get(CHECKOUT + '/options', { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Guest checkout U-13: { accountExists } for the typed email (POST: the email never goes in a URL).
  contactCheck (email) {
    return anonApi.post(CHECKOUT + '/contact-check', { email }).then(unwrap)
  }
}

// ---- guest orders (docs/guest-checkout-requirements.md §3.7, §3.8) -----------
// No sign-in: a signed token opens one order. Tokens travel in the query string / body, never a path segment.
export const guestOrderApi = {
  // U-60: { orderNumber, email, postalCode, recaptchaToken } → { token }. 404 on any mismatch; 429 after 5 failures.
  lookup (payload) {
    return anonApi.post('/api/orders/lookup', payload).then(unwrap)
  },
  // U-60/U-61: { order, email, accountExists }.
  get (token) {
    return anonApi.get('/api/orders/guest', { params: { token } }).then(unwrap)
  },
  // U-70: { token, password } → { email }; a verification email follows.
  createAccount (token, password) {
    return anonApi.post('/api/orders/guest/account', { token, password }).then(unwrap)
  },
  // U-63: the short list of cancel reasons.
  cancelReasons () {
    return anonApi.get('/api/orders/guest/cancel-reasons').then(unwrap)
  },
  // U-63: ask to cancel an unshipped order; returns the refreshed order view.
  requestCancel (token, reason, comment) {
    return anonApi.post('/api/orders/guest/cancel', { token, reason, comment: comment || null }).then(unwrap)
  },
  // U-63: what can be returned (same shape as the signed-in customer's /returnable).
  returnable (token) {
    return anonApi.get('/api/orders/guest/returnable', { params: { token } }).then(unwrap)
  },
  // U-63: request a return; the payload carries guestToken. Photos (File[]) go as multipart next to the JSON.
  submitReturn (token, payload, photos = []) {
    const form = new FormData()
    form.append('payload', JSON.stringify({ ...payload, guestToken: token }))
    photos.forEach((f) => form.append('photos', f))
    return anonApi.post('/api/orders/guest/returns', form).then(unwrap)
  }
}

// ---- currency resource group (WO-26) ----------------------------------------
// FFL dealer step (docs/ffl-shipping-information-requirements.md §6.1). The browser only talks to our API —
// the dealer directory is searched server-side, so no directory credentials ever reach the page.
export const fflApi = {
  // { enabled, introText, transferWarning, checkoutRadii, publicRadii }
  config () {
    return anonApi.get('/api/ffl/config').then(unwrap)
  },
  // Checkout radius search -> { zip, radius, dealers[], totalFound, truncated, message }
  searchCheckout (zip, radius) {
    return anonApi.get(CHECKOUT + '/ffl/dealers', { params: { zip, radius } }).then(unwrap)
  },
  // Public finder radius search (5–50 mi by default).
  searchPublic (zip, radius) {
    return anonApi.get('/api/ffl/dealers', { params: { zip, radius } }).then(unwrap)
  },
  dealer (key) {
    return anonApi.get(CHECKOUT + '/ffl/dealers/' + encodeURIComponent(key)).then(unwrap)
  },
  // The cart's selected or remembered dealer -> CheckoutFflStateDto. customerApi so a signed-in buyer's
  // last FFL dealer can be remembered (FFL-25/27).
  selection (sessionId) {
    return customerApi.get(CHECKOUT + '/ffl/selection', { params: { sessionId } }).then(unwrap)
  },
  select (sessionId, dealerKey) {
    return customerApi.put(CHECKOUT + '/ffl/selection', { cartId: null, sessionId, dealerKey }).then(unwrap)
  },
  clear (sessionId) {
    return customerApi.delete(CHECKOUT + '/ffl/selection', { params: { sessionId } }).then(unwrap)
  }
}

export const currencyApi = {
  // Enabled display currencies (base first), each with code, symbol and rate.
  list () {
    return anonApi.get('/api/storefront/currencies').then(unwrap)
  }
}

// ---- newsletter (WO-110) ----------------------------------------------------
// POST /api/newsletter/subscribe (StorefrontNewsletterController, WO-56): idempotent single opt-in.
// `source` records where the sign-up came from (footer, home) in admin → Newsletter.
export const newsletterApi = {
  subscribe (email, source, recaptchaToken) {
    return anonApi.post('/api/newsletter/subscribe', {
      email,
      source: source || undefined,
      recaptchaToken: recaptchaToken || undefined
    }).then(unwrap)
  }
}

// ---- Shared display helpers -------------------------------------------------

// Sort options for curated listing pages (category / tag / manufacturer). A blank
// value maps to the backend's curated order (display order, then name).
export const listingSortOptions = [
  { label: 'Featured', value: '' },
  { label: 'Price: Low to High', value: 'price_asc' },
  { label: 'Price: High to Low', value: 'price_desc' },
  { label: 'Name: A to Z', value: 'name_asc' },
  { label: 'Name: Z to A', value: 'name_desc' },
  { label: 'Newest', value: 'newest' }
]

// Sort options for keyword search — relevance is the natural default there.
export const searchSortOptions = [
  { label: 'Relevance', value: 'relevance' },
  ...listingSortOptions.slice(1)
]

// The storefront DTOs do not carry a currency; USD is assumed for display.
const CURRENCY = 'USD'

export function formatPrice (value, currency = CURRENCY) {
  if (value === null || value === undefined || value === '') return '—'
  const n = Number(value)
  if (Number.isNaN(n)) return '—'
  try {
    return new Intl.NumberFormat(undefined, { style: 'currency', currency }).format(n)
  } catch (e) {
    return n.toFixed(2)
  }
}

/*
 * Normalise the two backend facet shapes into one:
 *   category `filters`: { specificationAttributeId, name, options:[{ specificationAttributeOptionId, value }] }
 *   search   `facets` : { specificationAttributeId, name, values:[{ optionId, value, count }] }
 * -> { attributeId, name, options:[{ optionId, value, count|null }] }
 */
export function normalizeFacets (list) {
  if (!Array.isArray(list)) return []
  return list
    .map((g) => ({
      attributeId: g.specificationAttributeId,
      name: g.name || '',
      options: (g.values || g.options || [])
        .map((o) => ({
          optionId: o.optionId ?? o.specificationAttributeOptionId,
          value: o.value || '',
          count: typeof o.count === 'number' ? o.count : null
        }))
        .filter((o) => o.optionId)
    }))
    .filter((g) => g.attributeId && g.options.length)
}

// The primary image field differs by endpoint (summary=primaryImageUrl, search=imageUrl).
export function productImage (product) {
  if (!product) return null
  return product.primaryImageUrl || product.imageUrl || null
}

// Prefer a human-friendly slug for routing, falling back to the id.
export function productRouteParam (product) {
  return product ? (product.slug || product.id) : ''
}

export default {
  storefrontApi,
  cartApi,
  wishlistApi,
  checkoutApi,
  currencyApi,
  listingSortOptions,
  searchSortOptions,
  formatPrice,
  normalizeFacets,
  productImage,
  productRouteParam
}

// Followup Emails links (signed tokens, no sign-in): restore an abandoned cart, review the items of an order.
export const followupLinkApi = {
  restoreCart (token) {
    return anonApi.post('/api/storefront/followup/cart-restore', { token }).then(unwrap)
  },
  reviewOrder (token) {
    return anonApi.get('/api/storefront/followup/review', { params: { token } }).then(unwrap)
  },
  // payload: { token, displayName, reviews: [{ productId, rating, title, body }] }
  submitReviews (payload) {
    return anonApi.post('/api/storefront/followup/review', payload).then(unwrap)
  }
}
