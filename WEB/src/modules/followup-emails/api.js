/*
 * Followup Emails (PHP Marketing → Followup Emails): automatic abandoned-cart, after-order and review-request emails.
 *
 *   GET    /api/admin/followup-rules            -> FollowupRuleDto[]
 *   GET    /api/admin/followup-rules/options    -> { templates, discounts }
 *   GET    /api/admin/followup-rules/logs       -> PaginatedList<FollowupLogDto>
 *   POST   /api/admin/followup-rules            -> FollowupRuleDto
 *   PUT    /api/admin/followup-rules/{id}       -> FollowupRuleDto
 *   DELETE /api/admin/followup-rules/{id}
 *   POST   /api/admin/followup-rules/{id}/test  { email }
 *   POST   /api/admin/followup-rules/run        -> { rules, sent }
 */
import { api, unwrap, qsSerializer } from 'services/api'

const BASE = '/api/admin/followup-rules'

export const followupApi = {
  list () { return api.get(BASE).then(unwrap) },
  options () { return api.get(`${BASE}/options`).then(unwrap) },
  logs (params = {}) { return api.get(`${BASE}/logs`, { params, paramsSerializer: qsSerializer }).then(unwrap) },
  create (payload) { return api.post(BASE, payload).then(unwrap) },
  update (id, payload) { return api.put(`${BASE}/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`${BASE}/${id}`).then(unwrap) },
  test (id, email) { return api.post(`${BASE}/${id}/test`, { email }).then(unwrap) },
  run () { return api.post(`${BASE}/run`).then(unwrap) }
}

export const ruleTypeOptions = [
  { label: 'Abandoned Cart', value: 'AbandonedCart' },
  { label: 'Order Followup', value: 'OrderFollowup' },
  { label: 'Review Request', value: 'Review' }
]

export function ruleTypeLabel (value) {
  return ruleTypeOptions.find((o) => o.value === value)?.label || value
}

/** "1d 4h 30m" from the rule's send delay. */
export function delayLabel (rule) {
  const parts = []
  if (rule.sendDays) parts.push(`${rule.sendDays}d`)
  if (rule.sendHours) parts.push(`${rule.sendHours}h`)
  if (rule.sendMinutes) parts.push(`${rule.sendMinutes}m`)
  return parts.join(' ') || '0m'
}

export default followupApi
