<template>
  <div class="q-gutter-y-md">
    <div class="text-caption text-grey-7">
      A <b>draft</b> is a copy of the page content you can work on without changing the live page; <b>Publish</b> puts it
      live. A <b>restore point</b> is a saved copy of the content to go back to — one is saved automatically every time a
      draft is published. Drafts hold the content (name, template, class, short description, body, images, embed,
      styles, scripts, tabs and attributes), not the page settings.
    </div>

    <div v-if="canWrite" class="row q-col-gutter-sm items-center">
      <div class="col-12 col-md-5"><AppTextField v-model="newName" label="Name (optional)" :placeholder="page.title" /></div>
      <div class="col-auto q-mt-sm">
        <q-btn unelevated color="primary" no-caps icon="o_note_add" label="New draft from live content" :loading="busy === 'draft'" @click="saveCopy('draft')" />
      </div>
      <div class="col-auto q-mt-sm">
        <q-btn outline color="primary" no-caps icon="o_bookmark_add" label="Save restore point" :loading="busy === 'restore'" @click="saveCopy('restore')" />
      </div>
    </div>

    <div v-if="!drafts.length" class="text-grey-6">No drafts or restore points yet.</div>
    <q-list v-else bordered separator class="rounded-borders">
      <q-item v-for="d in drafts" :key="d.id">
        <q-item-section avatar>
          <q-icon :name="d.draftType === 'restore' ? 'o_bookmark' : 'o_edit_note'" :color="d.draftType === 'restore' ? 'grey-7' : 'primary'" />
        </q-item-section>
        <q-item-section>
          <q-item-label class="text-weight-medium">{{ d.name }}</q-item-label>
          <q-item-label caption>
            {{ d.draftType === 'restore' ? 'Restore point' : 'Draft' }} · {{ formatDate(d.createdOnUtc) }}<span v-if="d.createdByName"> · {{ d.createdByName }}</span>
          </q-item-label>
        </q-item-section>
        <q-item-section side>
          <div class="row no-wrap">
            <q-btn flat round dense icon="o_visibility" @click="view(d)"><q-tooltip>View</q-tooltip></q-btn>
            <template v-if="canWrite">
              <q-btn flat round dense icon="o_edit" @click="edit(d)"><q-tooltip>Edit draft</q-tooltip></q-btn>
              <q-btn flat round dense icon="o_publish" color="positive" :loading="busy === d.id" @click="publish(d)"><q-tooltip>{{ d.draftType === 'restore' ? 'Restore' : 'Publish' }}</q-tooltip></q-btn>
              <q-btn flat round dense icon="o_delete" color="negative" @click="remove(d)"><q-tooltip>Delete</q-tooltip></q-btn>
            </template>
          </div>
        </q-item-section>
      </q-item>
    </q-list>

    <!-- View -->
    <q-dialog v-model="viewOpen">
      <q-card style="width: 860px; max-width: 95vw">
        <q-card-section class="text-subtitle1">{{ current?.name }}</q-card-section>
        <q-card-section class="q-pt-none">
          <div class="text-h6 q-mb-sm">{{ current?.content.title }}</div>
          <!-- eslint-disable-next-line vue/no-v-html -->
          <div v-if="current?.content.shortDescription" class="q-mb-md" v-html="current.content.shortDescription" />
          <!-- eslint-disable-next-line vue/no-v-html -->
          <div class="draft-body" v-html="current?.content.body || '<p class=\'text-grey-6\'>(no body)</p>'" />
          <div v-for="t in current?.content.tabs || []" :key="t.sort" class="q-mt-md">
            <div class="text-subtitle2">{{ t.label }}</div>
            <!-- eslint-disable-next-line vue/no-v-html -->
            <div v-html="t.body" />
          </div>
        </q-card-section>
        <q-card-actions align="right"><q-btn flat no-caps label="Close" v-close-popup /></q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Edit -->
    <q-dialog v-model="editOpen" :persistent="busy === 'edit'">
      <q-card style="width: 960px; max-width: 95vw">
        <q-card-section class="text-subtitle1">Edit draft</q-card-section>
        <q-card-section class="q-pt-none q-gutter-y-sm">
          <AppTextField v-model="editForm.name" label="Draft name" />
          <AppTextField v-model="editForm.content.title" label="Page name" />
          <AppRichText v-if="!fields.hidden('short')" v-model="editForm.content.shortDescription" :label="fields.label('short', 'Short description')" :hint="fields.helper('short')" min-height="5rem" />
          <AppRichText v-model="editForm.content.body" :label="fields.label('body', 'Body')" :hint="fields.helper('body')" min-height="14rem" />
          <div class="text-caption text-grey-6">Images, embed, styles, scripts, tabs and attributes are kept as they were saved in the draft.</div>
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" :disable="busy === 'edit'" v-close-popup />
          <q-btn unelevated no-caps color="primary" icon="o_check" label="Save draft" :loading="busy === 'edit'" @click="saveEdit" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
/* Drafts and restore points of a CMS page (PHP content_pages_drafts: echo/drafts/{page}). */
import { ref, reactive } from 'vue'
import { cmsPageApi } from '../api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { useEditorFieldSettings } from 'composables/useEditorFieldSettings'
import { confirmation } from 'dialogs/confirmation'
import { deleteConfirmation } from 'dialogs/delete_confirmation'

const props = defineProps({
  page: { type: Object, required: true },
  drafts: { type: Array, default: () => [] },
  canWrite: { type: Boolean, default: false }
})

// Same Settings → System labels / hidden fields as the page editor (PHP add_drafts).
const fields = useEditorFieldSettings('page')
const emit = defineEmits(['changed', 'published'])
const notify = useNotify()

const busy = ref(null)
const newName = ref('')
const current = ref(null)
const viewOpen = ref(false)
const editOpen = ref(false)
const editForm = reactive({ id: null, name: '', content: {} })

function formatDate (v) {
  if (!v) return ''
  const d = new Date(v.endsWith('Z') ? v : v + 'Z')
  return d.toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })
}

async function saveCopy (type) {
  busy.value = type
  try {
    await cmsPageApi.saveDraft(props.page.id, { name: newName.value || null, draftType: type })
    newName.value = ''
    notify.success(type === 'restore' ? 'Restore point saved' : 'Draft created')
    emit('changed')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}

function view (d) { current.value = d; viewOpen.value = true }

function edit (d) {
  editForm.id = d.id
  editForm.name = d.name
  editForm.content = JSON.parse(JSON.stringify(d.content || {}))
  editForm.content.shortDescription = editForm.content.shortDescription || ''
  editForm.content.body = editForm.content.body || ''
  editOpen.value = true
}

async function saveEdit () {
  busy.value = 'edit'
  try {
    await cmsPageApi.updateDraft(props.page.id, editForm.id, { name: editForm.name || null, content: editForm.content })
    editOpen.value = false
    notify.success('Draft saved')
    emit('changed')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}

async function publish (d) {
  const verb = d.draftType === 'restore' ? 'Restore' : 'Publish'
  const ok = await confirmation({
    title: `${verb} “${d.name}”?`,
    message: 'The live page content is replaced by this copy. The current content is saved as a restore point first.',
    okLabel: verb
  })
  if (!ok) return
  busy.value = d.id
  try {
    await cmsPageApi.publishDraft(props.page.id, d.id)
    notify.success(d.draftType === 'restore' ? 'Content restored' : 'Draft published')
    emit('published')
  } catch (err) { notify.error(getApiErrorMessage(err)) } finally { busy.value = null }
}

async function remove (d) {
  if (!(await deleteConfirmation(`“${d.name}”`))) return
  try {
    await cmsPageApi.removeDraft(props.page.id, d.id)
    emit('changed')
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}
</script>

<style scoped>
.draft-body :deep(img) { max-width: 100%; height: auto; }
</style>
