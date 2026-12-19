/*
 * Layout module API layer (PHP admin "Layout" menu): Blocks, Marketing Panels, CTAs, components
 * (Media / Features / Testimonials / Product Blocks / Category Banners …) with their entries and
 * categories, Widgets and the Overlay Manager. Every admin endpoint lives under /api/admin/layout.
 */
import { api, unwrap, qsSerializer } from 'services/api'

const BASE = '/api/admin/layout'

// Simple CRUD + reorder resource factory for the flat Layout lists.
function resource (path) {
  const url = `${BASE}/${path}`
  return {
    list (params = {}) { return api.get(url, { params, paramsSerializer: qsSerializer }).then(unwrap) },
    get (id) { return api.get(`${url}/${id}`).then(unwrap) },
    create (payload) { return api.post(url, payload).then(unwrap) },
    update (id, payload) { return api.put(`${url}/${id}`, payload).then(unwrap) },
    remove (id) { return api.delete(`${url}/${id}`).then(unwrap) },
    // PUT { orderedIds, pageId? } — pageId switches to the per-page order where supported.
    reorder (orderedIds, pageId = null) { return api.put(`${url}/reorder`, { orderedIds, pageId }).then(unwrap) }
  }
}

export const blockApi = resource('blocks')
export const panelApi = resource('marketing-panels')
export const ctaApi = resource('ctas')
export const widgetApi = resource('widgets')
export const campaignApi = resource('overlay-campaigns')

// ---- Components (definitions) ----------------------------------------------
const COMPONENTS = `${BASE}/components`
export const componentApi = {
  list (params = {}) { return api.get(COMPONENTS, { params }).then(unwrap) },
  menu () { return api.get(`${COMPONENTS}/menu`).then(unwrap) },
  fieldCatalog () { return api.get(`${COMPONENTS}/field-catalog`).then(unwrap) },
  // { entry: [{ key, type, label }], category: [...] } — Extra Fields / Extra Category Fields slots
  extraFieldCatalog () { return api.get(`${COMPONENTS}/extra-field-catalog`).then(unwrap) },
  get (id) { return api.get(`${COMPONENTS}/${id}`).then(unwrap) },
  getByAlias (alias) { return api.get(`${COMPONENTS}/by-alias/${encodeURIComponent(alias)}`).then(unwrap) },
  create (payload) { return api.post(COMPONENTS, payload).then(unwrap) },
  update (id, payload) { return api.put(`${COMPONENTS}/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`${COMPONENTS}/${id}`).then(unwrap) },
  reorder (orderedIds) { return api.put(`${COMPONENTS}/reorder`, { orderedIds }).then(unwrap) }
}

export const componentCategoryApi = {
  list (componentId) { return api.get(`${COMPONENTS}/${componentId}/categories`).then(unwrap) },
  create (componentId, payload) { return api.post(`${COMPONENTS}/${componentId}/categories`, payload).then(unwrap) },
  update (componentId, id, payload) { return api.put(`${COMPONENTS}/${componentId}/categories/${id}`, payload).then(unwrap) },
  remove (componentId, id) { return api.delete(`${COMPONENTS}/${componentId}/categories/${id}`).then(unwrap) },
  // PHP category "Relations" (Associations → Category relations): { pageIds, categoryIds, components: [{ componentId, entryIds }] }
  relations (componentId, id) { return api.get(`${COMPONENTS}/${componentId}/categories/${id}/relations`).then(unwrap) },
  saveRelations (componentId, id, payload) { return api.put(`${COMPONENTS}/${componentId}/categories/${id}/relations`, payload).then(unwrap) }
}

export const componentEntryApi = {
  list (componentId, params = {}) {
    return api.get(`${COMPONENTS}/${componentId}/entries`, { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  get (componentId, id) { return api.get(`${COMPONENTS}/${componentId}/entries/${id}`).then(unwrap) },
  create (componentId, payload) { return api.post(`${COMPONENTS}/${componentId}/entries`, payload).then(unwrap) },
  update (componentId, id, payload) { return api.put(`${COMPONENTS}/${componentId}/entries/${id}`, payload).then(unwrap) },
  duplicate (componentId, id) { return api.post(`${COMPONENTS}/${componentId}/entries/${id}/duplicate`).then(unwrap) },
  remove (componentId, id) { return api.delete(`${COMPONENTS}/${componentId}/entries/${id}`).then(unwrap) },
  reorder (componentId, orderedIds, pageId = null) {
    return api.put(`${COMPONENTS}/${componentId}/entries/reorder`, { orderedIds, pageId }).then(unwrap)
  },
  // Category Sort = "Sort entries by category": the entries' order inside one category.
  reorderInCategory (componentId, orderedIds, categoryId) {
    return api.put(`${COMPONENTS}/${componentId}/entries/reorder`, { orderedIds, categoryId }).then(unwrap)
  },
  // PHP listing "Select Action…": action = 'delete' | 'active' | 'inactive'
  bulk (componentId, ids, action) { return api.post(`${COMPONENTS}/${componentId}/entries/bulk`, { ids, action }).then(unwrap) },
  // PHP "Upload Multiple": fileType = 'images' | 'documents'; mediaIds come from uploadMediaFile()
  multiUpload (componentId, fileType, mediaIds, parentEntryId = null) {
    return api.post(`${COMPONENTS}/${componentId}/entries/multi-upload`, { fileType, mediaIds, parentEntryId }).then(unwrap)
  },
  exportFields (componentId) { return api.get(`${COMPONENTS}/${componentId}/export-fields`).then(unwrap) },
  // Downloads the CSV (PHP components/export).
  async exportCsv (componentId, fields, fullUrls) {
    const res = await api.get(`${COMPONENTS}/${componentId}/entries/export.csv`, {
      params: { fields, fullUrls }, paramsSerializer: qsSerializer, responseType: 'blob'
    })
    const name = /filename="?([^";]+)"?/i.exec(res.headers?.['content-disposition'] || '')?.[1] || 'export.csv'
    const url = URL.createObjectURL(res.data)
    const link = document.createElement('a')
    link.href = url
    link.download = name
    link.click()
    URL.revokeObjectURL(url)
  }
}

// ---- Entry comments (PHP components comments / all-comments) ---------------
export const componentCommentApi = {
  list (componentId, params = {}) {
    return api.get(`${COMPONENTS}/${componentId}/comments`, { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  setApproved (componentId, id, isApproved) { return api.put(`${COMPONENTS}/${componentId}/comments/${id}/approval`, { isApproved }).then(unwrap) },
  reply (componentId, id, author, comment) { return api.post(`${COMPONENTS}/${componentId}/comments/${id}/reply`, { author, comment }).then(unwrap) },
  remove (componentId, id) { return api.delete(`${COMPONENTS}/${componentId}/comments/${id}`).then(unwrap) }
}

// ---- Overlays inside a campaign --------------------------------------------
export const overlayApi = {
  list (campaignId) { return api.get(`${BASE}/overlay-campaigns/${campaignId}/overlays`).then(unwrap) },
  get (campaignId, id) { return api.get(`${BASE}/overlay-campaigns/${campaignId}/overlays/${id}`).then(unwrap) },
  create (campaignId, payload) { return api.post(`${BASE}/overlay-campaigns/${campaignId}/overlays`, payload).then(unwrap) },
  update (campaignId, id, payload) { return api.put(`${BASE}/overlay-campaigns/${campaignId}/overlays/${id}`, payload).then(unwrap) },
  resetStats (campaignId, id) { return api.post(`${BASE}/overlay-campaigns/${campaignId}/overlays/${id}/reset-stats`).then(unwrap) },
  remove (campaignId, id) { return api.delete(`${BASE}/overlay-campaigns/${campaignId}/overlays/${id}`).then(unwrap) }
}

// ---- Option lists ------------------------------------------------------------
export const urlTargetOptions = [
  { label: 'Same window', value: '' },
  { label: 'New window (_blank)', value: '_blank' }
]

// PHP marketing_ctas_locations. 'left' shows on the CMS pages the CTA is linked to; 'product_left' shows in
// the left column of category and brand pages.
export const ctaLocationOptions = [
  { label: 'Left column (content pages)', value: 'left' },
  { label: 'Product left column (category & brand pages)', value: 'product_left' },
  { label: 'Homepage top', value: 'homepage_top' },
  { label: 'Homepage bottom', value: 'homepage_bottom' },
  { label: 'Homepage how-it-works', value: 'homepage_how' }
]

// Storefront templates carried over from the PHP theme (components/Widgets); free text is allowed too.
export const widgetTemplateOptions = [
  { label: 'Features section', value: 'features-section' },
  { label: 'Testimonials (full-width fader)', value: 'testimonials-full-fader' },
  { label: 'Latest media', value: 'latest-media' },
  { label: 'Image carousel', value: 'image-carousel' },
  { label: 'Page related products', value: 'page-related-products' }
]

// PHP components.order_by: Sort / Name / Date / Created / Active / Subtitle
export const entryOrderOptions = [
  { label: 'Sort (manual order)', value: 'sort' },
  { label: 'Name', value: 'name' },
  { label: 'Date', value: 'date' },
  { label: 'Created', value: 'created' },
  { label: 'Active date', value: 'active' },
  { label: 'Subtitle', value: 'subtitle' }
]

export const orderDirectionOptions = [
  { label: 'Ascending', value: false },
  { label: 'Descending', value: true }
]

export const yesNoOptions = [
  { label: 'Yes', value: true },
  { label: 'No', value: false }
]

// PHP CoreHelper::getUnitedStatesTimezones (entry hours are entered in this zone).
export const hoursTimezoneOptions = [
  { label: 'Eastern Time', value: 'America/New_York' },
  { label: 'Central Time', value: 'America/Chicago' },
  { label: 'Mountain Time', value: 'America/Denver' },
  { label: 'Mountain Time (no DST)', value: 'America/Phoenix' },
  { label: 'Pacific Time', value: 'America/Los_Angeles' },
  { label: 'Alaska Time', value: 'America/Anchorage' },
  { label: 'Hawaii-Aleutian', value: 'America/Adak' },
  { label: 'Hawaii-Aleutian Time (no DST)', value: 'Pacific/Honolulu' }
]

export const categorySortOptions = [
  { label: 'No category sort', value: 0 },
  { label: 'Sort entries by category', value: 1 },
  { label: 'Sort categories by entry', value: 2 }
]

export const securityLevelOptions = [
  { label: 'None', value: 0 },
  { label: 'All entries', value: 1 },
  { label: 'Images/Files only', value: 2 }
]

export const securityTypeOptions = [
  { label: 'Cookie', value: 'cookie' },
  { label: 'Session', value: 'session' }
]

export const selectTypeOptions = [
  { label: 'Dropdown', value: 'dropdown' },
  { label: 'Checkboxes', value: 'checkboxes' }
]

// Extra-field groups in PHP tab order (Text Fields, WYSIWYGs, Yes/No Selects, Custom Selects, Upload Fields, Plain Text Areas).
export const extraFieldGroups = [
  { type: 'text', title: 'Text fields', add: 'Add text field' },
  { type: 'wysiwyg', title: 'WYSIWYGs', add: 'Add WYSIWYG' },
  { type: 'yesno', title: 'Yes/No selects', add: 'Add Yes/No' },
  { type: 'select', title: 'Custom selects', add: 'Add select' },
  { type: 'upload', title: 'Upload fields', add: 'Add upload' },
  { type: 'textarea', title: 'Plain text areas', add: 'Add text area' }
]

export const weekDays = ['sunday', 'monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday']

// PHP select options "VALUE, LABEL | VALUE, LABEL" → [{ label, value }]
export function parseSelectOptions (text) {
  return String(text || '').split('|').map((o) => o.trim()).filter(Boolean).map((o) => {
    const i = o.indexOf(',')
    return i < 0 ? { value: o, label: o } : { value: o.slice(0, i).trim(), label: o.slice(i + 1).trim() }
  }).filter((o) => o.value)
}

// Two-step media upload (prepare → commit), same flow AppFileUpload uses; resolves { mediaId, publicUrl }.
export async function uploadMediaFile (file) {
  const form = new FormData()
  form.append('file', file)
  const draft = await api.post('/api/admin/media/prepare', form).then(unwrap)
  return api.post('/api/admin/media', {
    tempId: draft.tempId, seoFileName: draft.suggestedSeoFileName, altText: null, title: null, caption: null, description: null
  }).then(unwrap)
}

export const widgetOrderOptions = [
  { label: 'Component default', value: '' },
  ...entryOrderOptions,
  { label: 'Random', value: 'random' }
]

export const campaignTypeOptions = [
  { label: 'Newsletter signup', value: 'newsletter' },
  { label: 'Age verification', value: 'age-verify' },
  { label: 'Promotion', value: 'promotion' },
  { label: 'Top banner', value: 'top-banner' },
  { label: 'Custom', value: 'custom' }
]

// PHP components_widget_locations: where a placed widget renders on its page.
export const widgetLocationOptions = [
  { label: 'After content', value: 'after_content' },
  { label: 'Upper body', value: 'upper_body' },
  { label: 'Middle body', value: 'middle_body' },
  { label: 'Lower body', value: 'lower_body' }
]

// PHP resources/views/overlays/{type}/{template}.blade.php — templates available per campaign type.
export const overlayTemplatesByType = {
  newsletter: [
    { label: 'Newsletter corner', value: 'newsletter-corner' },
    { label: 'Newsletter (centered)', value: 'emailz-direct-newsletter' }
  ],
  'age-verify': [
    { label: 'Age verify (over / under buttons)', value: 'age-verify' },
    { label: 'Age check (date of birth)', value: 'age-check' }
  ],
  promotion: [
    { label: 'Promotional ad', value: 'promotional-ad' },
    { label: 'Promotional corner ad', value: 'promotional-corner-ad' },
    { label: 'Exit survey', value: 'promotional-exit-survey' }
  ],
  'top-banner': [{ label: 'Banner', value: 'banner' }],
  custom: [{ label: 'Custom', value: 'custom' }]
}

export const delayTypeOptions = [
  { label: 'No delay', value: 'none' },
  { label: 'Delay by seconds', value: 'seconds' },
  { label: 'Delay by page views', value: 'pages' },
  { label: 'Delay by seconds & page views', value: 'both' },
  { label: 'Trigger: click activated', value: 'trigger' },
  { label: 'Trigger: hover activated', value: 'trigger_hover' },
  { label: 'Scroll position', value: 'scroll' },
  { label: 'After seconds of inactivity', value: 'inactivity' },
  { label: 'Paged sequence (?page=)', value: 'sequence' },
  { label: 'Paged sequence + seconds delay', value: 'sequence_delay' },
  { label: 'Exit intent', value: 'exit' }
]

export const targetingOptions = [
  { label: 'Active globally', value: 1 },
  { label: 'Active by pages', value: 0 },
  { label: 'Active by template flag', value: 2 }
]

export const screensOptions = [
  { label: 'Desktop & mobile', value: 'desktop_mobile' },
  { label: 'Desktop only', value: 'desktop' },
  { label: 'Mobile only', value: 'mobile' }
]

export function optionLabel (options, value) {
  return options.find((o) => o.value === value)?.label || value || ''
}

// Calendar-day helpers shared by the schedule fields (pickers use YYYY-MM-DD).
export function dayOnly (value) {
  return value ? String(value).slice(0, 10) : ''
}

export function formatDay (value) {
  if (!value) return ''
  const d = new Date(value)
  if (Number.isNaN(d.getTime()) || d.getFullYear() <= 1) return ''
  return d.toLocaleDateString(undefined, { day: '2-digit', month: 'short', year: 'numeric' })
}

export function windowText (start, end) {
  const s = formatDay(start)
  const e = formatDay(end)
  if (s && e) return `${s} – ${e}`
  if (s) return `From ${s}`
  if (e) return `Until ${e}`
  return 'Always on'
}

// Normalises PaginatedList / array responses for the list pages.
export function pageItems (result) {
  const items = Array.isArray(result) ? result : result?.items || []
  const total = Array.isArray(result) ? result.length : result?.totalCount ?? items.length
  return { items, total }
}

// ---- Shared lookups (cached per app session) --------------------------------
let pagesPromise = null
export function loadCmsPages (force = false) {
  if (force || !pagesPromise) {
    pagesPromise = api.get('/api/admin/cms-pages', { params: { page: 1, pageSize: 0 } })
      .then(unwrap)
      .then((r) => (Array.isArray(r) ? r : r?.items || []).map((p) => ({ id: p.id, title: p.title, slug: p.slug })))
      .catch((err) => { pagesPromise = null; throw err })
  }
  return pagesPromise
}

let categoryTreePromise = null
/** Catalog category tree as returned by /api/admin/categories/tree (nodes with id, name, children). Cached. */
export function loadCatalogCategoryTree () {
  if (!categoryTreePromise) {
    categoryTreePromise = api.get('/api/admin/categories/tree')
      .then(unwrap)
      .then((tree) => (Array.isArray(tree) ? tree : tree?.items || []))
      .catch((err) => { categoryTreePromise = null; throw err })
  }
  return categoryTreePromise
}

/** The same tree flattened, each item labelled with its path ("Parent › Child"). */
export function loadCatalogCategories () {
  return loadCatalogCategoryTree().then((tree) => {
    const out = []
    const walk = (nodes, path) => (nodes || []).forEach((n) => {
      const label = path ? `${path} › ${n.name}` : n.name
      out.push({ id: n.id, name: n.name, label })
      walk(n.children, label)
    })
    walk(tree, '')
    return out
  })
}
