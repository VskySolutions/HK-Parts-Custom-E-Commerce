/* Settings module routes (WO-94 Step 12; commerce mode REQ-INQ-001). */
export default [
  {
    path: 'settings',
    name: 'settings',
    meta: { title: 'Settings', permissions: ['Settings.Read'] },
    component: () => import('modules/settings/pages/index.vue')
  },
  {
    path: 'settings/commerce',
    name: 'settings-commerce-mode',
    meta: { title: 'Commerce Mode', permissions: ['Settings.Read'] },
    component: () => import('modules/settings/pages/commerce-mode.vue')
  },
  {
    // Checkout settings (session, low-stock lock, terms, state notices, blacklist matching).
    path: 'settings/checkout',
    name: 'settings-checkout',
    meta: { title: 'Checkout Settings', permissions: ['Settings.Read'] },
    component: () => import('modules/settings/pages/checkout-settings.vue')
  },
  {
    // System Settings (PHP Settings -> System): admin-defined tabs / groups / fields.
    path: 'settings/system',
    name: 'settings-system',
    meta: { title: 'System Settings', permissions: ['Settings.Read'] },
    component: () => import('modules/settings/pages/system-settings.vue')
  },
  {
    // Global Settings (PHP Settings -> Global): default SEO, contact emails, scripts, GA, image size, robots, social.
    path: 'settings/global',
    name: 'settings-global',
    meta: { title: 'Global Settings', permissions: ['Settings.Read'] },
    props: { scope: 'global' },
    component: () => import('modules/settings/pages/system-settings.vue')
  },
  {
    // Security (PHP /echo/firewall): admin two factor authentication + trusted IPs.
    path: 'settings/security',
    name: 'settings-security',
    meta: { title: 'Security', permissions: ['Settings.Read'] },
    component: () => import('modules/settings/pages/security-settings.vue')
  }
]
