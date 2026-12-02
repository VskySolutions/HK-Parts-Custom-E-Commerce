/*
 * Customer Attributes API (PHP parity: Settings → Customers → Attributes): the attribute list with its
 * dropdown choices, and each customer's values.
 */
import { api, unwrap } from 'services/api'

const BASE = '/api/admin/customer-attributes'

export const customerAttributesApi = {
  list () { return api.get(BASE).then(unwrap) },
  get (id) { return api.get(`${BASE}/${id}`).then(unwrap) },
  create (payload) { return api.post(BASE, payload).then(unwrap) },
  update (id, payload) { return api.put(`${BASE}/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`${BASE}/${id}`).then(unwrap) },
  addChoice (id, value) { return api.post(`${BASE}/${id}/choices`, { value }).then(unwrap) },
  updateChoice (id, choiceId, value) { return api.put(`${BASE}/${id}/choices/${choiceId}`, { value }).then(unwrap) },
  removeChoice (id, choiceId) { return api.delete(`${BASE}/${id}/choices/${choiceId}`).then(unwrap) },
  reorderChoices (id, choiceIds) { return api.put(`${BASE}/${id}/choices/order`, choiceIds).then(unwrap) },
  // A customer's values: [{ customerAttributeId, name, code, type, isRequired, isActive, choices, value }]
  values (customerId) { return api.get(`/api/admin/customers/${customerId}/attributes`).then(unwrap) },
  // answers: [{ customerAttributeId, value }]
  saveValues (customerId, answers) { return api.put(`/api/admin/customers/${customerId}/attributes`, answers).then(unwrap) }
}

// Same names as the PHP admin's type dropdown.
export const customerAttributeTypeOptions = [
  { label: 'Dropdown', value: 'Dropdown' },
  { label: 'Text Field', value: 'TextField' },
  { label: 'Text Area', value: 'TextArea' },
  { label: 'WYSIWYG', value: 'Wysiwyg' }
]

export const customerAttributeTypeLabel = (t) => customerAttributeTypeOptions.find((o) => o.value === t)?.label || t
