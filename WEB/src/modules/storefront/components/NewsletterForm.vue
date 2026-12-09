<template>
  <div class="sf-newsletter-form">
    <q-form v-if="!subscribed" class="row no-wrap items-start q-gutter-sm" @submit.prevent="onSubmit">
      <q-input
        v-model="email"
        type="email"
        dense
        outlined
        bg-color="white"
        :dark="false"
        placeholder="Enter Email"
        class="col"
        :rules="emailRules"
        lazy-rules
        hide-bottom-space
      />
      <q-btn
        type="submit"
        class="bg-24"
        padding="8px 20px"
        unelevated
        no-caps
        :loading="loading"
        :label="compact ? 'Join' : 'Subscribe'"
      />
    </q-form>

    <div v-else class="row items-center text-positive">
      <q-icon name="o_check_circle" size="20px" class="q-mr-sm" />
      <span>{{ message }}</span>
    </div>

    <div v-if="notice" class="text-caption q-mt-xs" :class="compact ? 'text-grey-5' : 'text-grey-7'">
      {{ notice }}
    </div>
  </div>
</template>

<script setup>
/*
 * Newsletter sign-up (WO-109 footer / WO-110 strip): posts to POST /api/newsletter/subscribe (WO-56), which
 * saves the address (admin → CMS → Newsletter) and is idempotent. Every failure is shown as an error: the old
 * "coming soon" soft success hid a down or unreachable API behind a thank-you message.
 */
import { ref } from 'vue'
import { newsletterApi } from 'modules/storefront/api'
import { getApiErrorCode, getApiErrorMessage, ApiErrorCodes } from 'services/api'

const props = defineProps({ compact: { type: Boolean, default: false } })

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const emailRules = [
  (v) => !!(v || '').trim() || 'Enter your email',
  (v) => EMAIL_RE.test((v || '').trim()) || 'Enter a valid email address'
]

const email = ref('')
const loading = ref(false)
const subscribed = ref(false)
const message = ref('')
const notice = ref('')

async function onSubmit () {
  loading.value = true
  notice.value = ''
  try {
    const result = await newsletterApi.subscribe(email.value.trim(), props.compact ? 'footer' : 'home')
    subscribed.value = true
    // e.g. "Thanks for subscribing!" or "You're already subscribed to our newsletter."
    message.value = result?.message || 'Thanks for subscribing!'
  } catch (e) {
    notice.value = getApiErrorCode(e) === ApiErrorCodes.VALIDATION
      ? getApiErrorMessage(e)
      : 'Could not subscribe right now. Please try again later.'
  } finally {
    loading.value = false
  }
}
</script>
