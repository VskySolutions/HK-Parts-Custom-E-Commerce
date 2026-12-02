/*
 * Referral module routes (PHP admin "Referral" menu → Programs). The public side is the storefront's
 * /{slug} and /r/{slug} pages (modules/storefront/routes.js).
 */
export default [
  {
    path: 'referral/programs',
    name: 'referral-programs',
    meta: { title: 'Referral Programs', permissions: ['Referrals.Read'] },
    component: () => import('modules/referrals/pages/programs.vue')
  },
  {
    path: 'referral/programs/:id/conversions',
    name: 'referral-conversions',
    meta: { title: 'Referral Conversions', permissions: ['Referrals.Read'] },
    component: () => import('modules/referrals/pages/conversions.vue')
  }
]
