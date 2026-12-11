<template>
  <div class="sf-newsletter-form" :class="{ 'sf-newsletter-form--band': isBand }">
    <q-form v-if="!subscribed" class="row no-wrap items-start" :class="isBand ? 'sf-newsletter-form__row' : 'q-gutter-sm'" @submit.prevent="onSubmit">
      <q-input
        v-model="email"
        type="email"
        dense
        :outlined="!isBand"
        :square="isBand"
        :borderless="isBand"
        bg-color="white"
        :dark="false"
        placeholder="Enter Email"
        class="col sf-newsletter-form__input"
        :rules="emailRules"
        lazy-rules
        hide-bottom-space
      />
      <q-btn
        type="submit"
        :class="isBand ? 'sf-newsletter-form__btn' : 'bg-24'"
        :padding="isBand ? '0 14px' : '8px 20px'"
        unelevated
        :square="isBand"
        :no-caps="!isBand"
        :loading="loading"
        :label="isBand ? 'Subscribe' : (compact ? 'Join' : 'Subscribe')"
      />
    </q-form>

    <div v-else class="row items-center" :class="isBand ? 'text-white' : 'text-positive'">
      <q-icon name="o_check_circle" size="20px" class="q-mr-sm" />
      <span>{{ message }}</span>
    </div>

    <div v-if="notice" class="text-caption q-mt-xs" :class="isBand || compact ? 'text-grey-5' : 'text-grey-7'">
      {{ notice }}
    </div>
  </div>
</template>

<script setup>
/*
 * Newsletter sign-up (footer band / WO-110 strip): posts to POST /api/newsletter/subscribe (WO-56), which
 * saves the address (admin → CMS → Newsletter), sends the "Newsletter Welcome" email template and is
 * idempotent. Sends a reCAPTCHA token when the admin protects the Newsletter form (otherwise the API
 * rejects the sign-up). Every failure is shown as an error.
 */
import { ref, computed } from 'vue'
import { newsletterApi } from 'modules/storefront/api'
import { useRecaptcha } from 'modules/storefront/composables/useRecaptcha'
import { getApiErrorCode, getApiErrorMessage, ApiErrorCodes } from 'services/api'

const props = defineProps({
  compact: { type: Boolean, default: false },
  // 'band' = the PHP-style footer band (white input + red SUBSCRIBE + button).
  variant: { type: String, default: 'default' },
  // Recorded on the subscriber row, shown in admin → Newsletter.
  source: { type: String, default: '' }
})

const isBand = computed(() => props.variant === 'band')
const { getToken } = useRecaptcha()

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
    const recaptchaToken = await getToken('newsletter')
    const source = props.source || (props.compact ? 'footer' : 'home')
    const result = await newsletterApi.subscribe(email.value.trim(), source, recaptchaToken)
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
