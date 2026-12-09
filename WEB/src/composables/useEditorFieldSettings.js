/*
 * Field labels, helper text and hide switches for the CMS / Layout editors, set in Settings → System
 * (PHP SettingsSystem::getConfig in pages/add, marketingPanels/add and ctas/add):
 *   {prefix}_{field}_label   replaces the field's label (blank = the editor's own label)
 *   {prefix}_{field}_helper  text shown under the field
 *   {prefix}_hide_{field}    '1' hides the field
 * prefix is 'page', 'panels' or 'ctas'. Loaded fresh on every editor mount so a saved change shows at once;
 * until it loads (or if it fails) every field shows with its own label.
 */
import { ref } from 'vue'
import { api, unwrap } from 'services/api'

export function useEditorFieldSettings (prefix) {
  const values = ref({})

  api.get('/api/admin/layout/editor-field-settings')
    .then(unwrap)
    .then((v) => { values.value = v || {} })
    .catch(() => { values.value = {} })

  const label = (field, fallback) => values.value[`${prefix}_${field}_label`] || fallback
  const helper = (field) => values.value[`${prefix}_${field}_helper`] || ''
  const hidden = (field) => String(values.value[`${prefix}_hide_${field}`] ?? '') === '1'

  return { label, helper, hidden }
}
