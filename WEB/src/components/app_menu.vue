
<template>
  <q-list padding class="app-menu q-mt-sm">
    <template
      v-for="(section, si) in visibleSections"
      :key="section.header || section.items[0]?.to || si"
    >
      <!-- Standalone navigation items -->
      <template v-if="!section.header">
        <q-item
          v-for="(item) in section.items"
          :key="item.to"
          v-ripple
          clickable
          :to="item.to"
          exact
        >
          <q-item-section avatar>
            <q-icon :name="item.icon" />
          </q-item-section>

          <q-item-section class="text-uppercase">
            {{ item.label }}
          </q-item-section>

          <!-- Collapse all control on Dashboard -->
          <q-item-section
            v-if="item.to === '/dashboard'"
            side
          >
            <q-btn
              flat
              dense
              round
              size="sm"
              color="grey-6"
              :icon="allCollapsed ? 'o_unfold_more' : 'o_unfold_less'"
              :aria-label="allCollapsed ? 'Expand all menu groups' : 'Collapse all menu groups'"
              @click.stop.prevent="toggleAll"
            >
              <q-tooltip anchor="center right" self="center left">
                {{ allCollapsed ? 'Expand all groups' : 'Collapse all groups' }}
              </q-tooltip>
            </q-btn>
          </q-item-section>
        </q-item>
      </template>

      <!-- Expandable navigation groups -->
      <template v-else>
        <q-expansion-item
          :model-value="isOpen(section.header)"
          :label="section.header"
          dense
          dense-toggle
          :duration="180"
          header-class="app-menu__header text-uppercase text-caption text-weight-medium"
          expand-icon-class="app-menu__chevron"
          :content-inset-level="0"
          @update:model-value="val => setOpen(section.header, val)"
        >
        <template #header>
          <q-item-section avatar>
            <q-icon :name="section.icon || 'o_folder'" />
          </q-item-section>

          <q-item-section>
            {{ section.header }}
          </q-item-section>
        </template>

          <div class="app-menu__children">
            <q-item
            v-for="item in section.items"
            :key="item.to"
            v-ripple
            clickable
            :to="item.to"
            exact
          >
            <q-item-section avatar>
              <q-icon :name="item.icon" />
            </q-item-section>

            <q-item-section>
              {{ item.label }}
            </q-item-section>
          </q-item>
          </div>
        </q-expansion-item>
      </template>

      <q-separator
        v-if="si < visibleSections.length - 1"
        class="q-my-sm"
      />
    </template>
  </q-list>
</template>

<script setup>
/*
 * AppMenu (WO-94 Step 9; standardized grouping): declarative navigation grouped into
 * priority-ordered categories. Each item may carry a `permissions` array (null = everyone);
 * a section or item may carry a `roles` array to gate by role. Platform-infrastructure lives
 * in a SuperAdmin-only "Platform" section; the store-operations sections are shared by
 * SuperAdmin and the store admin (TenantAdmin). Sections whose items all filter out are dropped.
 *
 * Each headed group is COLLAPSIBLE (q-expansion-item); the open/closed state is persisted per
 * header to LocalStorage so it survives navigation and reloads. The header-less first group
 * (Dashboard) is always visible.
 */
import { computed, reactive, onMounted } from 'vue'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { useAuthStore } from 'stores/auth'
import { STORAGE_KEYS, getItem, setItem } from 'services/storage'
import { useLayoutMenuStore } from 'modules/layout/menu'
import { useStoreMode } from 'composables/useStoreMode'

const { hasAny } = usePermissions()
const auth = useAuthStore()
const userRoles = computed(() => (Array.isArray(auth.roles) ? auth.roles : []))

const sections = [
  {
    header: null,
    items: [
      { label: 'Dashboard', icon: 'o_dashboard', to: '/dashboard', permissions: null },
      // Gift Certificates merged into Promotions (tab), 2026-12-11.
    ]
  },
  {
    // PHP admin "Layout" menu. Component items (Media, Features, Testimonials …) are spliced in
    // between CTAs and Widgets from the active components — see layoutItems().
    header: 'Layout',
    dynamic: 'layout',
    icon: 'o_dashboard_customize',
    items: [
      { label: 'Blocks', icon: 'o_grid_view', to: '/layout/blocks', permissions: [Permissions.CmsRead] },
      { label: 'Marketing Panels', icon: 'o_crop_free', to: '/layout/marketing-panels', permissions: [Permissions.CmsRead] },
      { label: 'CTAS', icon: 'o_mouse', to: '/layout/ctas', permissions: [Permissions.CmsRead] },
      { label: 'Featured Category', icon: 'o_star', to: '/cms/featured', permissions: [Permissions.CmsRead] },
      { label: 'Widgets', icon: 'o_speed', to: '/layout/widgets', permissions: [Permissions.CmsRead] },
      { label: 'Overlay Manager', icon: 'o_web_asset', to: '/layout/overlays', permissions: [Permissions.CmsRead] },
      { label: 'Manage Components', icon: 'o_build', to: '/layout/components', permissions: [Permissions.CmsWrite] }
    ]
  },
  {
    header: 'Catalog',
    icon: 'o_inventory_2',
    items: [
      { label: 'Categories', icon: 'o_account_tree', to: '/catalog/categories', permissions: [Permissions.CatalogRead] },
      { label: 'Products', icon: 'o_inventory_2', to: '/catalog/products', permissions: [Permissions.CatalogRead] },
      { label: 'Barcode Inventory Scanner', icon: 'o_qr_code_scanner', to: '/inventory-scanner', permissions: [Permissions.CatalogRead] },
      { label: 'Brands', icon: 'o_factory', to: '/catalog/manufacturers', permissions: [Permissions.CatalogRead] },
      { label: 'Reviews', icon: 'o_reviews', to: '/catalog/reviews', permissions: [Permissions.CatalogRead] },
      { label: 'Attributes', icon: 'o_tune', to: '/catalog/attributes', permissions: [Permissions.CatalogRead] },
      { label: 'Custom fields', icon: 'o_text_fields', to: '/catalog/custom-fields', permissions: [Permissions.CatalogRead] },
      // Price Rules hidden (2026-12-11, user request); module kept in modules/price-rules.
      // { label: 'Price Rules', icon: 'o_sell', to: '/catalog/price-rules', permissions: [Permissions.CatalogRead] },
      // eBay Listings / eBay Settings hidden (2026-12-11, user request); module kept in modules/ebay.
      // { label: 'eBay Listings', icon: 'o_storefront', to: '/catalog/ebay-listings', permissions: [Permissions.EbayRead] },
      // { label: 'eBay Settings', icon: 'o_settings_input_component', to: '/settings/ebay', permissions: [Permissions.EbayRead] },
      { label: 'Promotions', icon: 'o_local_offer', to: '/promotions', permissions: [Permissions.CatalogRead, Permissions.GiftCertificatesManage] },
      { label: 'Loyalty Points', icon: 'o_loyalty', to: '/loyalty', permissions: [Permissions.CatalogRead] }
    ]
  },
    {
    header: null,
    items: [
      { label: 'Orders', icon: 'o_receipt_long', to: '/orders', permissions: [Permissions.OrdersRead] },
    ]
  },
    {
    header: 'Customers',
    icon: 'o_groups',
    items: [
      { label: 'Active Customers', icon: 'o_people', to: '/customers', permissions: [Permissions.UsersRead] },
      { label: 'Guest Customers', icon: 'o_person_outline', to: '/guest-customers', permissions: [Permissions.UsersRead] },
      { label: 'Blacklisted Customers', icon: 'o_block', to: '/customer-blacklist', permissions: [Permissions.UsersRead] },
      { label: 'Customer Groups', icon: 'o_sell', to: '/customer-groups', permissions: [Permissions.UsersRead] },
      { label: 'Tax Exemptions', icon: 'o_verified', to: '/tax-exemption-requests', permissions: [Permissions.UsersRead] },
      { label: 'Contact Us Enquiries', icon: 'o_verified', to: '/contact-us-enquiries', permissions: [Permissions.UsersRead] }
    ]
  },
    {
    header: 'Emails',
    icon: 'o_mail',
    items: [
      { label: 'Email Templates', icon: 'o_mail', to: '/email-templates', permissions: [Permissions.EmailTemplatesRead] },
      { label: 'Followup Emails', icon: 'o_schedule_send', to: '/followup-emails', permissions: [Permissions.EmailTemplatesRead] },
      { label: 'Email Log', icon: 'o_history', to: '/email-log', permissions: [Permissions.EmailLogRead] }
    ]
  },
  {
    // PHP admin "Referral" menu (edreamz/referral).
    header: 'Referral',
    icon: 'o_rocket_launch',
    items: [
      { label: 'Programs', icon: 'o_rocket_launch', to: '/referral/programs', permissions: [Permissions.ReferralsRead] }
    ]
  },
  {
    // PHP admin "Tools" menu.
    header: 'Tools',
    icon: 'o_build',
    items: [
      { label: 'Data Pump', icon: 'o_local_fire_department', to: '/tools/data-pump', permissions: [Permissions.CatalogRead] },
      { label: 'Manage Cache', icon: 'o_bolt', to: '/tools/cache', permissions: [Permissions.SettingsRead] },
      { label: 'System Information', icon: 'o_info', to: '/tools/system-info', permissions: [Permissions.SettingsRead] },
      { label: 'Spam Filter', icon: 'o_gpp_maybe', to: '/tools/spam-filter', permissions: [Permissions.SettingsRead] }
    ]
  },
  {
    header: 'Store Management',
    icon: 'o_store',
    items: [
      // Single-store mode (default, PHP parity) shows it as "Store Information"; see storeItemLabel().
      { label: 'Stores', icon: 'o_store', to: '/stores', permissions: [Permissions.StoresRead], storeMode: true },
      { label: 'Inventory', icon: 'o_warehouse', to: '/catalog/inventory', permissions: [Permissions.CatalogRead] },
      { label: 'Shipping', icon: 'o_local_shipping', to: '/shipping', permissions: [Permissions.StoresRead] },
      { label: 'FFL Dealers', icon: 'o_verified_user', to: '/shipping/ffl-dealers', permissions: [Permissions.StoresRead] },
      { label: 'Tax', icon: 'o_receipt', to: '/tax', permissions: [Permissions.SettingsRead] },
      // { label: 'Orders', icon: 'o_receipt_long', to: '/orders', permissions: [Permissions.OrdersRead] },
      { label: 'Returns', icon: 'o_assignment_return', to: '/returns', permissions: [Permissions.OrdersRead] },
      { label: 'Inquiries', icon: 'o_contact_support', to: '/inquiries', permissions: [Permissions.InquiriesRead] },
      { label: 'Subscriptions', icon: 'o_autorenew', to: '/subscriptions', permissions: [Permissions.OrdersRead] },
    ]
  },
  {
    header: 'CMS',
    icon: 'o_web',
    items: [
      { label: 'Pages', icon: 'o_description', to: '/cms/pages', permissions: [Permissions.CmsRead] },
      { label: 'Page Groups', icon: 'o_folder', to: '/cms/page-groups', permissions: [Permissions.CmsRead] },
      { label: 'Blog', icon: 'o_article', to: '/cms/blog', permissions: [Permissions.CmsRead] },
      // { label: 'Banners', icon: 'o_view_carousel', to: '/cms/banners', permissions: [Permissions.CmsRead] },
      { label: 'Home Sections', icon: 'o_dashboard_customize', to: '/cms/home-sections', permissions: [Permissions.CmsRead] },
      { label: 'Collections', icon: 'o_collections_bookmark', to: '/cms/collections', permissions: [Permissions.CmsRead] },
      // { label: 'Featured', icon: 'o_star', to: '/cms/featured', permissions: [Permissions.CmsRead] },
      { label: 'Category Config', icon: 'o_category', to: '/cms/category-config', permissions: [Permissions.CmsRead] },
      { label: 'Search Content', icon: 'o_search', to: '/cms/search-content', permissions: [Permissions.CmsRead] },
      { label: 'Product Q&A', icon: 'o_forum', to: '/cms/product-qa', permissions: [Permissions.CmsRead] },
      { label: 'Newsletter', icon: 'o_email', to: '/cms/newsletter', permissions: [Permissions.CmsRead] },
      { label: 'SEO', icon: 'o_travel_explore', to: '/cms/seo', permissions: [Permissions.CmsRead] },
      { label: 'URL Redirects', icon: 'o_alt_route', to: '/cms/seo/redirects', permissions: [Permissions.CmsRead] }
    ]
  },
  {
    header: 'Access Management',
    icon: 'o_admin_panel_settings',
    items: [

      { label: 'Users', icon: 'o_group', to: '/users', permissions: [Permissions.UsersRead] },
      { label: 'Roles', icon: 'o_admin_panel_settings', to: '/roles', permissions: [Permissions.RolesRead] }
    ]
  },
  {
    header: 'Reports & Logs',
    icon: 'o_analytics',
    items: [
      { label: 'Analytics', icon: 'o_insights', to: '/analytics', permissions: [Permissions.DashboardRead] },
      { label: 'Reports', icon: 'o_bar_chart', to: '/operational-reports', permissions: [Permissions.DashboardRead] },
      { label: 'Logs', icon: 'o_bug_report', to: '/logs', permissions: [Permissions.LogsRead] },
      { label: 'Audit Trail', icon: 'o_fact_check', to: '/audit-trail', permissions: [Permissions.AuditTrailRead] }
    ]
  },
  {
    roles: ['SuperAdmin'],
    header: 'Store Setup',
    icon: 'o_settings',
    items: [
      { label: 'Branding', icon: 'o_palette', to: '/branding', permissions: [Permissions.BrandingRead] },
      { label: 'Integrations', icon: 'o_extension', to: '/integrations', permissions: [Permissions.CredentialsRead] },
      { label: 'Currencies', icon: 'o_payments', to: '/currencies', permissions: [Permissions.CurrenciesRead] },
      { label: 'Commerce Mode', icon: 'o_storefront', to: '/settings/commerce', permissions: [Permissions.SettingsRead] },
      { label: 'Checkout Settings', icon: 'o_shopping_cart_checkout', to: '/settings/checkout', permissions: [Permissions.SettingsRead] },
      { label: 'Global Settings', icon: 'o_public', to: '/settings/global', permissions: [Permissions.SettingsRead] },
      { label: 'System Settings', icon: 'o_settings_suggest', to: '/settings/system', permissions: [Permissions.SettingsRead] },
      { label: 'Security', icon: 'o_shield', to: '/settings/security', permissions: [Permissions.SettingsRead] },
      { label: 'Country Settings', icon: 'o_public', to: '/orders/country-settings', permissions: [Permissions.OrdersRead] },
      { label: 'Orders Config', icon: 'o_tune', to: '/orders/settings', permissions: [Permissions.OrdersRead] },
      { label: 'Order Attributes', icon: 'o_playlist_add_check', to: '/orders/attributes', permissions: [Permissions.OrdersRead] },
      { label: 'Admin Alerts', icon: 'o_notification_important', to: '/alerts', permissions: [Permissions.AlertsRead] },
      { label: 'Catalog Config', icon: 'o_menu_book', to: '/settings/catalog', permissions: [Permissions.SettingsRead] },
      { label: 'Update Inventory', icon: 'o_qr_code_scanner', to: '/inventory-scanner', permissions: [Permissions.CatalogRead] },
      { label: 'Customer Attributes', icon: 'o_badge', to: '/customer-attributes', permissions: [Permissions.UsersRead] }
    ]
  },
  // {
  //   header: 'General',
  //   items: [
  //     { label: 'Widgets', icon: 'o_widgets', to: '/widgets', permissions: null }
  //   ]
  // }
]

function hasRole (list) {
  return !Array.isArray(list) || list.length === 0 || list.some((r) => userRoles.value.includes(r))
}

function isVisible (item) {
  return (!item.permissions || hasAny(item.permissions)) && hasRole(item.roles)
}

// The Stores entry is the single store's "Store Information" page unless multi-store mode is on.
const { singleStore } = useStoreMode()
function storeItemLabel (item) {
  return item.storeMode && singleStore.value ? { ...item, label: 'Store Information', icon: 'o_storefront' } : item
}

// Layout group: the static items with the active components inserted before Widgets.
const layoutMenu = useLayoutMenuStore()
function layoutItems (items) {
  const components = layoutMenu.items.map((c) => ({
    label: c.name,
    icon: c.menuIcon || 'o_widgets',
    to: `/layout/c/${c.alias}`,
    permissions: [Permissions.CmsRead]
  }))
  const at = items.findIndex((i) => i.to === '/layout/widgets')
  return [...items.slice(0, at), ...components, ...items.slice(at)]
}
onMounted(() => { if (hasAny([Permissions.CmsRead])) layoutMenu.load() })

const visibleSections = computed(() =>
  sections
    .filter((section) => hasRole(section.roles))
    .map((section) => (section.dynamic === 'layout' ? { ...section, items: layoutItems(section.items) } : section))
    .map((section) => ({ ...section, items: section.items.map(storeItemLabel) }))
    .map((section) => ({ ...section, items: section.items.filter(isVisible) }))
    .filter((section) => section.items.length > 0)
)

// Persisted collapsed state, keyed by section header ({ [header]: true = collapsed }).
// Default: every group expanded, so the menu behaves as before until the user collapses one.
const storedCollapsed = getItem(STORAGE_KEYS.MENU_COLLAPSED, {})
const collapsed = reactive(
  storedCollapsed && typeof storedCollapsed === 'object' && !Array.isArray(storedCollapsed)
    ? { ...storedCollapsed }
    : {}
)

function persist () {
  setItem(STORAGE_KEYS.MENU_COLLAPSED, { ...collapsed })
}

function isOpen (header) {
  return collapsed[header] !== true
}

function setOpen (header, open) {
  collapsed[header] = !open
  persist()
}

// The collapsible (headed) groups currently visible.
const collapsibleHeaders = computed(() =>
  visibleSections.value.filter((s) => s.header).map((s) => s.header)
)

const allCollapsed = computed(() =>
  collapsibleHeaders.value.length > 0 && collapsibleHeaders.value.every((h) => collapsed[h] === true)
)

function toggleAll () {
  const collapse = !allCollapsed.value
  for (const h of collapsibleHeaders.value) collapsed[h] = collapse
  persist()
}
</script>

<style scoped lang="scss">
// Keep the collapsible group header visually identical to the previous static caption header
// (compact, uppercase, muted) — just now clickable with a chevron.
.app-menu :deep(.app-menu__header) {
  min-height: 34px;
  letter-spacing: 0.4px;
  padding-right: 8px;
}

.app-menu :deep(.app-menu__chevron) {
  color: var(--q-grey-6, #9e9e9e);
}

.app-menu {
  &__children {
    position: relative;
    margin-left: 25px;
    padding-left: 0px;

    &::before {
      content: '';
      position: absolute;
      left: 0;
      top: 0;
      bottom: 12px;
      width: 1px;
      background: #0000001f;
    }
  }

  &__child {
    position: relative;

    &::before {
      content: '';
      position: absolute;
      left: -12px;
      top: 50%;
      width: 12px;
      height: 1px;
      background: var(--q-grey-4);
    }
  }
}
</style>
