<template>
  <q-dialog :model-value="modelValue" @update:model-value="(v) => emit('update:modelValue', v)" @show="hydrate">
    <q-card style="width: 640px; max-width: 95vw">
      <q-card-section class="row items-center q-pb-none">
        <div class="text-h6">Edit review</div>
        <q-space />
        <q-btn flat round dense icon="o_close" v-close-popup />
      </q-card-section>
      <q-card-section v-if="review?.productName" class="text-caption text-grey-7 q-pt-xs">{{ review.productName }}</q-card-section>

      <q-form @submit.prevent="save">
        <q-card-section class="q-pt-none">
          <!-- PHP Edit Review → Review Content -->
          <div class="row q-col-gutter-md">
            <div class="col-12 col-sm-6">
              <AppTextField v-model="form.reviewerName" label="Display name" required :rules="[(v) => !!(v && v.trim()) || 'Display name is required']" />
            </div>
            <div class="col-12 col-sm-6">
              <AppSelect v-model="form.status" label="Status" :options="statusOptions" />
            </div>
          </div>
          <div class="q-mt-md">
            <div class="text-caption text-grey-7">Rating</div>
            <q-rating v-model="form.rating" size="28px" color="amber" icon="o_star_border" icon-selected="o_star" />
          </div>
          <AppTextField v-model="form.title" label="Title" class="q-mt-md" maxlength="200" />
          <div class="q-mt-md">
            <AppFieldLabel label="Review" />
            <q-input v-model="form.body" type="textarea" outlined dense autogrow maxlength="4000" />
          </div>

          <!-- PHP Edit Review → Respond to Review -->
          <div class="text-subtitle2 q-mt-lg">Respond to review</div>
          <div class="text-caption text-grey-6 q-mb-xs">Shown under the review on the product page.</div>
          <q-input v-model="form.reply" type="textarea" outlined dense autogrow maxlength="4000" placeholder="Your response" />
        </q-card-section>

        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn type="submit" unelevated color="primary" no-caps icon="o_check" label="Save review" :loading="saving" :disable="!form.rating" />
        </q-card-actions>
      </q-form>
    </q-card>
  </q-dialog>
</template>

<script setup>
/* PHP Reviews → Edit Review: display name, status, rating, review text and the store's response. */
import { ref, reactive } from 'vue'
import { reviewApi } from 'modules/reviews/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  modelValue: { type: Boolean, default: false },
  review: { type: Object, default: null }
})
const emit = defineEmits(['update:modelValue', 'saved'])
const notify = useNotify()
const saving = ref(false)
const form = reactive({ reviewerName: '', status: 'Pending', rating: 5, title: '', body: '', reply: '' })

// PHP statuses: Pending / Approved / Not Approved.
const statusOptions = [
  { label: 'Pending', value: 'Pending' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Not approved', value: 'Rejected' }
]

function hydrate () {
  const r = props.review || {}
  form.reviewerName = r.reviewerName || ''
  form.status = r.status || 'Pending'
  form.rating = r.rating || 5
  form.title = r.title || ''
  form.body = r.body || ''
  form.reply = r.reply || ''
}

async function save () {
  if (!props.review) return
  saving.value = true
  try {
    const saved = await reviewApi.update(props.review.id, {
      reviewerName: form.reviewerName.trim(),
      status: form.status,
      rating: form.rating,
      title: form.title.trim() || null,
      body: form.body.trim(),
      reply: form.reply.trim() || null
    })
    notify.success('Review updated')
    emit('saved', saved)
    emit('update:modelValue', false)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}
</script>
