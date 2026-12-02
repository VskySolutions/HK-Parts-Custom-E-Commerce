/*
 * Referral → Programs API layer (PHP edreamz/referral, admin /echo/referral-link). Admin endpoints live under
 * /api/admin/referrals; the storefront visit endpoint is used by modules/storefront/pages/referral.vue.
 */
import { api, unwrap, qsSerializer } from 'services/api'

const BASE = '/api/admin/referrals'

export const referralApi = {
  list (params = {}) { return api.get(BASE, { params, paramsSerializer: qsSerializer }).then(unwrap) },
  options () { return api.get(`${BASE}/options`).then(unwrap) },
  get (id) { return api.get(`${BASE}/${id}`).then(unwrap) },
  create (payload) { return api.post(BASE, payload).then(unwrap) },
  update (id, payload) { return api.put(`${BASE}/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`${BASE}/${id}`).then(unwrap) },
  resetStats (id) { return api.post(`${BASE}/${id}/reset-stats`).then(unwrap) },
  conversions (id, params = {}) {
    return api.get(`${BASE}/${id}/conversions`, { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // format: 'csv' | 'xlsx' — returns the file Blob.
  exportConversions (id, params = {}) {
    return api
      .get(`${BASE}/${id}/conversions/export`, { params, paramsSerializer: qsSerializer, responseType: 'blob' })
      .then((r) => r.data)
  }
}

export const linkTypeOptions = [
  { label: 'Tracker', value: 'tracker' },
  { label: 'Coupon Code', value: 'coupon' }
]

export function linkTypeLabel (value) {
  return linkTypeOptions.find((o) => o.value === value)?.label || value
}

// The public URL a program answers on: the storefront origin (this SPA) + /{slug}.
export function referralUrl (slug) {
  if (!slug) return ''
  return `${window.location.origin}/${slug}`
}
