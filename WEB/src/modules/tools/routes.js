/*
 * Tools module routes (PHP admin Tools menu + Settings → Catalog → Catalog Config). Manage Components lives
 * in the Layout module (/layout/components) and Update Inventory is the barcode scanner (/inventory-scanner).
 */
export default [
  {
    path: 'tools/system-info',
    name: 'tools-system-info',
    meta: { title: 'System Information', permissions: ['Settings.Read'] },
    component: () => import('modules/tools/pages/system-info.vue')
  },
  {
    path: 'tools/spam-filter',
    name: 'tools-spam-filter',
    meta: { title: 'Spam Filter', permissions: ['Settings.Read'] },
    component: () => import('modules/tools/pages/spam-filter.vue')
  },
  {
    path: 'tools/data-pump',
    name: 'tools-data-pump',
    meta: { title: 'Data Pump', permissions: ['Catalog.Read'] },
    component: () => import('modules/tools/pages/data-pump.vue')
  },
  {
    path: 'tools/cache',
    name: 'tools-cache',
    meta: { title: 'Manage Cache', permissions: ['Settings.Read'] },
    component: () => import('modules/tools/pages/cache.vue')
  },
  {
    path: 'settings/catalog',
    name: 'settings-catalog-config',
    meta: { title: 'Catalog Config', permissions: ['Settings.Read'] },
    component: () => import('modules/tools/pages/catalog-config.vue')
  }
]
