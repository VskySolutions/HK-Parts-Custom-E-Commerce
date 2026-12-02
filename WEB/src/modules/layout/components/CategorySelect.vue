<template>
  <q-select
    :model-value="modelValue"
    dense
    outlined
    multiple
    use-chips
    use-input
    clearable
    emit-value
    map-options
    input-debounce="0"
    :label="label"
    :hint="hint"
    :options="filtered"
    option-label="label"
    option-value="id"
    :loading="loading"
    :disable="disable"
    @filter="onFilter"
    @update:model-value="(v) => emit('update:modelValue', v || [])"
  >
    <template #selected-item="scope">
      <q-chip dense removable :disable="disable" @remove="scope.removeAtIndex(scope.index)">{{ scope.opt.name || scope.opt }}</q-chip>
    </template>
  </q-select>
</template>

<script setup>
/* CategorySelect — multi-select of catalog categories (flattened tree, labelled with their path). */
import { ref, onMounted } from 'vue'
import { loadCatalogCategories } from 'modules/layout/api'

defineProps({
  modelValue: { type: Array, default: () => [] },
  label: { type: String, default: 'Categories' },
  hint: { type: String, default: '' },
  disable: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue'])

const all = ref([])
const filtered = ref([])
const loading = ref(false)

function onFilter (val, update) {
  update(() => {
    const needle = (val || '').toLowerCase()
    filtered.value = needle ? all.value.filter((c) => c.label.toLowerCase().includes(needle)) : all.value
  })
}

onMounted(async () => {
  loading.value = true
  try { all.value = await loadCatalogCategories() } catch { all.value = [] }
  filtered.value = all.value
  loading.value = false
})
</script>
