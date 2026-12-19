<template>
  <q-dialog :model-value="modelValue" @update:model-value="(v) => emit('update:modelValue', v)" @show="load">
    <q-card style="width: 640px; max-width: 95vw">
      <q-card-section class="row items-center q-pb-none">
        <div class="text-h6">{{ data?.categoryName || category?.name }} · Relations</div>
        <q-space />
        <q-btn flat round dense icon="o_close" v-close-popup />
      </q-card-section>
      <q-card-section class="text-caption text-grey-7 q-pt-xs">
        Which sections show comes from Manage Components → Associations → Category relations.
      </q-card-section>

      <q-card-section class="q-pt-none rel-body">
        <q-inner-loading :showing="loading" />
        <template v-if="data">
          <!-- PHP "Category Page Association" -->
          <template v-if="data.pagesEnabled">
            <div class="text-subtitle2 q-mb-xs">Category page association</div>
            <PageSelect v-model="form.pageIds" multiple label="Select pages" :disable="!canWrite" />
          </template>

          <!-- PHP "Category Related Categories" -->
          <template v-if="data.categoriesEnabled">
            <div class="text-subtitle2 q-mt-md q-mb-xs">Category related categories</div>
            <AppSelect v-model="form.categoryIds" label="Select categories" multiple use-chips :options="categoryOptions" :disable="!canWrite" />
          </template>

          <!-- PHP "{component} Association" per related component -->
          <div v-for="c in form.components" :key="c.componentId" class="q-mt-md">
            <div class="text-subtitle2 q-mb-xs">{{ c.name }} association</div>
            <div v-if="c.isSelf" class="text-caption text-grey-6 q-mb-xs">This component's own entries in this category (the same as ticking the category on the entry).</div>
            <q-input v-model="search[c.componentId]" dense outlined clearable placeholder="Search" class="q-mb-xs" style="max-width: 320px">
              <template #prepend><q-icon name="o_search" /></template>
            </q-input>
            <q-list bordered separator dense class="rounded-borders entry-list">
              <q-item v-for="o in shown(c)" :key="o.id" tag="label">
                <q-item-section side><q-checkbox :model-value="c.entryIds.includes(o.id)" dense :disable="!canWrite" @update:model-value="(v) => toggle(c, o.id, v)" /></q-item-section>
                <q-item-section>{{ o.name }}</q-item-section>
              </q-item>
              <q-item v-if="!shown(c).length"><q-item-section class="text-grey-6">No entries.</q-item-section></q-item>
            </q-list>
          </div>

          <div v-if="!data.pagesEnabled && !data.categoriesEnabled && !form.components.length" class="text-grey-6">
            No category relations are switched on for this component. Turn them on under Manage Components → Associations → Category relations.
          </div>
        </template>
      </q-card-section>

      <q-card-actions v-if="canWrite && data" align="right">
        <q-btn flat no-caps label="Cancel" v-close-popup />
        <q-btn unelevated color="primary" no-caps icon="o_check" label="Save" :loading="saving" @click="save" />
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>

<script setup>
/* PHP components/category-related/{alias}/{category}: a category's pages, related categories and related components' entries. */
import { ref, reactive, computed } from 'vue'
import { componentCategoryApi } from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  componentId: { type: String, default: '' },
  category: { type: Object, default: null },
  canWrite: { type: Boolean, default: false }
})
const emit = defineEmits(['update:modelValue', 'saved'])
const notify = useNotify()
const data = ref(null)
const loading = ref(false)
const saving = ref(false)
const search = reactive({})
const form = reactive({ pageIds: [], categoryIds: [], components: [] })

const categoryOptions = computed(() => (data.value?.categoryOptions || []).map((c) => ({ label: c.name, value: c.id })))

function hydrate (d) {
  data.value = d
  form.pageIds = [...(d.pageIds || [])]
  form.categoryIds = [...(d.categoryIds || [])]
  form.components = (d.components || []).map((c) => ({ ...c, entryIds: [...(c.entryIds || [])] }))
}

async function load () {
  data.value = null
  if (!props.componentId || !props.category) return
  loading.value = true
  try { hydrate(await componentCategoryApi.relations(props.componentId, props.category.id)) } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
}

function shown (c) {
  const term = (search[c.componentId] || '').toLowerCase()
  return term ? c.entryOptions.filter((o) => o.name.toLowerCase().includes(term)) : c.entryOptions
}
function toggle (c, id, on) {
  c.entryIds = on ? [...c.entryIds, id] : c.entryIds.filter((x) => x !== id)
}

async function save () {
  saving.value = true
  try {
    const payload = {
      pageIds: data.value.pagesEnabled ? form.pageIds : null,
      categoryIds: data.value.categoriesEnabled ? form.categoryIds : null,
      components: form.components.map((c) => ({ componentId: c.componentId, entryIds: c.entryIds }))
    }
    hydrate(await componentCategoryApi.saveRelations(props.componentId, props.category.id, payload))
    notify.success('Relations saved')
    emit('saved')
    emit('update:modelValue', false)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.rel-body { max-height: 65vh; overflow-y: auto; }
.entry-list { max-height: 240px; overflow-y: auto; }
</style>
