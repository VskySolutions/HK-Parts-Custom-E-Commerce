<template>
  <div class="category-tree-checklist">
    <div class="row items-center q-col-gutter-sm q-mb-sm">
      <div class="col-12 col-sm">
        <q-input v-model="search" dense outlined clearable debounce="150" :label="searchLabel">
          <template #prepend><q-icon name="o_search" /></template>
        </q-input>
      </div>
      <div class="col-auto row items-center q-gutter-sm">
        <q-chip dense square :color="ticked.length ? 'primary' : 'grey-4'" :text-color="ticked.length ? 'white' : 'grey-9'">
          {{ ticked.length }} selected
        </q-chip>
        <q-toggle v-model="onlySelected" dense label="Selected only" :disable="!ticked.length && !onlySelected" />
        <q-btn flat dense no-caps color="negative" icon="o_clear_all" label="Clear" :disable="disable || !ticked.length" @click="setTicked([])" />
      </div>
    </div>

    <div v-if="hint" class="text-caption text-grey-6 q-mb-xs">{{ hint }}</div>

    <q-inner-loading :showing="loading" />
    <div v-if="!loading && !nodes.length" class="text-grey-6 q-pa-sm">No catalog categories yet.</div>
    <div v-else class="tree-box rounded-borders">
      <q-tree
        :nodes="nodes"
        node-key="id"
        label-key="name"
        children-key="children"
        tick-strategy="strict"
        :ticked="ticked"
        v-model:expanded="expanded"
        :filter="filterKey"
        :filter-method="filterMethod"
        no-results-label="No categories match the search."
        dense
        @update:ticked="setTicked"
      >
        <template #default-header="{ node }">
          <span :class="{ 'text-grey-6': !node.isEnabled }">
            <template v-for="(part, i) in highlight(node.name)" :key="i">
              <mark v-if="part.match" class="ctc-mark">{{ part.text }}</mark><template v-else>{{ part.text }}</template>
            </template>
          </span>
          <q-badge v-if="node.isEnabled === false" outline color="grey-6" label="disabled" class="q-ml-xs" />
        </template>
      </q-tree>
    </div>
  </div>
</template>

<script setup>
/*
 * CategoryTreeChecklist — the PHP Catalog Assn. "Categories" tree (EcommCategory::checkboxTree): every catalog
 * category as a checkbox in its tree, all expanded, with a search box. Each box is independent (ticking a parent
 * does not tick its children), as in PHP. The search filters the tree to matches (with their parents) and
 * highlights the text; "Selected only" shows just the ticked categories. v-model = array of category ids.
 */
import { ref, computed, watch, onMounted, nextTick } from 'vue'
import { loadCatalogCategoryTree } from 'modules/layout/api'

const props = defineProps({
  modelValue: { type: Array, default: () => [] },
  hint: { type: String, default: '' },
  searchLabel: { type: String, default: 'Search categories' },
  disable: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue'])

const raw = ref([])
const loading = ref(false)
const search = ref('')
const onlySelected = ref(false)
const expanded = ref([])

const ticked = computed(() => props.modelValue || [])
const tickedSet = computed(() => new Set(ticked.value))

// q-tree disables ticking per node with `noTick`; the whole tree goes read-only when `disable` is set.
const nodes = computed(() => {
  const map = (list) => (list || []).map((n) => ({
    id: n.id,
    name: n.name,
    isEnabled: n.isEnabled !== false,
    noTick: props.disable,
    children: map(n.children)
  }))
  return map(raw.value)
})

const needle = computed(() => (search.value || '').trim().toLowerCase())
// q-tree only re-filters when `filter` changes, so fold both inputs into one key.
const filterKey = computed(() => (needle.value || onlySelected.value) ? `${onlySelected.value ? '1' : '0'}|${needle.value}` : '')

function filterMethod (node) {
  if (onlySelected.value && !tickedSet.value.has(node.id)) return false
  return !needle.value || (node.name || '').toLowerCase().includes(needle.value)
}

function highlight (text) {
  const value = text || ''
  if (!needle.value) return [{ text: value, match: false }]
  const parts = []
  const lower = value.toLowerCase()
  let at = 0
  let hit = lower.indexOf(needle.value)
  while (hit >= 0) {
    if (hit > at) parts.push({ text: value.slice(at, hit), match: false })
    parts.push({ text: value.slice(hit, hit + needle.value.length), match: true })
    at = hit + needle.value.length
    hit = lower.indexOf(needle.value, at)
  }
  if (at < value.length) parts.push({ text: value.slice(at), match: false })
  return parts
}

function setTicked (ids) {
  if (props.disable) return
  emit('update:modelValue', [...(ids || [])])
}

function expandAll () {
  const ids = []
  const walk = (list) => (list || []).forEach((n) => { if (n.children?.length) { ids.push(n.id); walk(n.children) } })
  walk(raw.value)
  expanded.value = ids
}

// Keep everything open while searching so matches are never hidden inside a collapsed branch.
watch(filterKey, () => nextTick(expandAll))

onMounted(async () => {
  loading.value = true
  try { raw.value = await loadCatalogCategoryTree() } catch { raw.value = [] }
  expandAll()
  loading.value = false
})
</script>

<style scoped>
.tree-box {
  border: 1px solid rgba(0, 0, 0, 0.12);
  max-height: 460px;
  overflow: auto;
  padding: 4px 8px;
}
.ctc-mark {
  background: #fff176;
  padding: 0 1px;
  border-radius: 2px;
}
</style>
