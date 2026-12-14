/*
 * System Settings API (PHP Settings -> System). `storeId` omitted = the "all stores" defaults.
 *
 *   GET    /api/admin/system-settings?storeId=          -> SystemSettingDto[]
 *   PUT    /api/admin/system-settings/values?storeId=   { values: { code: value } } -> SystemSettingDto[]
 *   DELETE /api/admin/system-settings/values/:code?storeId= -> SystemSettingDto[]  (drop a store override)
 *   POST   /api/admin/system-settings                   definition -> SystemSettingDto   (SuperAdmin)
 *   PUT    /api/admin/system-settings/:id               definition -> SystemSettingDto   (SuperAdmin)
 *   DELETE /api/admin/system-settings/:id                                                (SuperAdmin)
 *   POST   /api/admin/system-settings/copy-to-store/:storeId -> { added }               (SuperAdmin)
 *
 * Global Settings (PHP Settings -> Global) has the same endpoints under /api/admin/global-settings (no copy-to-store).
 * Its rows may be `restricted` (read-only unless SuperAdmin) or `linkedTo` another page (social links, robots.txt).
 */
import { api, unwrap } from 'services/api'

const scope = (storeId) => (storeId ? { params: { storeId } } : {})

// Settings → System (PHP settings_system) and Settings → Global (PHP settings_global) share one engine and API shape.
export function createSettingsApi (BASE) {
  return {
    list (storeId) {
      return api.get(BASE, scope(storeId)).then(unwrap)
    },
    saveValues (storeId, values) {
      return api.put(`${BASE}/values`, { values }, scope(storeId)).then(unwrap)
    },
    resetValue (storeId, code) {
      return api.delete(`${BASE}/values/${encodeURIComponent(code)}`, { params: { storeId } }).then(unwrap)
    },
    create (payload) {
      return api.post(BASE, payload).then(unwrap)
    },
    update (id, payload) {
      return api.put(`${BASE}/${id}`, payload).then(unwrap)
    },
    remove (id) {
      return api.delete(`${BASE}/${id}`).then(unwrap)
    },
    copyToStore (storeId) {
      return api.post(`${BASE}/copy-to-store/${storeId}`).then(unwrap)
    }
  }
}

export const systemSettingsApi = createSettingsApi('/api/admin/system-settings')
export const globalSettingsApi = createSettingsApi('/api/admin/global-settings')

export const systemSettingTypeOptions = [
  { label: 'Text Field', value: 'field' },
  { label: 'Text Area', value: 'area' },
  { label: 'Dropdown', value: 'select' }
]

export const systemSettingSizeOptions = [
  { label: 'Half', value: 'half' },
  { label: 'Full', value: 'full' }
]

// PHP group colours; '' = black. `color` is the Quasar palette name used for the group header.
export const systemSettingGroupColors = [
  { label: 'Black', value: '', color: 'grey-9' },
  { label: 'Green', value: 'green', color: 'green-7' },
  { label: 'Blue', value: 'blue', color: 'blue-7' },
  { label: 'Red', value: 'red', color: 'red-7' },
  { label: 'Orange', value: 'orange', color: 'orange-8' },
  { label: 'Purple', value: 'purple', color: 'purple-7' }
]

export default systemSettingsApi
