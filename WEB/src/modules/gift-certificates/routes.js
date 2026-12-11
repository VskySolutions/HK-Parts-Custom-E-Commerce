/*
 * Gift Certificates admin routes. The list is the "Gift Certificates" tab of Promotions (merged 2026-12-11,
 * components/GiftCertificatesPanel.vue); /gift-certificates redirects there so existing links keep working.
 */
export default [
  {
    path: 'gift-certificates',
    name: 'gift-certificates',
    redirect: { name: 'admin-promotions', query: { tab: 'gift-certificates' } }
  },
  {
    // Static segment: must precede the :id route.
    path: 'gift-certificates/new',
    name: 'gift-certificate-new',
    meta: { title: 'Create Gift Certificate', permissions: ['GiftCertificates.Manage'] },
    component: () => import('modules/gift-certificates/pages/new.vue')
  },
  {
    path: 'gift-certificates/:id',
    name: 'gift-certificate-detail',
    meta: { title: 'Gift Certificate', permissions: ['GiftCertificates.Manage'] },
    component: () => import('modules/gift-certificates/pages/detail.vue')
  }
]
