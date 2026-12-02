/*
 * Layout module routes (PHP admin "Layout" menu): Blocks, Marketing Panels, CTAs, component entries
 * (/layout/c/:alias — Media, Features, Testimonials, Product Blocks, Category Banners …), Manage
 * Components, Widgets and the Overlay Manager. Every "new" route precedes its ":id" sibling.
 */
const read = ['Cms.Read']
const write = ['Cms.Write']
// Explicit lazy imports (Vite can't resolve aliased template-literal imports).
const pages = {
  blocks: () => import('modules/layout/pages/blocks.vue'),
  'block-detail': () => import('modules/layout/pages/block-detail.vue'),
  panels: () => import('modules/layout/pages/panels.vue'),
  'panel-detail': () => import('modules/layout/pages/panel-detail.vue'),
  ctas: () => import('modules/layout/pages/ctas.vue'),
  'cta-detail': () => import('modules/layout/pages/cta-detail.vue'),
  widgets: () => import('modules/layout/pages/widgets.vue'),
  'widget-detail': () => import('modules/layout/pages/widget-detail.vue'),
  components: () => import('modules/layout/pages/components.vue'),
  'component-detail': () => import('modules/layout/pages/component-detail.vue'),
  campaigns: () => import('modules/layout/pages/campaigns.vue'),
  'campaign-detail': () => import('modules/layout/pages/campaign-detail.vue'),
  'overlay-detail': () => import('modules/layout/pages/overlay-detail.vue'),
  'component-entries': () => import('modules/layout/pages/component-entries.vue'),
  'entry-detail': () => import('modules/layout/pages/entry-detail.vue')
}
const page = (file) => pages[file]

function crud (base, name, title, listFile, detailFile) {
  return [
    { path: `layout/${base}`, name: `layout-${name}s`, meta: { title, permissions: read }, component: page(listFile) },
    { path: `layout/${base}/new`, name: `layout-${name}-new`, meta: { title: `New ${title.toLowerCase()}`, permissions: write }, component: page(detailFile) },
    { path: `layout/${base}/:id`, name: `layout-${name}-detail`, meta: { title, permissions: read }, component: page(detailFile) }
  ]
}

export default [
  ...crud('blocks', 'block', 'Blocks', 'blocks', 'block-detail'),
  ...crud('marketing-panels', 'panel', 'Marketing Panels', 'panels', 'panel-detail'),
  ...crud('ctas', 'cta', 'CTAs', 'ctas', 'cta-detail'),
  ...crud('widgets', 'widget', 'Widgets', 'widgets', 'widget-detail'),
  ...crud('components', 'component', 'Manage Components', 'components', 'component-detail'),
  ...crud('overlays', 'campaign', 'Overlay Manager', 'campaigns', 'campaign-detail'),
  {
    path: 'layout/overlays/:campaignId/overlays/new',
    name: 'layout-overlay-new',
    meta: { title: 'New overlay', permissions: write },
    component: page('overlay-detail')
  },
  {
    path: 'layout/overlays/:campaignId/overlays/:id',
    name: 'layout-overlay-detail',
    meta: { title: 'Overlay', permissions: read },
    component: page('overlay-detail')
  },
  {
    path: 'layout/c/:alias',
    name: 'layout-entries',
    meta: { title: 'Layout', permissions: read },
    component: page('component-entries')
  },
  {
    path: 'layout/c/:alias/new',
    name: 'layout-entry-new',
    meta: { title: 'New entry', permissions: write },
    component: page('entry-detail')
  },
  {
    path: 'layout/c/:alias/:id',
    name: 'layout-entry-detail',
    meta: { title: 'Entry', permissions: read },
    component: page('entry-detail')
  }
]
