/*
 * Storefront module routes (WO-19).
 *
 * Default-exports an ARRAY with ONE parent route: the PUBLIC storefront shell mounted at
 * "/" (its own storefront_layout, not the authenticated app shell). Children are public —
 * no meta.requiresAuth and no meta.permissions.
 *
 * The storefront home is the site landing page and lives at the bare root "/"; every other
 * storefront page keeps its "/shop/*" URL, and the legacy "/shop" root redirects to "/".
 * Link to the landing page by NAME ({ name: 'shop-home' }), never by hardcoding a path.
 *
 * The parent router (router/index.js) should spread this into the TOP-LEVEL `routes` array
 * AHEAD of appShellRoute — both are mounted at "/", so registration order decides which one
 * owns the bare root. It must not go into appShellRoute.children, because it brings its own
 * layout and must not require authentication.
 */
import { getStoredToken } from 'services/storage'

// Route guard for the authenticated customer account area. WO-112 unified auth into
// a single session, so it reads the shared token and redirects to the unified login.
function requireCustomer (to, from, next) {
  if (getStoredToken()) next()
  else next({ path: '/auth/login', query: { redirect: to.fullPath } })
}

export default [
  {
    path: '/',
    component: () => import('layouts/storefront_layout.vue'),
    children: [
      // The landing page: the bare site root, NOT /shop.
      {
        path: '',
        name: 'shop-home',
        meta: { title: 'Shop' },
        component: () => import('modules/storefront/pages/home.vue')
      },
      // Legacy storefront root — bookmarks and old links land on the real one.
      { path: 'shop', redirect: { name: 'shop-home' } },
      // Public FFL dealer finder (FFL-100); the legacy /ffl-search URL lands here too.
      {
        path: 'shop/ffl-search',
        name: 'shop-ffl-search',
        meta: { title: 'FFL Dealers Search' },
        component: () => import('modules/storefront/pages/ffl-search.vue')
      },
      { path: 'ffl-search', redirect: { name: 'shop-ffl-search' } },
      {
        // (.*): migrated slugs contain '/' (hk-parts/ump-parts), so the param may span segments.
        path: 'shop/category/:idOrSlug(.*)',
        name: 'shop-category',
        meta: { title: 'Category' },
        component: () => import('modules/storefront/pages/category.vue')
      },
      {
        path: 'shop/product/:idOrSlug(.*)',
        name: 'shop-product',
        meta: { title: 'Product' },
        component: () => import('modules/storefront/pages/product.vue')
      },
      {
        path: 'shop/search',
        name: 'shop-search',
        meta: { title: 'Search' },
        component: () => import('modules/storefront/pages/search.vue')
      },
      {
        path: 'shop/compare',
        name: 'shop-compare',
        meta: { title: 'Compare' },
        component: () => import('modules/storefront/pages/compare.vue')
      },
      {
        path: 'shop/cart',
        name: 'shop-cart',
        meta: { title: 'Cart' },
        component: () => import('modules/storefront/pages/cart.vue')
      },
      // Followup Emails links (signed tokens): the abandoned-cart email's cart link and the review-request page.
      {
        path: 'shop/cart/restore',
        name: 'shop-cart-restore',
        meta: { title: 'Your cart' },
        component: () => import('modules/storefront/pages/cart-restore.vue')
      },
      {
        path: 'shop/review-order',
        name: 'shop-review-order',
        meta: { title: 'Review your purchase' },
        component: () => import('modules/storefront/pages/review-order.vue')
      },
      {
        path: 'shop/wishlist',
        name: 'shop-wishlist',
        meta: { title: 'Wishlist' },
        component: () => import('modules/storefront/pages/wishlist.vue')
      },
      {
        path: 'shop/checkout',
        name: 'shop-checkout',
        meta: { title: 'Checkout' },
        component: () => import('modules/storefront/pages/checkout.vue')
      },
      // Guest order lookup + read-only order page (guest checkout U-60/U-61). Public: no sign-in.
      {
        path: 'shop/order/lookup',
        name: 'shop-order-lookup',
        meta: { title: 'Find your order' },
        component: () => import('modules/storefront/pages/order-lookup.vue')
      },
      { path: 'order/lookup', redirect: { name: 'shop-order-lookup' } },
      {
        path: 'shop/order/view',
        name: 'shop-guest-order',
        meta: { title: 'Your order' },
        component: () => import('modules/storefront/pages/guest-order.vue')
      },
      // Guest return request from the guest order page (U-63), same form as the account one.
      {
        path: 'shop/order/return',
        name: 'shop-guest-return',
        meta: { title: 'Return items' },
        component: () => import('modules/storefront/pages/guest-return.vue')
      },

      // ---- CMS content pages + blog (public) — WO-54 ----------------------
      {
        path: 'shop/page/:slug',
        name: 'shop-cms-page',
        meta: { title: 'Page' },
        component: () => import('modules/storefront/pages/cms-page.vue')
      },
      {
        path: 'shop/blog',
        name: 'shop-blog',
        meta: { title: 'Blog' },
        component: () => import('modules/storefront/pages/blog-list.vue')
      },
      {
        path: 'shop/blog/:slug',
        name: 'shop-blog-post',
        meta: { title: 'Article' },
        component: () => import('modules/storefront/pages/blog-post.vue')
      },

      // ---- Customer auth (public) — WO-21 / unified login WO-112 ----------
      {
        // The single login lives at /auth/login (WO-112); /shop/login redirects there,
        // preserving any post-login return path.
        path: 'shop/login',
        name: 'shop-login',
        redirect: (to) => ({ path: '/auth/login', query: to.query })
      },
      {
        path: 'shop/register',
        name: 'shop-register',
        meta: { title: 'Create account' },
        component: () => import('modules/storefront/pages/account/register.vue')
      },
      {
        path: 'shop/verify-email',
        name: 'shop-verify-email',
        meta: { title: 'Verify email' },
        component: () => import('modules/storefront/pages/account/verify-email.vue')
      },
      {
        path: 'shop/forgot-password',
        name: 'shop-forgot-password',
        meta: { title: 'Reset password' },
        component: () => import('modules/storefront/pages/account/forgot-password.vue')
      },
      {
        path: 'shop/reset-password',
        name: 'shop-reset-password',
        meta: { title: 'Choose a new password' },
        component: () => import('modules/storefront/pages/account/reset-password.vue')
      },

      // ---- Customer account (authenticated) — WO-21 ----------------------
      {
        path: 'shop/account',
        component: () => import('modules/storefront/pages/account/account.vue'),
        beforeEnter: requireCustomer,
        children: [
          { path: '', redirect: { name: 'shop-account-profile' } },
          {
            path: 'profile',
            name: 'shop-account-profile',
            meta: { title: 'My profile' },
            component: () => import('modules/storefront/pages/account/profile.vue')
          },
          {
            path: 'addresses',
            name: 'shop-account-addresses',
            meta: { title: 'My addresses' },
            component: () => import('modules/storefront/pages/account/addresses.vue')
          },
          {
            path: 'orders',
            name: 'shop-account-orders',
            meta: { title: 'My orders' },
            component: () => import('modules/storefront/pages/account/orders.vue')
          },
          // ---- Returns (RMA) — docs/order-return-requirements.bak.md section 6 ----
          {
            path: 'returns',
            name: 'shop-account-returns',
            meta: { title: 'My returns' },
            component: () => import('modules/storefront/pages/account/returns.vue')
          },
          {
            path: 'returns/new/:orderId',
            name: 'shop-account-return-new',
            meta: { title: 'Return items' },
            component: () => import('modules/storefront/pages/account/return-request.vue')
          },
          {
            path: 'returns/:id',
            name: 'shop-account-return-detail',
            meta: { title: 'Return' },
            component: () => import('modules/storefront/pages/account/return-detail.vue')
          },
          {
            path: 'inquiries',
            name: 'shop-account-inquiries',
            meta: { title: 'My requests' },
            component: () => import('modules/storefront/pages/account/inquiries.vue')
          },
          {
            path: 'tax-exemption',
            name: 'shop-account-tax-exemption',
            meta: { title: 'Tax exemption' },
            component: () => import('modules/storefront/pages/account/tax-exemption.vue')
          },
          {
            path: 'subscriptions',
            name: 'shop-account-subscriptions',
            meta: { title: 'Subscriptions' },
            component: () => import('modules/storefront/pages/account/subscriptions.vue')
          },
          {
            path: 'rewards',
            name: 'shop-account-rewards',
            meta: { title: 'Rewards' },
            component: () => import('modules/storefront/pages/account/rewards.vue')
          },
          {
            path: 'privacy',
            name: 'shop-account-privacy',
            // Data & Privacy hidden (2026-12-11): the page is not shown; old links go to the profile.
            // To restore: put back meta { title: 'Data & Privacy' } + component pages/account/privacy.vue and the tab in account.vue.
            redirect: { name: 'shop-account-profile' }
          }
        ]
      },
      // Media Center (Layout → Components "media"; PHP /media-center, /media-category/{slug}, /media/{slug}).
      {
        path: 'shop/media-center',
        name: 'shop-media-center',
        meta: { title: 'Media Center' },
        component: () => import('modules/storefront/pages/media-center.vue')
      },
      {
        path: 'shop/media-category/:slug',
        name: 'shop-media-category',
        meta: { title: 'Media Center' },
        component: () => import('modules/storefront/pages/media-center.vue')
      },
      {
        path: 'shop/media/:slug',
        name: 'shop-media-detail',
        meta: { title: 'Media' },
        component: () => import('modules/storefront/pages/media-detail.vue')
      },
      // PHP-era URLs still linked from imported content (blocks, CTAs, panels) and old bookmarks.
      { path: 'media-center', redirect: { name: 'shop-media-center' } },
      { path: 'media-category/:slug', redirect: (to) => ({ name: 'shop-media-category', params: { slug: to.params.slug } }) },
      { path: 'media/:slug', redirect: (to) => ({ name: 'shop-media-detail', params: { slug: to.params.slug } }) },
      { path: 'customer/dashboard', redirect: { name: 'shop-account-profile' } },
      // Referral → Programs: /r/{slug}, and /{slug} like the PHP site's links. Any static route (admin
      // /dashboard, /shop/…) outranks the one-segment param, so it only catches otherwise-unknown paths.
      // A slug that is not a program is then resolved like PHP's catch-all (renamed page, CMS page,
      // category, product) before showing a 404 — see pages/referral.vue.
      {
        path: 'r/:slug',
        name: 'shop-referral',
        meta: { title: 'Referral' },
        component: () => import('modules/storefront/pages/referral.vue')
      },
      {
        path: ':referralSlug([A-Za-z0-9][A-Za-z0-9_-]*)',
        name: 'shop-referral-root',
        meta: { title: 'Referral' },
        component: () => import('modules/storefront/pages/referral.vue')
      },
      // Any other unknown URL, including multi-segment PHP paths (/stores/cary, /hk-parts/ump-parts): looked up
      // on the API (URL redirects, then page/category/product/brand slugs) before the 404 message. Every static or
      // custom-regex route outranks this (.*) param, so it only catches paths nothing else matches.
      {
        path: ':legacyPath(.*)',
        name: 'shop-legacy-path',
        meta: { title: 'Page' },
        component: () => import('modules/storefront/pages/legacy-path.vue')
      }
    ]
  }
]
