/*
 * Tools module API (PHP admin Tools + Settings → Catalog Config): System Information, Manage Cache,
 * Spam Filter, Data Pump and Catalog Config.
 */
import { api, unwrap, qsSerializer } from 'services/api'

export const systemToolsApi = {
  systemInfo () { return api.get('/api/admin/tools/system-info').then(unwrap) },
  cacheGroups () { return api.get('/api/admin/tools/cache').then(unwrap) },
  // group omitted → clear all
  clearCache (group) { return api.post('/api/admin/tools/cache/clear', null, { params: group ? { group } : {} }).then(unwrap) }
}

export const spamFilterApi = {
  settings () { return api.get('/api/admin/spam-filter/settings').then(unwrap) },
  saveSettings (payload) { return api.put('/api/admin/spam-filter/settings', payload).then(unwrap) },
  verifyKey (apiKey) { return api.post('/api/admin/spam-filter/verify-key', { apiKey: apiKey || null }).then(unwrap) },
  log (params = {}) { return api.get('/api/admin/spam-filter/log', { params, paramsSerializer: qsSerializer }).then(unwrap) },
  entry (id) { return api.get(`/api/admin/spam-filter/log/${id}`).then(unwrap) },
  removeEntry (id) { return api.delete(`/api/admin/spam-filter/log/${id}`).then(unwrap) },
  clearLog (olderThanDays = 0) { return api.delete('/api/admin/spam-filter/log', { params: { olderThanDays } }).then(unwrap) }
}

export const spamFormOptions = [
  { label: 'Contact us', value: 'contact-us' },
  { label: 'Account registration', value: 'register' },
  { label: 'Register at checkout', value: 'checkout-register' },
  { label: 'Product reviews', value: 'review' },
  { label: 'Product questions', value: 'question' },
  { label: 'Article comments (Media)', value: 'comment' }
]

function upload (url, fields) {
  const fd = new FormData()
  for (const [k, v] of Object.entries(fields)) if (v !== undefined && v !== null) fd.append(k, v)
  return api.post(url, fd, { headers: { 'Content-Type': 'multipart/form-data' }, timeout: 0 }).then(unwrap)
}

function download (url, params, fallbackName) {
  return api.get(url, { params, responseType: 'blob' }).then((res) => {
    const disposition = res.headers?.['content-disposition'] || ''
    const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
    const name = match ? decodeURIComponent(match[1]) : fallbackName
    const href = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = href
    a.download = name
    document.body.appendChild(a)
    a.click()
    a.remove()
    setTimeout(() => URL.revokeObjectURL(href), 1000)
  })
}

const PUMP = '/api/admin/data-pump'
export const dataPumpApi = {
  batches (params = {}) { return api.get(`${PUMP}/batches`, { params, paramsSerializer: qsSerializer }).then(unwrap) },
  batchErrors (id) { return api.get(`${PUMP}/batches/${id}/errors`).then(unwrap) },
  removeBatch (id) { return api.delete(`${PUMP}/batches/${id}`).then(unwrap) },
  importInventory (file, storeId) { return upload(`${PUMP}/inventory/import`, { file, storeId }) },
  exportInventory (storeId) { return download(`${PUMP}/inventory/export`, storeId ? { storeId } : {}, 'inventory.csv') },
  importGroupPrices (file) { return upload(`${PUMP}/group-prices/import`, { file }) },
  exportGroupPrices (customerGroupId) { return download(`${PUMP}/group-prices/export`, customerGroupId ? { customerGroupId } : {}, 'group-prices.csv') },
  importImages (file, images, removeExisting) { return upload(`${PUMP}/images/import`, { file, images, removeExisting: removeExisting ? 'true' : 'false' }) },
  exportProducts () { return download('/api/admin/products/export', {}, 'products.csv') },
  importProducts (file) { return upload('/api/admin/products/import', { file }) },
  googleShopping () { return api.get(`${PUMP}/google-shopping`).then(unwrap) },
  saveGoogleShopping (payload) { return api.put(`${PUMP}/google-shopping`, payload).then(unwrap) },
  runGoogleShopping () { return api.post(`${PUMP}/google-shopping/run`).then(unwrap) }
}

export const batchTypeLabels = {
  'inventory-import': 'Import Inventory',
  'inventory-export': 'Export Inventory',
  'price-import': 'Import Group Pricing',
  'price-export': 'Export Group Pricing',
  'image-import': 'Import Images',
  'product-export': 'Export Products',
}

export const catalogSettingsApi = {
  get () { return api.get('/api/admin/catalog-settings').then(unwrap) },
  save (payload) { return api.put('/api/admin/catalog-settings', payload).then(unwrap) },
  productList () { return api.get('/api/admin/catalog-settings/product-list').then(unwrap) }
}

export const storeOptionsApi = {
  list () { return api.get('/api/admin/stores', { params: { page: 1, pageSize: 0 } }).then(unwrap) }
}

export const customerGroupOptionsApi = {
  list () { return api.get('/api/admin/customer-groups', { params: { page: 1, pageSize: 0 } }).then(unwrap) }
}

export function formatDateTime (value) {
  if (!value) return ''
  const d = new Date(value.endsWith?.('Z') || /[+-]\d\d:\d\d$/.test(value) ? value : value + 'Z')
  return Number.isNaN(d.getTime()) ? '' : d.toLocaleString(undefined, { day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' })
}

export function itemsOf (result) {
  return Array.isArray(result) ? result : result?.items || []
}
