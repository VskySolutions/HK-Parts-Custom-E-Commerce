<template>
  <q-dialog :model-value="modelValue" :persistent="busy" @update:model-value="(v) => emit('update:modelValue', v)" @before-show="reset">
    <q-card style="width: 520px; max-width: 95vw">
      <q-card-section class="text-subtitle1">Duplicate page</q-card-section>
      <q-card-section class="q-pt-none q-gutter-y-sm">
        <div class="text-caption text-grey-7">
          Copies the content, tabs, attributes, settings and SEO of “{{ source?.title }}” (not its widgets or drafts).
        </div>
        <AppSelect v-model="form.parentId" label="Parent" :options="parentOptions" />
        <AppTextField v-model="form.title" label="Name" required />
        <AppTextField v-model="form.slug" label="Page URL" hint="Auto-filled from the name until you edit it" />
        <AppSelect v-model="form.status" label="Status" :options="pageStatusOptions" />
      </q-card-section>
      <q-card-actions align="right">
        <q-btn flat no-caps label="Cancel" :disable="busy" v-close-popup />
        <q-btn unelevated no-caps color="primary" icon="o_content_copy" label="Duplicate" :loading="busy" :disable="!form.title.trim()" @click="run" />
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>

<script setup>
/* PHP echo/pages/duplicate: a copy of a page under a new parent, name, URL and status. */
import { reactive, ref, computed, watch } from 'vue'
import { cmsPageApi, pageStatusOptions } from '../api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { slugify } from 'src/utils/slug'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  source: { type: Object, default: null },
  // All pages (for the parent select); only pages that can have sub-pages are offered.
  pages: { type: Array, default: () => [] }
})
const emit = defineEmits(['update:modelValue', 'duplicated'])
const notify = useNotify()

const busy = ref(false)
const form = reactive({ parentId: null, title: '', slug: '', status: 'Draft' })
let autoSlug = ''

const parentOptions = computed(() => [
  { label: 'No parent (top level)', value: null },
  ...props.pages.filter((p) => p.canHaveSubpages !== false).map((p) => ({ label: p.title, value: p.id }))
])

function reset () {
  const s = props.source || {}
  form.parentId = s.parentId || null
  form.title = s.title ? `${s.title} (copy)` : ''
  autoSlug = slugify(form.title)
  form.slug = autoSlug
  form.status = 'Draft'
}

watch(() => form.title, (t) => {
  if (!form.slug || form.slug === autoSlug) { autoSlug = slugify(t); form.slug = autoSlug }
})

async function run () {
  busy.value = true
  try {
    const page = await cmsPageApi.duplicate(props.source.id, {
      title: form.title.trim(), slug: form.slug || null, parentId: form.parentId || null, status: form.status
    })
    notify.success('Page duplicated')
    emit('update:modelValue', false)
    emit('duplicated', page)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally { busy.value = false }
}
</script>
