<template>
  <q-dialog :model-value="modelValue" @update:model-value="(v) => emit('update:modelValue', v)" @show="load">
    <q-card style="width: 520px; max-width: 95vw">
      <q-card-section class="row items-center q-pb-none">
        <div class="text-h6">Sort entries · {{ category?.name }}</div>
        <q-space />
        <q-btn flat round dense icon="o_close" v-close-popup />
      </q-card-section>
      <q-card-section class="text-caption text-grey-7 q-pt-xs">
        The order this category's page lists its entries in (Manage Components → Associations → Category Sort). Each move saves.
      </q-card-section>
      <q-card-section class="q-pt-none">
        <q-inner-loading :showing="loading" />
        <q-list bordered separator class="rounded-borders sort-list">
          <q-item v-for="(e, i) in items" :key="e.id" dense>
            <q-item-section avatar class="text-grey-6">{{ i + 1 }}</q-item-section>
            <q-item-section>
              <q-item-label>{{ e.name }}</q-item-label>
              <q-item-label v-if="!e.isActive" caption>Inactive</q-item-label>
            </q-item-section>
            <q-item-section v-if="canWrite" side>
              <div class="row no-wrap">
                <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="i === 0 || saving" @click="move(i, -1)" />
                <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="i === items.length - 1 || saving" @click="move(i, 1)" />
              </div>
            </q-item-section>
          </q-item>
          <q-item v-if="!loading && !items.length"><q-item-section class="text-grey-6">No entries in this category.</q-item-section></q-item>
        </q-list>
      </q-card-section>
    </q-card>
  </q-dialog>
</template>

<script setup>
/* PHP components/category-sort/{alias}/{category}: the order of the entries inside one category. */
import { ref } from 'vue'
import { componentEntryApi, pageItems } from 'modules/layout/api'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  componentId: { type: String, default: '' },
  category: { type: Object, default: null },
  canWrite: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue'])
const notify = useNotify()
const items = ref([])
const loading = ref(false)
const saving = ref(false)

async function load () {
  items.value = []
  if (!props.componentId || !props.category) return
  loading.value = true
  try {
    const result = await componentEntryApi.list(props.componentId, { categoryId: props.category.id, categoryOrder: true, page: 1, pageSize: 0 })
    items.value = pageItems(result).items
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function move (index, direction) {
  const next = moveInArray(items.value, index, direction)
  if (next === items.value) return
  const before = items.value
  items.value = next
  saving.value = true
  try {
    await componentEntryApi.reorderInCategory(props.componentId, next.map((e) => e.id), props.category.id)
  } catch (err) {
    items.value = before
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.sort-list { max-height: 60vh; overflow-y: auto; }
</style>
