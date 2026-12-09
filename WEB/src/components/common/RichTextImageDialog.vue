<template>
  <q-dialog :model-value="modelValue" @update:model-value="emit('update:modelValue', $event)" @show="onShow">
    <q-card class="rt-img-dialog">
      <q-card-section class="row items-center q-pb-none">
        <div class="text-h6">{{ editing ? 'Edit image' : 'Insert image' }}</div>
        <q-space />
        <q-btn icon="o_close" flat round dense v-close-popup />
      </q-card-section>

      <q-card-section v-if="!editing" class="q-pb-none">
        <q-tabs v-model="tab" dense align="left" active-color="primary" indicator-color="primary" narrow-indicator no-caps>
          <q-tab name="upload" icon="o_upload" label="Upload" />
          <q-tab name="library" icon="o_photo_library" label="Media library" />
          <q-tab name="url" icon="o_link" label="From URL" />
        </q-tabs>
        <q-separator />
      </q-card-section>

      <q-card-section class="q-gutter-y-md">
        <!-- Source -->
        <template v-if="!editing">
          <div v-if="tab === 'upload'">
            <q-file
              v-model="file"
              outlined
              dense
              accept="image/*"
              label="Choose an image (PNG, JPG, GIF, WEBP, SVG)"
              :loading="uploading"
              :disable="uploading"
              @update:model-value="upload"
            >
              <template #prepend><q-icon name="o_image" /></template>
            </q-file>
          </div>

          <div v-else-if="tab === 'library'">
            <q-input v-model="search" outlined dense debounce="400" placeholder="Search by file name or alt text" @update:model-value="loadLibrary(1)">
              <template #prepend><q-icon name="o_search" /></template>
            </q-input>
            <div class="rt-img-grid q-mt-sm">
              <div v-if="libLoading" class="rt-img-grid__empty"><q-spinner size="28px" /></div>
              <div v-else-if="!library.length" class="rt-img-grid__empty text-grey-6">No images found.</div>
              <button
                v-for="m in library"
                v-else
                :key="m.id"
                type="button"
                class="rt-img-grid__item"
                :class="{ 'rt-img-grid__item--active': src === m.publicUrl }"
                :title="m.seoFileName"
                @click="pickLibrary(m)"
              >
                <img :src="mediaUrl(m.publicUrl)" :alt="m.altText || m.seoFileName">
              </button>
            </div>
            <div v-if="libPages > 1" class="row justify-center q-mt-sm">
              <q-pagination v-model="libPage" :max="libPages" :max-pages="6" boundary-numbers direction-links dense @update:model-value="loadLibrary" />
            </div>
          </div>

          <div v-else>
            <q-input v-model="urlInput" outlined dense label="Image URL" placeholder="https://… or /uploads/…" @update:model-value="src = (urlInput || '').trim()" />
          </div>
        </template>

        <!-- Preview -->
        <div v-if="src" class="rt-img-preview">
          <img :src="mediaUrl(src)" :alt="alt">
        </div>

        <!-- Attributes -->
        <div class="row q-col-gutter-sm">
          <div class="col-12">
            <q-input v-model="alt" outlined dense label="Alt text" hint="Describes the image for screen readers and search engines" />
          </div>
          <div class="col-6 col-sm-4">
            <q-input v-model="width" outlined dense label="Width" placeholder="auto" hint="e.g. 300px or 50%" />
          </div>
          <div class="col-6 col-sm-8">
            <div class="text-caption text-grey-7">Alignment</div>
            <q-btn-toggle
              v-model="align"
              dense
              no-caps
              unelevated
              toggle-color="primary"
              color="grey-2"
              text-color="grey-9"
              :options="alignOptions"
            />
          </div>
          <div class="col-12">
            <q-input v-model="link" outlined dense label="Link (optional)" placeholder="https://… or /page-slug" hint="Makes the image clickable" />
          </div>
          <div v-if="link" class="col-12">
            <q-checkbox v-model="newTab" dense label="Open link in a new tab" />
          </div>
        </div>
      </q-card-section>

      <q-card-actions align="right">
        <q-btn v-if="editing" flat color="negative" no-caps label="Remove image" @click="emit('remove')" />
        <q-space />
        <q-btn flat no-caps label="Cancel" v-close-popup />
        <q-btn unelevated color="primary" no-caps :label="editing ? 'Update' : 'Insert'" :disable="!src || uploading" @click="submit" />
      </q-card-actions>
    </q-card>
  </q-dialog>
</template>

<script setup>
/*
 * RichTextImageDialog: the "Insert image" dialog behind AppRichText's image button (PHP parity with
 * the old site's page editor). The image comes from a fresh upload (central Media prepare → commit),
 * the Media library, or a URL. Alt text, width, alignment and an optional link are set here.
 *
 * `src` is kept as the Media public URL (e.g. "/uploads/…"), NOT the API-absolute URL, so saved HTML
 * stays host-independent; previews resolve it through mediaUrl(). Emits `submit` with
 * { src, alt, width, align, link, newTab } and `remove` (edit mode only).
 */
import { ref, computed, watch } from 'vue'
import { api, unwrap, getApiErrorMessage, mediaUrl } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  // Edit mode: the current image's settings. null = insert a new image.
  initial: { type: Object, default: null }
})
const emit = defineEmits(['update:modelValue', 'submit', 'remove'])

const notify = useNotify()

const alignOptions = [
  { label: 'None', value: 'none' },
  { label: 'Left', value: 'left' },
  { label: 'Center', value: 'center' },
  { label: 'Right', value: 'right' }
]

const tab = ref('upload')
const file = ref(null)
const uploading = ref(false)
const urlInput = ref('')

const src = ref('')
const alt = ref('')
const width = ref('')
const align = ref('none')
const link = ref('')
const newTab = ref(false)

const search = ref('')
const library = ref([])
const libLoading = ref(false)
const libPage = ref(1)
const libPages = ref(1)
const libLoaded = ref(false)

const editing = computed(() => !!props.initial)

function onShow () {
  const i = props.initial || {}
  tab.value = 'upload'
  file.value = null
  urlInput.value = ''
  src.value = i.src || ''
  alt.value = i.alt || ''
  width.value = i.width || ''
  align.value = i.align || 'none'
  link.value = i.link || ''
  newTab.value = !!i.newTab
  libLoaded.value = false
}

async function upload (f) {
  if (!f) return
  if (f.size / (1024 * 1024) > 20) {
    notify.error('Image exceeds the 20 MB limit.')
    file.value = null
    return
  }
  uploading.value = true
  try {
    const form = new FormData()
    form.append('file', f)
    const draft = await api.post('/api/admin/media/prepare', form).then(unwrap)
    if (draft.mediaType && draft.mediaType !== 'Image') {
      notify.error('That file is not an image.')
      file.value = null
      return
    }
    const committed = await api.post('/api/admin/media', {
      tempId: draft.tempId,
      seoFileName: draft.suggestedSeoFileName,
      altText: alt.value || null,
      title: null,
      caption: null,
      description: null
    }).then(unwrap)
    src.value = committed.publicUrl
    libLoaded.value = false // the library now has one more item
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    file.value = null
  } finally {
    uploading.value = false
  }
}

async function loadLibrary (page) {
  libPage.value = typeof page === 'number' ? page : 1
  libLoading.value = true
  try {
    const res = await api.get('/api/admin/media', {
      params: { page: libPage.value, pageSize: 24, search: search.value || undefined, mediaType: 'Image' }
    }).then(unwrap)
    library.value = res.items || []
    libPages.value = res.totalPages || 1
    libLoaded.value = true
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    libLoading.value = false
  }
}

function pickLibrary (m) {
  src.value = m.publicUrl
  if (!alt.value && m.altText) alt.value = m.altText
}

function submit () {
  if (!src.value) return
  emit('submit', {
    src: src.value,
    alt: alt.value.trim(),
    width: normalizeWidth(width.value),
    align: align.value,
    link: link.value.trim(),
    newTab: newTab.value
  })
}

// "300" → "300px"; "50%" / "20rem" / "auto" pass through; blank → no width.
function normalizeWidth (w) {
  const v = (w || '').trim()
  if (!v || v === 'auto') return ''
  return /^\d+(\.\d+)?$/.test(v) ? v + 'px' : v
}

// Load the library the first time its tab opens.
watch(tab, (t) => { if (t === 'library' && !libLoaded.value) loadLibrary(1) })
</script>

<style scoped lang="scss">
.rt-img-dialog { width: 640px; max-width: 95vw; }
.rt-img-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(96px, 1fr));
  gap: 8px;
  max-height: 300px;
  overflow-y: auto;
}
.rt-img-grid__empty {
  grid-column: 1 / -1;
  display: flex;
  justify-content: center;
  padding: 24px 0;
}
.rt-img-grid__item {
  aspect-ratio: 1;
  border: 2px solid transparent;
  border-radius: 4px;
  background: #f5f5f5;
  padding: 0;
  cursor: pointer;
  overflow: hidden;
  img { width: 100%; height: 100%; object-fit: contain; display: block; }
  &:hover { border-color: rgba(0, 0, 0, 0.2); }
}
.rt-img-grid__item--active { border-color: var(--q-primary); }
.rt-img-preview {
  background: #f5f5f5;
  border-radius: 4px;
  padding: 8px;
  text-align: center;
  img { max-width: 100%; max-height: 200px; }
}
</style>
