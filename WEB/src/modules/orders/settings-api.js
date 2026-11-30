/*
 * Order Settings, Country Settings and Order Attributes admin API (PHP parity: Settings → Orders,
 * Settings → Country, Orders → Order Attributes).
 *
 *   GET/PUT /api/admin/order-settings             -> OrderSettingsDto
 *   GET/PUT /api/admin/country-settings           -> { billingDisallowed: [], shippingDisallowed: [] }
 *   GET     /api/admin/order-attributes           -> OrderAttributeDto[]
 *   POST    /api/admin/order-attributes           PUT/DELETE /api/admin/order-attributes/:id
 *   POST    /api/admin/order-attributes/:id/choices
 *   PUT/DELETE /api/admin/order-attributes/:id/choices/:choiceId
 *   PUT     /api/admin/order-attributes/:id/choices/order   (body: [choiceId, ...])
 */
import { api, unwrap } from 'services/api'

export const orderSettingsApi = {
  get () { return api.get('/api/admin/order-settings').then(unwrap) },
  update (payload) { return api.put('/api/admin/order-settings', payload).then(unwrap) }
}

export const countrySettingsApi = {
  get () { return api.get('/api/admin/country-settings').then(unwrap) },
  update (payload) { return api.put('/api/admin/country-settings', payload).then(unwrap) }
}

export const orderAttributesApi = {
  list () { return api.get('/api/admin/order-attributes').then(unwrap) },
  get (id) { return api.get(`/api/admin/order-attributes/${id}`).then(unwrap) },
  create (payload) { return api.post('/api/admin/order-attributes', payload).then(unwrap) },
  update (id, payload) { return api.put(`/api/admin/order-attributes/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`/api/admin/order-attributes/${id}`).then(unwrap) },
  addChoice (id, value) { return api.post(`/api/admin/order-attributes/${id}/choices`, { value }).then(unwrap) },
  updateChoice (id, choiceId, value) { return api.put(`/api/admin/order-attributes/${id}/choices/${choiceId}`, { value }).then(unwrap) },
  removeChoice (id, choiceId) { return api.delete(`/api/admin/order-attributes/${id}/choices/${choiceId}`).then(unwrap) },
  reorderChoices (id, choiceIds) { return api.put(`/api/admin/order-attributes/${id}/choices/order`, choiceIds).then(unwrap) }
}

// Same names as the PHP admin's type dropdown.
export const orderAttributeTypeOptions = [
  { label: 'Dropdown', value: 'Dropdown' },
  { label: 'Text Field', value: 'TextField' },
  { label: 'Text Area', value: 'TextArea' }
]

export const orderAttributeTypeLabel = (t) => orderAttributeTypeOptions.find((o) => o.value === t)?.label || t
