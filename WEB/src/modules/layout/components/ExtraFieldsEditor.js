/*
 * Extra-field slot settings editor (PHP Manage Components → Extra Fields, and CMS → Pages → Page attributes).
 * Slots are grouped as in PHP (Text Fields, WYSIWYGs, Yes/No Selects, Custom Selects, Upload Fields, Plain Text
 * Areas). Each group shows its switched-on slots plus the first one; "Add …" reveals the next.
 * groups: [{ type, title, add, rows: [{ item, key, defaultLabel, type }] }] — see buildExtraGroups().
 */
import { ref, h, defineComponent, resolveComponent } from 'vue'
import { QBtn, QSeparator } from 'quasar'
import { yesNoOptions, selectTypeOptions, extraFieldGroups } from 'modules/layout/api'

// Stored slot settings merged over the full catalog (one row per slot, in catalog order).
export function catalogExtras (list, stored = []) {
  return list.map((c) => {
    const s = stored.find((f) => f.key === c.key)
    return {
      key: c.key, type: c.type, enabled: !!s?.enabled, label: s?.label || c.label, help: s?.help || '',
      selectType: s?.selectType || 'dropdown', options: s?.options || '', showHeading: !!s?.showHeading
    }
  })
}

// API payload for a slot list.
export const extraPayload = (list) => (list || []).map((x) => ({
  key: x.key, enabled: !!x.enabled, label: x.label || null, help: x.help || null,
  selectType: x.type === 'select' ? x.selectType : null, options: x.type === 'select' ? (x.options || null) : null,
  showHeading: !!x.showHeading
}))

// Groups for the editor from a slot list (no base columns).
export function buildExtraGroups (extras, slotCatalog) {
  const defaultLabel = (key) => slotCatalog.find((c) => c.key === key)?.label || key
  return extraFieldGroups.map((g) => ({
    ...g,
    rows: extras.filter((x) => x.type === g.type).map((x) => ({ item: x, key: x.key, defaultLabel: defaultLabel(x.key), type: g.type }))
  })).filter((g) => g.rows.length)
}

export default defineComponent({
  name: 'ExtraFieldsEditor',
  props: { groups: { type: Array, required: true }, canWrite: Boolean },
  setup (props) {
    const revealed = ref({})
    return () => {
      const AppSelect = resolveComponent('AppSelect')
      const AppTextField = resolveComponent('AppTextField')
      const ro = !props.canWrite
      return props.groups.map((g, gi) => {
        const lastOn = g.rows.reduce((n, r, i) => (r.item.enabled ? i : n), -1)
        const visible = Math.min(g.rows.length, Math.max(lastOn + 1, 1, revealed.value[g.type] || 0))
        const rows = g.rows.slice(0, visible)
        return h('div', { class: 'q-mb-lg', key: g.type }, [
          gi > 0 ? h(QSeparator, { class: 'q-mb-md' }) : null,
          h('div', { class: 'text-subtitle2 q-mb-sm' }, g.title),
          ...rows.map((r) => {
            const it = r.item
            const off = ro || !it.enabled
            const cols = [
              h('div', { class: 'col-12 col-sm-6 col-md-2' }, h(AppSelect, {
                modelValue: it.enabled, label: 'Use?', options: yesNoOptions, disable: ro,
                'onUpdate:modelValue': (v) => { it.enabled = v }
              })),
              h('div', { class: 'col-12 col-sm-6 col-md-3' }, h(AppTextField, {
                modelValue: it.label, label: 'Label', placeholder: r.defaultLabel, disable: off,
                'onUpdate:modelValue': (v) => { it.label = v }
              })),
              h('div', { class: r.type === 'select' || r.type === 'wysiwyg' || r.type === 'textarea' ? 'col-12 col-md-5' : 'col-12 col-md-7' }, h(AppTextField, {
                modelValue: it.help, label: 'Help Text', disable: off,
                'onUpdate:modelValue': (v) => { it.help = v }
              }))
            ]
            if (r.type === 'select') {
              cols.push(h('div', { class: 'col-12 col-md-2' }, h(AppSelect, {
                modelValue: it.selectType, label: 'Type', options: selectTypeOptions, disable: off,
                'onUpdate:modelValue': (v) => { it.selectType = v }
              })))
              cols.push(h('div', { class: 'col-12' }, h(AppTextField, {
                modelValue: it.options, label: 'Options', type: 'textarea', autogrow: true, disable: off,
                hint: 'Format: VALUE, LABEL | VALUE, LABEL',
                'onUpdate:modelValue': (v) => { it.options = v }
              })))
            }
            if (r.type === 'wysiwyg' || r.type === 'textarea') {
              cols.push(h('div', { class: 'col-12 col-md-2' }, h(AppSelect, {
                modelValue: it.showHeading, label: 'Show Heading?', options: yesNoOptions, disable: off,
                'onUpdate:modelValue': (v) => { it.showHeading = v }
              })))
            }
            return h('div', { class: 'row q-col-gutter-md items-start config-row', key: r.key }, [
              h('div', { class: 'col-12 text-caption text-grey-7 q-pb-none' }, r.defaultLabel === r.key ? r.key : r.defaultLabel),
              ...cols
            ])
          }),
          visible < g.rows.length && props.canWrite
            ? h('div', { class: 'row justify-end' }, h(QBtn, {
              flat: true, dense: true, noCaps: true, color: 'primary', icon: 'o_add', label: g.add,
              onClick: () => { revealed.value = { ...revealed.value, [g.type]: visible + 1 } }
            }))
            : null
        ])
      })
    }
  }
})
