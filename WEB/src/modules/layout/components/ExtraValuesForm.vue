<template>
  <div class="q-gutter-y-sm">
    <template v-for="x in fields" :key="x.key">
      <AppTextField v-if="x.type === 'text'" :model-value="values[x.key]" :label="x.label" :hint="x.help" :disable="disable" @update:model-value="(v) => set(x.key, v)" />

      <template v-else-if="x.type === 'wysiwyg' || x.type === 'textarea'">
        <AppTextField v-if="x.showHeading" :model-value="values[x.key + 'Heading']" :label="x.label + ' heading'" :disable="disable" @update:model-value="(v) => set(x.key + 'Heading', v)" />
        <AppRichText v-if="x.type === 'wysiwyg'" :model-value="values[x.key] || ''" :label="x.label" :hint="x.help" min-height="8rem" :disable="disable" @update:model-value="(v) => set(x.key, v)" />
        <AppTextField v-else :model-value="values[x.key]" :label="x.label" :hint="x.help" type="textarea" autogrow :disable="disable" @update:model-value="(v) => set(x.key, v)" />
      </template>

      <AppSelect
        v-else-if="x.type === 'yesno'"
        :model-value="values[x.key] || ''"
        :label="x.label"
        :hint="x.help"
        :options="[{ label: '—', value: '' }, { label: 'Yes', value: '1' }, { label: 'No', value: '0' }]"
        :disable="disable"
        @update:model-value="(v) => set(x.key, v)"
      />

      <template v-else-if="x.type === 'select'">
        <AppSelect
          v-if="x.selectType !== 'checkboxes'"
          :model-value="values[x.key] || ''"
          :label="x.label"
          :hint="x.help"
          :options="[{ label: '—', value: '' }, ...parseSelectOptions(x.options)]"
          :disable="disable"
          @update:model-value="(v) => set(x.key, v)"
        />
        <div v-else>
          <div class="text-caption text-weight-medium">{{ x.label }}</div>
          <q-option-group
            inline
            type="checkbox"
            :options="parseSelectOptions(x.options)"
            :model-value="split(values[x.key])"
            :disable="disable"
            @update:model-value="(v) => set(x.key, v.join(','))"
          />
          <div v-if="x.help" class="text-caption text-grey-6">{{ x.help }}</div>
        </div>
      </template>

      <AppFileUpload
        v-else-if="x.type === 'upload'"
        media
        :model-value="values[x.key] || null"
        :preview-url="previews[x.key] || ''"
        :label="x.label"
        :hint="x.help"
        accept="image/*,.pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.zip"
        extensions-label="Images, PDF, Office, ZIP"
        :single-max-mb="20"
        :disable="disable"
        @update:model-value="(v) => set(x.key, v)"
        @update:preview-url="(v) => setPreview(x.key, v)"
      />
    </template>
  </div>
</template>

<script setup>
/*
 * Inputs for the switched-on extra-field slots (PHP alt / WYSIWYG / yes-no / select / textarea / upload attributes).
 * modelValue: { [slotKey]: string } — uploads hold a Media id; previews: { [slotKey]: url } for upload thumbnails.
 */
import { computed } from 'vue'
import { parseSelectOptions } from 'modules/layout/api'

const props = defineProps({
  fields: { type: Array, default: () => [] },       // enabled slot settings [{ key, type, label, help, selectType, options, showHeading }]
  modelValue: { type: Object, default: () => ({}) },
  previews: { type: Object, default: () => ({}) },
  disable: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue', 'update:previews'])

const values = computed(() => props.modelValue || {})
function set (key, v) { emit('update:modelValue', { ...props.modelValue, [key]: v ?? '' }) }
function setPreview (key, v) { emit('update:previews', { ...props.previews, [key]: v }) }
function split (v) { return String(v || '').split(',').map((s) => s.trim()).filter(Boolean) }
</script>
