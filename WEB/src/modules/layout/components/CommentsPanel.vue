<template>
  <div class="comments-panel">
    <div class="row items-center q-gutter-sm q-mb-sm">
      <q-btn-toggle
        v-model="status"
        dense
        no-caps
        unelevated
        toggle-color="primary"
        :options="[
          { label: 'All', value: 'all' },
          { label: 'Awaiting approval', value: 'pending' },
          { label: 'Approved', value: 'approved' }
        ]"
        @update:model-value="load(1)"
      />
      <q-space />
      <span class="text-caption text-grey-7">{{ total }} comment{{ total === 1 ? '' : 's' }}</span>
    </div>

    <q-list bordered separator class="rounded-borders">
      <q-item v-for="c in rows" :key="c.id" class="q-py-sm">
        <q-item-section>
          <q-item-label class="row items-center q-gutter-x-sm">
            <span class="text-weight-medium">{{ c.author }}</span>
            <q-chip v-if="c.isAdminReply" dense square size="sm" color="blue-1" text-color="blue-9">Staff reply</q-chip>
            <q-chip dense square size="sm" :color="c.isApproved ? 'green-1' : 'red-1'" :text-color="c.isApproved ? 'green-9' : 'red-9'">
              {{ c.isApproved ? 'Approved' : 'Awaiting approval' }}
            </q-chip>
            <span class="text-caption text-grey-6">{{ formatDate(c.createdOnUtc) }}</span>
          </q-item-label>
          <q-item-label v-if="!entryId" caption>On: {{ c.entryName }}</q-item-label>
          <q-item-label v-if="c.replyToAuthor" caption>In reply to {{ c.replyToAuthor }}</q-item-label>
          <div class="q-mt-xs" style="white-space: pre-line">{{ c.comment }}</div>
        </q-item-section>
        <q-item-section v-if="canWrite" side top>
          <div class="row no-wrap">
            <q-btn flat round dense :icon="c.isApproved ? 'o_unpublished' : 'o_check_circle'" :color="c.isApproved ? 'grey-7' : 'positive'" @click="toggleApproved(c)">
              <q-tooltip>{{ c.isApproved ? 'Unapprove' : 'Approve' }}</q-tooltip>
            </q-btn>
            <q-btn v-if="!c.isAdminReply" flat round dense icon="o_reply" color="primary" @click="openReply(c)"><q-tooltip>Reply</q-tooltip></q-btn>
            <q-btn flat round dense icon="o_delete" color="negative" @click="remove(c)"><q-tooltip>Delete</q-tooltip></q-btn>
          </div>
        </q-item-section>
      </q-item>
      <q-item v-if="!loading && !rows.length"><q-item-section class="text-grey-6">No comments.</q-item-section></q-item>
    </q-list>
    <q-inner-loading :showing="loading" />

    <div v-if="pages > 1" class="row justify-center q-mt-sm">
      <q-pagination v-model="page" :max="pages" direction-links dense @update:model-value="load" />
    </div>

    <q-dialog v-model="replyOpen">
      <q-card style="min-width: 420px; max-width: 90vw">
        <q-card-section class="text-subtitle1">Reply to {{ replyTo?.author }}</q-card-section>
        <q-card-section class="q-pt-none q-gutter-y-sm">
          <div class="text-caption text-grey-7" style="white-space: pre-line">{{ replyTo?.comment }}</div>
          <AppTextField v-model="replyAuthor" label="Reply as" />
          <AppTextField v-model="replyText" label="Reply" type="textarea" autogrow />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn unelevated no-caps color="primary" label="Post reply" :loading="replying" :disable="!replyText.trim() || !replyAuthor.trim()" @click="sendReply" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </div>
</template>

<script setup>
/*
 * Entry comments moderation (PHP components comments / all-comments). With entryId it shows one entry's
 * comments (entry Comments tab); without it, every comment of the component. Replies are posted by staff and
 * show at once; replying also approves the comment answered. Emits `changed` with the pending count.
 */
import { ref, computed, watch } from 'vue'
import { componentCommentApi } from 'modules/layout/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { useAuthStore } from 'stores/auth'

const props = defineProps({
  componentId: { type: String, required: true },
  entryId: { type: String, default: null },
  canWrite: { type: Boolean, default: false }
})
const emit = defineEmits(['changed'])

const notify = useNotify()
const auth = useAuthStore()
const PAGE_SIZE = 20

const rows = ref([])
const total = ref(0)
const page = ref(1)
const loading = ref(false)
const status = ref('all')
const pages = computed(() => Math.max(1, Math.ceil(total.value / PAGE_SIZE)))

function formatDate (v) {
  const d = new Date(v)
  return isNaN(d) ? '' : d.toLocaleString('en-US', { dateStyle: 'medium', timeStyle: 'short' })
}

async function load (p = page.value) {
  page.value = p
  loading.value = true
  try {
    const res = await componentCommentApi.list(props.componentId, {
      entryId: props.entryId || undefined,
      isApproved: status.value === 'all' ? undefined : status.value === 'approved',
      page: p,
      pageSize: PAGE_SIZE
    })
    rows.value = res.items || []
    total.value = res.totalCount || 0
  } catch (e) {
    notify.error(getApiErrorMessage(e))
  } finally {
    loading.value = false
  }
}

async function reportPending () {
  try {
    const res = await componentCommentApi.list(props.componentId, { entryId: props.entryId || undefined, isApproved: false, page: 1, pageSize: 1 })
    emit('changed', res.totalCount || 0)
  } catch { /* count only */ }
}

async function toggleApproved (c) {
  try {
    await componentCommentApi.setApproved(props.componentId, c.id, !c.isApproved)
    notify.success(c.isApproved ? 'Comment unapproved' : 'Comment approved')
    await load()
    reportPending()
  } catch (e) {
    notify.error(getApiErrorMessage(e))
  }
}

async function remove (c) {
  if (!(await deleteConfirmation(`the comment by "${c.author}" (and the replies to it)`))) return
  try {
    await componentCommentApi.remove(props.componentId, c.id)
    notify.success('Comment deleted')
    await load(rows.value.length === 1 && page.value > 1 ? page.value - 1 : page.value)
    reportPending()
  } catch (e) {
    notify.error(getApiErrorMessage(e))
  }
}

const replyOpen = ref(false)
const replyTo = ref(null)
const replyAuthor = ref('')
const replyText = ref('')
const replying = ref(false)

function openReply (c) {
  replyTo.value = c
  replyAuthor.value = auth.user?.fullName || auth.user?.username || 'Admin'
  replyText.value = ''
  replyOpen.value = true
}

async function sendReply () {
  replying.value = true
  try {
    await componentCommentApi.reply(props.componentId, replyTo.value.id, replyAuthor.value.trim(), replyText.value.trim())
    notify.success('Reply posted')
    replyOpen.value = false
    await load()
    reportPending()
  } catch (e) {
    notify.error(getApiErrorMessage(e))
  } finally {
    replying.value = false
  }
}

watch(() => [props.componentId, props.entryId], () => load(1), { immediate: true })
</script>
