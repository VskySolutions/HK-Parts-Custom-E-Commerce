<template>
  <div class="app-field app-richtext">
    <AppFieldLabel v-if="label" :label="label" :required="required">
      <template v-if="$slots.hint || hint" #hint>
        <slot name="hint">{{ hint }}</slot>
      </template>
    </AppFieldLabel>

    <div class="app-richtext__wrap" :class="{ 'app-richtext__wrap--error': hasError }">
      <q-editor
        ref="editorRef"
        :model-value="displayValue"
        :min-height="minHeight"
        :toolbar="toolbar"
        :definitions="definitions"
        flat
        content-class="app-richtext__content"
        @update:model-value="onInput"
        @blur="onBlur"
      >
        <template #color>
          <q-btn-dropdown dense flat no-caps size="sm" icon="o_format_color_text" :class="{ 'q-px-xs': true }">
            <q-tooltip>Text colour</q-tooltip>
            <q-list dense>
              <q-item-label header class="q-pb-xs">Text colour</q-item-label>
              <div class="app-richtext__swatches q-pa-sm">
                <button
                  v-for="c in COLORS"
                  :key="c"
                  v-close-popup
                  type="button"
                  class="app-richtext__swatch"
                  :style="{ background: c }"
                  :title="c"
                  @click="applyColor(c)"
                />
              </div>
              <q-item v-close-popup clickable @click="applyColor('inherit')">
                <q-item-section avatar><q-icon name="o_format_color_reset" /></q-item-section>
                <q-item-section>Clear colour and formatting</q-item-section>
              </q-item>
            </q-list>
          </q-btn-dropdown>
        </template>
      </q-editor>
      <input ref="fileInput" type="file" class="hidden" :accept="FILE_ACCEPT" @change="onFilePicked">
      <q-inner-loading :showing="uploadingFile" label="Uploading file…" />
      <RichTextImageDialog v-model="imageDialog" :initial="imageInitial" @submit="onImageSubmit" @remove="onImageRemove" />
      <div v-if="showPlaceholder" class="app-richtext__placeholder">{{ placeholder }}</div>
    </div>

    <div v-if="errorMessage" class="app-richtext__error">{{ errorMessage }}</div>
  </div>
</template>

<script setup>
/*
 * AppRichText: the portal-standard rich text editor (WYSIWYG) that replaces plain
 * "description" textareas across the app. Wraps q-editor with an AppFieldLabel
 * (label + hint), an empty-state placeholder, and Vuelidate error display (pass
 * :v="v$.field"). v-model is HTML.
 *
 * Toolbar = the PHP admin's editor (see `toolbar`). Image / video / file / table insert at the caret.
 *
 * Paste hygiene: the editor exposes no font-family control, and pasted font sizes are foreign too
 * (IDEs, Word, Google Docs) and rendered in a different font everywhere the content is shown. On
 * paste we strip font-family / font-size / font and <font> tags (plus Word/Docs junk) so stored
 * content uses the app's font family. Sizes / colours set with the toolbar are kept.
 */
import { computed, ref, onMounted, onBeforeUnmount } from 'vue'
import { Dialog } from 'quasar'
import AppFieldLabel from './AppFieldLabel.vue'
import RichTextImageDialog from './RichTextImageDialog.vue'
import { api, unwrap as unwrapResponse, mediaUrl, getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  modelValue: { type: String, default: '' },
  label: { type: String, default: '' },
  required: { type: Boolean, default: false },
  hint: { type: String, default: '' },
  placeholder: { type: String, default: 'Write a description…' },
  minHeight: { type: String, default: '8rem' },
  v: { type: Object, default: null }
})

const emit = defineEmits(['update:modelValue'])

const editorRef = ref(null)
const notify = useNotify()

// Same tools as the PHP admin's editor (Redactor): HTML source, format, bold / italic / strike / underline,
// superscript / subscript, lists, image, video, file, table, link, alignment, text colour, font size, fullscreen.
const toolbar = [
    ['viewsource'],
    [{ label: 'Format', icon: 'o_text_fields', list: 'no-icons', options: ['p', 'h1', 'h2', 'h3', 'h4', 'h5', 'h6', 'code'] }],
    ['bold', 'italic', 'strike', 'underline', 'superscript', 'subscript'],
    ['unordered', 'ordered', 'quote'],
    ['image', 'video', 'file', 'table'],
    ['link'],
    [{ label: 'Align', icon: 'o_format_align_left', fixedLabel: true, fixedIcon: true, list: 'only-icons', options: ['left', 'center', 'right', 'justify'] }],
    ['color'],
    [{ label: 'Size', icon: 'o_format_size', fixedLabel: true, fixedIcon: true, list: 'no-icons', options: ['size-1', 'size-2', 'size-3', 'size-4', 'size-5', 'size-6', 'size-7'] }],
    ['removeFormat', 'undo', 'redo'],
    ['fullscreen']
  ]

const definitions = {
  link: { label: 'Link', icon: 'o_link' },
  image: { tip: 'Insert image', icon: 'o_image', handler: () => openImageDialog(null) },
  video: { tip: 'Insert video (YouTube / Vimeo)', icon: 'o_smart_display', handler: () => openVideoDialog() },
  file: { tip: 'Upload a file and insert a link to it', icon: 'o_attach_file', handler: () => fileInput.value && fileInput.value.click() },
  table: { tip: 'Insert table', icon: 'o_table_chart', handler: () => openTableDialog() }
}

// Placeholder shows only when the editor has no meaningful content.
const showPlaceholder = computed(() => {
  const v = props.modelValue || ''
  const stripped = v.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, '').trim()
  return stripped.length === 0
})

const hasError = computed(() => !!(props.v && props.v.$error))
const errorMessage = computed(() => {
  if (props.v && Array.isArray(props.v.$errors) && props.v.$errors.length) {
    return props.v.$errors[0].$message
  }
  return undefined
})

function onInput (value) {
  emit('update:modelValue', relativizeMedia(value))
}

// --- Uploaded-media URLs ------------------------------------------------------
// Uploaded images are served by the API ("/uploads/…"), which is a different origin from the SPA.
// Saved HTML keeps the host-independent "/uploads/…" path (the storefront's absolutizeMedia points it
// at the API); only the copy shown inside the editor carries the API origin so the image renders.
const API_BASE = (process.env.API_BASE_URL || '').replace(/\/$/, '')

function escapeRegex (s) {
  return s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
}

const ABS_UPLOADS = API_BASE
  ? new RegExp('(\\s(?:src|href)=["\'])' + escapeRegex(API_BASE) + '(/uploads/)', 'gi')
  : null

function relativizeMedia (html) {
  if (!html || !ABS_UPLOADS) return html
  return html.replace(ABS_UPLOADS, '$1$2')
}

function absolutizeMedia (html) {
  if (!html || !API_BASE) return html || ''
  return html.replace(/(\s(?:src|href)=["'])(\/uploads\/)/gi, (m, attr, path) => attr + API_BASE + path)
}

const displayValue = computed(() => absolutizeMedia(props.modelValue || ''))

// --- Image insert / edit ------------------------------------------------------
const imageDialog = ref(false)
const imageInitial = ref(null)
let editingNode = null // the <img> (or its wrapping <a>) being edited

function openImageDialog (img) {
  editingNode = null
  imageInitial.value = null
  if (img) {
    const parent = img.parentElement
    const a = parent && parent.tagName === 'A' && parent.children.length === 1 ? parent : null
    editingNode = a || img
    imageInitial.value = {
      src: relativizeUrl(img.getAttribute('src') || ''),
      alt: img.getAttribute('alt') || '',
      width: img.style.width || img.getAttribute('width') || '',
      align: img.getAttribute('data-align') || guessAlign(img),
      link: a ? a.getAttribute('href') || '' : '',
      newTab: a ? a.getAttribute('target') === '_blank' : false
    }
  }
  imageDialog.value = true
}

function relativizeUrl (url) {
  return API_BASE && url.toLowerCase().startsWith((API_BASE + '/uploads/').toLowerCase())
    ? url.slice(API_BASE.length)
    : url
}

function guessAlign (img) {
  if (img.style.float === 'left') return 'left'
  if (img.style.float === 'right') return 'right'
  if (img.style.display === 'block' && img.style.marginLeft === 'auto') return 'center'
  return 'none'
}

function escAttr (v) {
  return String(v).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
}

const ALIGN_STYLES = {
  left: 'float:left;margin:0 1rem 1rem 0',
  right: 'float:right;margin:0 0 1rem 1rem',
  center: 'display:block;margin:0 auto 1rem'
}

function buildImageHtml ({ src, alt, width, align, link, newTab }, marker) {
  const style = [width ? 'width:' + width + ';height:auto' : 'max-width:100%;height:auto', ALIGN_STYLES[align]]
    .filter(Boolean).join(';')
  const img = '<img src="' + escAttr(mediaUrl(src)) + '" alt="' + escAttr(alt || '') + '"' +
    (align && align !== 'none' ? ' data-align="' + align + '"' : '') +
    ' style="' + escAttr(style) + '"' + (marker ? ' data-rt-new="1"' : '') + '>'
  if (!link) return img
  return '<a href="' + escAttr(link) + '"' + (newTab ? ' target="_blank" rel="noopener"' : '') + '>' + img + '</a>'
}

function emitContent () {
  const el = contentEl()
  if (el) onInput(el.innerHTML)
}

function onImageSubmit (data) {
  imageDialog.value = false
  const el = contentEl()
  if (!el) return

  if (editingNode && el.contains(editingNode)) {
    editingNode.outerHTML = buildImageHtml(data, false)
    editingNode = null
    emitContent()
    return
  }

  insertHtml(buildImageHtml(data, true))
}

// Inserts markup at the caret q-editor saved when focus left the editor; if there was none (the editor
// was never focused), appends it instead. The markup must carry a data-rt-new marker so we can tell
// whether the browser actually inserted it.
function insertHtml (html) {
  const el = contentEl()
  if (!el) return
  const editor = editorRef.value
  el.focus()
  if (editor && editor.caret) editor.caret.restore()
  try { document.execCommand('insertHTML', false, html) } catch (e) { /* fallback below */ }
  let added = el.querySelectorAll('[data-rt-new]')
  if (!added.length) {
    el.insertAdjacentHTML('beforeend', html)
    added = el.querySelectorAll('[data-rt-new]')
  }
  added.forEach((n) => n.removeAttribute('data-rt-new'))
  emitContent()
}

// --- Video (YouTube / Vimeo embed) -------------------------------------------
function videoEmbedUrl (raw) {
  const url = (raw || '').trim()
  const yt = /(?:youtu\.be\/|youtube\.com\/(?:watch\?(?:.*&)?v=|embed\/|shorts\/|live\/))([\w-]{11})/.exec(url)
  if (yt) return 'https://www.youtube.com/embed/' + yt[1]
  const vm = /vimeo\.com\/(?:video\/)?(\d+)/.exec(url)
  if (vm) return 'https://player.vimeo.com/video/' + vm[1]
  return null
}

function openVideoDialog () {
  Dialog.create({
    title: 'Insert video',
    message: 'Paste a YouTube or Vimeo link.',
    prompt: { model: '', type: 'url', outlined: true, dense: true, placeholder: 'https://www.youtube.com/watch?v=…' },
    cancel: { flat: true, noCaps: true, color: 'grey-8' },
    ok: { label: 'Insert', unelevated: true, noCaps: true, color: 'primary' }
  }).onOk((value) => {
    const src = videoEmbedUrl(value)
    if (!src) {
      notify.error('That isn’t a YouTube or Vimeo link.')
      return
    }
    // Responsive 16:9 wrapper with inline styles, so it renders the same wherever the HTML is shown.
    insertHtml(
      '<div data-rt-new="1" class="rt-video" style="position:relative;padding-bottom:56.25%;height:0;overflow:hidden;max-width:100%;margin:0 0 1rem">' +
      '<iframe src="' + escAttr(src) + '" style="position:absolute;top:0;left:0;width:100%;height:100%;border:0" ' +
      'allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>' +
      '</div><p><br></p>'
    )
  })
}

// --- File (upload to the Media library, insert a link) ------------------------
const FILE_ACCEPT = '.pdf,.doc,.docx,.xls,.xlsx,.csv,.ppt,.pptx,.txt,.rtf,.zip,image/*'
const fileInput = ref(null)
const uploadingFile = ref(false)

async function onFilePicked (e) {
  const file = e.target.files && e.target.files[0]
  e.target.value = ''
  if (!file) return
  uploadingFile.value = true
  try {
    const form = new FormData()
    form.append('file', file)
    const draft = await api.post('/api/admin/media/prepare', form).then(unwrapResponse)
    const committed = await api.post('/api/admin/media', {
      tempId: draft.tempId, seoFileName: draft.suggestedSeoFileName, altText: null, title: null, caption: null, description: null
    }).then(unwrapResponse)
    insertHtml('<a data-rt-new="1" href="' + escAttr(mediaUrl(committed.publicUrl)) + '" target="_blank" rel="noopener">' +
      escAttr(file.name) + '</a>&nbsp;')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    uploadingFile.value = false
  }
}

// --- Table ---------------------------------------------------------------------
function openTableDialog () {
  Dialog.create({
    title: 'Insert table',
    message: 'Rows × columns, e.g. 3x4. The first row is a header row.',
    prompt: { model: '3x3', type: 'text', outlined: true, dense: true },
    cancel: { flat: true, noCaps: true, color: 'grey-8' },
    ok: { label: 'Insert', unelevated: true, noCaps: true, color: 'primary' }
  }).onOk((value) => {
    const m = /^\s*(\d{1,2})\s*[x×*,]\s*(\d{1,2})\s*$/i.exec(value || '')
    const rows = m ? Math.min(Math.max(+m[1], 1), 50) : 3
    const cols = m ? Math.min(Math.max(+m[2], 1), 12) : 3
    const cell = 'border:1px solid #ccc;padding:6px 8px;text-align:left;vertical-align:top'
    const head = '<tr>' + Array.from({ length: cols }, () => '<th style="' + cell + ';background:#f5f5f5">&nbsp;</th>').join('') + '</tr>'
    const body = Array.from({ length: Math.max(rows - 1, 0) }, () =>
      '<tr>' + Array.from({ length: cols }, () => '<td style="' + cell + '">&nbsp;</td>').join('') + '</tr>').join('')
    insertHtml('<table data-rt-new="1" style="width:100%;border-collapse:collapse;margin:0 0 1rem"><tbody>' + head + body + '</tbody></table><p><br></p>')
  })
}

// --- Text colour -----------------------------------------------------------------
const COLORS = [
  '#000000', '#434343', '#666666', '#999999', '#cccccc', '#ffffff',
  '#c00000', '#e53935', '#fb8c00', '#fdd835', '#43a047', '#00897b',
  '#1e88e5', '#0d47a1', '#3949ab', '#8e24aa', '#d81b60', '#6d4c41'
]

function applyColor (color) {
  const editor = editorRef.value
  if (!editor) return
  if (color === 'inherit') editor.runCmd('removeFormat')
  else editor.runCmd('foreColor', color)
}

function onImageRemove () {
  imageDialog.value = false
  const el = contentEl()
  if (editingNode && el && el.contains(editingNode)) editingNode.remove()
  editingNode = null
  emitContent()
}

// Double-click an image in the editor to edit (or remove) it.
function onDblClick (e) {
  if (e.target && e.target.tagName === 'IMG') {
    e.preventDefault()
    openImageDialog(e.target)
  }
}

function onBlur () {
  if (props.v && typeof props.v.$touch === 'function') props.v.$touch()
}

// --- Paste sanitisation -------------------------------------------------------
// Inline declarations we always drop from pasted markup (the toolbar can't set them,
// so they're only ever pasted-in and break font consistency).
const DROP_DECLS = new Set(['font-family', 'font-size', 'font'])

function cleanNode (el) {
  const style = el.getAttribute('style')
  if (style) {
    const kept = style
      .split(';')
      .map((s) => s.trim())
      .filter(Boolean)
      .filter((decl) => {
        const prop = decl.slice(0, decl.indexOf(':')).trim().toLowerCase()
        return prop && !DROP_DECLS.has(prop) && !prop.startsWith('mso-')
      })
    if (kept.length) el.setAttribute('style', kept.join('; '))
    else el.removeAttribute('style')
  }
  // <font face|size>, and doc-specific classes (e.g. Word "MsoNormal") that carry fonts.
  el.removeAttribute('face')
  el.removeAttribute('size')
  el.removeAttribute('class')
}

function unwrap (node) {
  const parent = node.parentNode
  if (!parent) return
  while (node.firstChild) parent.insertBefore(node.firstChild, node)
  parent.removeChild(node)
}

function sanitizePasted (html) {
  try {
    const doc = new DOMParser().parseFromString(html, 'text/html')
    // Drop non-content wrappers Word/Docs inject (style blocks are the usual font source).
    doc.querySelectorAll('style, meta, link, title, script').forEach((n) => n.remove())
    doc.body.querySelectorAll('*').forEach(cleanNode)
    doc.body.querySelectorAll('font').forEach(unwrap)
    return doc.body.innerHTML
  } catch (e) {
    // Defensive fallback: crude regex strip of the font bits.
    return html
      .replace(/\sface="[^"]*"/gi, '')
      .replace(/font-(family|size)\s*:[^;"']*;?/gi, '')
  }
}

function escapeText (text) {
  return text
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/\r?\n/g, '<br>')
}

function onPaste (e) {
  const cb = e.clipboardData || window.clipboardData
  if (!cb) return
  const html = cb.getData('text/html')
  if (!html) return // plain-text paste carries no font styling — let the browser handle it

  e.preventDefault()
  let cleaned = sanitizePasted(html)
  // If stripping left no real content, fall back to the plain-text alternative.
  if (!cleaned.replace(/<[^>]*>/g, '').replace(/&nbsp;/g, '').trim()) {
    cleaned = escapeText(cb.getData('text/plain') || '')
  }
  // execCommand keeps the caret/undo stack intact and fires `input`, so q-editor
  // re-reads the content and emits update:model-value on its own.
  document.execCommand('insertHTML', false, cleaned)
}

function contentEl () {
  return editorRef.value && typeof editorRef.value.getContentEl === 'function'
    ? editorRef.value.getContentEl()
    : null
}

onMounted(() => {
  const el = contentEl()
  // Capture phase so we strip fonts before any default/native paste insertion.
  if (el) el.addEventListener('paste', onPaste, true)
  if (el) el.addEventListener('dblclick', onDblClick)
})

onBeforeUnmount(() => {
  const el = contentEl()
  if (el) el.removeEventListener('paste', onPaste, true)
  if (el) el.removeEventListener('dblclick', onDblClick)
})
</script>

<style scoped lang="scss">
.app-richtext__wrap {
  position: relative;
  border: 1px solid rgba(0, 0, 0, 0.24);
  border-radius: 4px;
  overflow: hidden;
}
.app-richtext__wrap--error {
  border-color: var(--q-negative);
}
.app-richtext__placeholder {
  position: absolute;
  left: 12px;
  bottom: 10px;
  color: rgba(0, 0, 0, 0.45);
  font-size: 13px;
  pointer-events: none;
}
.app-richtext__error {
  color: var(--q-negative);
  font-size: 11px;
  margin-top: 4px;
}
:deep(.app-richtext__content) {
  min-height: 6rem;
  // Always render in the app font while editing (WYSIWYG matches the saved output).
  font-family: inherit;
}
.app-richtext__swatches {
  display: grid;
  grid-template-columns: repeat(6, 22px);
  gap: 6px;
}
.app-richtext__swatch {
  width: 22px;
  height: 22px;
  border: 1px solid rgba(0, 0, 0, 0.2);
  border-radius: 3px;
  cursor: pointer;
  padding: 0;
}
:deep(.app-richtext__content table) { border-collapse: collapse; }
:deep(.app-richtext__content td), :deep(.app-richtext__content th) { border: 1px dashed #bbb; min-width: 2em; }
:deep(.app-richtext__content img) {
  max-width: 100%;
  cursor: pointer;
}
</style>
