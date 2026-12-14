<template>
  <q-page class="q-pa-md storefront-container">
    <q-inner-loading :showing="loading" color="primary" />

    <q-card v-if="!loading && error" flat bordered class="q-mx-auto sf-review-card">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_link_off" color="grey-6" size="56px" />
        <div class="text-h6 text-weight-bold q-mt-md">We couldn't open this review link</div>
        <div class="text-body2 text-grey-8 q-mt-sm" role="alert">{{ error }}</div>
        <q-btn unelevated color="primary" no-caps label="Keep shopping" class="q-mt-lg" :to="{ name: 'shop-home' }" />
      </q-card-section>
    </q-card>

    <q-card v-else-if="done" flat bordered class="q-mx-auto sf-review-card">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_reviews" color="positive" size="56px" />
        <div class="text-h6 text-weight-bold q-mt-md">Thank You For Your Review</div>
        <div class="text-body2 text-grey-8 q-mt-sm">{{ doneMessage }}</div>
        <q-btn unelevated color="primary" no-caps label="Keep shopping" class="q-mt-lg" :to="{ name: 'shop-home' }" />
      </q-card-section>
    </q-card>

    <div v-else-if="order" class="q-mx-auto sf-review-card">
      <h1 class="text-h5 text-weight-bold q-mt-none q-mb-xs">Review your purchase</h1>
      <div class="text-body2 text-grey-8 q-mb-md">
        {{ order.firstName ? `Hi ${order.firstName}, how` : 'How' }} did you like the items from order {{ order.orderNumber }}?
        Rate the ones you want to review.
      </div>

      <q-form @submit.prevent="submit">
        <q-card flat bordered class="q-mb-md">
          <q-card-section>
            <q-input
              v-model="displayName"
              dense
              outlined
              label="Display name *"
              maxlength="200"
              hint="Shown with your reviews."
              :rules="[(v) => !!(v && v.trim()) || 'Display name is required']"
            />
          </q-card-section>
        </q-card>

        <div v-if="!order.items.length" class="text-body2 text-grey-7 q-mb-md">There is nothing to review on this order.</div>

        <q-card v-for="item in order.items" :key="item.productId" flat bordered class="q-mb-md">
          <q-card-section class="row no-wrap q-col-gutter-md">
            <div class="col-auto">
              <img v-if="item.imageUrl" :src="$media(item.imageUrl)" :alt="item.name" class="sf-review-thumb">
              <div v-else class="sf-review-thumb flex flex-center bg-grey-2"><q-icon name="o_image" color="grey-5" size="32px" /></div>
            </div>
            <div class="col">
              <div class="text-subtitle1 text-weight-medium">{{ item.name }}</div>
              <div v-if="item.alreadyReviewed" class="text-body2 text-positive q-mt-xs">
                <q-icon name="o_check_circle" /> Already reviewed — thank you!
              </div>
              <template v-else>
                <div class="row items-center q-gutter-sm q-my-xs">
                  <span class="text-body2">Your rating</span>
                  <q-rating v-model="entries[item.productId].rating" size="26px" color="amber" icon="mdi-star-outline" icon-selected="mdi-star" />
                  <q-btn v-if="entries[item.productId].rating" flat dense no-caps size="sm" label="Clear" @click="entries[item.productId].rating = 0" />
                </div>
                <template v-if="entries[item.productId].rating">
                  <q-input v-model="entries[item.productId].title" dense outlined label="Title" maxlength="200" class="q-mb-sm" />
                  <q-input v-model="entries[item.productId].body" dense outlined type="textarea" autogrow label="Your review" maxlength="4000" />
                </template>
              </template>
            </div>
          </q-card-section>
        </q-card>

        <div v-if="formError" class="text-negative text-body2 q-mb-sm" role="alert">{{ formError }}</div>
        <q-btn
          v-if="reviewable.length"
          type="submit"
          unelevated
          color="primary"
          no-caps
          label="Submit Reviews"
          :loading="saving"
        />
      </q-form>
    </div>
  </q-page>
</template>

<script setup>
/*
 * Review-request email page (PHP followup review form → /followup-review): rate and review the items of an order,
 * no sign-in (the link carries a signed token). Saved reviews follow the store's approval setting.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { followupLinkApi } from 'modules/storefront/api'
import { getApiErrorMessage } from 'services/api'

const route = useRoute()
const token = String(route.query.token || '')

const loading = ref(true)
const error = ref('')
const order = ref(null)
const displayName = ref('')
const entries = reactive({})
const saving = ref(false)
const formError = ref('')
const done = ref(false)
const doneMessage = ref('')

const reviewable = computed(() => (order.value?.items || []).filter((i) => !i.alreadyReviewed))

onMounted(async () => {
  try {
    const dto = await followupLinkApi.reviewOrder(token)
    for (const item of dto.items || []) entries[item.productId] = { rating: 0, title: '', body: '' }
    displayName.value = dto.firstName || ''
    order.value = dto
  } catch (e) {
    error.value = getApiErrorMessage(e) || 'This review link is invalid or has expired.'
  } finally {
    loading.value = false
  }
})

async function submit () {
  formError.value = ''
  const reviews = reviewable.value
    .filter((i) => entries[i.productId].rating > 0)
    .map((i) => ({
      productId: i.productId,
      rating: entries[i.productId].rating,
      title: entries[i.productId].title.trim() || null,
      body: entries[i.productId].body.trim() || null
    }))
  if (!displayName.value.trim()) { formError.value = 'Please enter a display name.'; return }
  if (!reviews.length) { formError.value = 'Rate at least one item to submit a review.'; return }

  saving.value = true
  try {
    const result = await followupLinkApi.submitReviews({ token, displayName: displayName.value.trim(), reviews })
    doneMessage.value = result?.saved
      ? `${result.saved} review${result.saved === 1 ? '' : 's'} received. Reviews may appear on the site after a quick check.`
      : 'These items were already reviewed.'
    done.value = true
  } catch (e) {
    formError.value = getApiErrorMessage(e)
  } finally {
    saving.value = false
  }
}
</script>

<style scoped>
.sf-review-card {
  max-width: 760px;
}

.sf-review-thumb {
  width: 80px;
  height: 80px;
  object-fit: contain;
  border-radius: 4px;
}
</style>
