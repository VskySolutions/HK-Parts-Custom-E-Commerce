/* Stores module routes (WO-94 Step 12). /stores = Store Information (single store) or the Stores list (multi-store). */
export default [
  {
    path: 'stores',
    name: 'stores',
    meta: { title: 'Store Information', permissions: ['Stores.Read'] },
    component: () => import('modules/stores/pages/home.vue')
  },
  {
    // The primary store's Store Information page (and the multi-store switch), also in multi-store mode.
    path: 'stores/information',
    name: 'store-information',
    meta: { title: 'Store Information', permissions: ['Stores.Read'] },
    component: () => import('modules/stores/pages/store-information.vue')
  },
  {
    // Create: the same detail page in "create mode" (must precede the :id route).
    path: 'stores/new',
    name: 'store-new',
    meta: { title: 'New store', permissions: ['Stores.Write'] },
    component: () => import('modules/stores/pages/store-detail.vue')
  },
  {
    path: 'stores/:id',
    name: 'store-detail',
    meta: { title: 'Store', permissions: ['Stores.Read'] },
    component: () => import('modules/stores/pages/store-detail.vue')
  }
]
