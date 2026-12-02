<template>
  <q-select
    :model-value="modelValue"
    dense
    outlined
    :multiple="multiple"
    :use-chips="multiple"
    use-input
    clearable
    emit-value
    map-options
    input-debounce="0"
    :label="label"
    :hint="hint"
    :options="filtered"
    option-label="title"
    option-value="id"
    :loading="loading"
    :disable="disable"
    @filter="onFilter"
    @update:model-value="(v) => emit('update:modelValue', multiple ? (v || []) : (v || null))"
  >
    <template #option="scope">
      <q-item v-bind="scope.itemProps">
        <q-item-section>
          <q-item-label>{{ scope.opt.title }}</q-item-label>
          <q-item-label caption>/{{ scope.opt.slug }}</q-item-label>
        </q-item-section>
      </q-item>
    </template>
    <template #no-option>
      <q-item><q-item-section class="text-grey-6">{{ loading ? 'Loading pages…' : 'No CMS pages found' }}</q-item-section></q-item>
    </template>
  </q-select>
</template>

<script setup>
/*
 * PageSelect — picks CMS pages (single or multiple) by title. Pages are loaded once per app session
 * and shared by every instance, then filtered client-side as the user types.
 */
import { ref, onMounted } from 'vue'
import { loadCmsPages } from 'modules/layout/api'

defineProps({
  modelValue: { type: [Array, String], default: null },
  multiple: { type: Boolean, default: false },
  label: { type: String, default: 'Pages' },
  hint: { type: String, default: '' },
  disable: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue'])

const pages = ref([])
const filtered = ref([])
const loading = ref(false)

async function loadPages () {
  loading.value = true
  try { pages.value = await loadCmsPages() } catch { pages.value = [] }
  filtered.value = pages.value
  loading.value = false
}

function onFilter (val, update) {
  update(() => {
    const needle = (val || '').toLowerCase()
    filtered.value = needle
      ? pages.value.filter((p) => p.title.toLowerCase().includes(needle) || (p.slug || '').toLowerCase().includes(needle))
      : pages.value
  })
}

onMounted(loadPages)
</script>
