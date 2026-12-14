<template>
  <!-- v2 checkbox: the visible "I'm not a robot" box (PHP NoCaptcha::display()). v2 invisible / v3 render nothing. -->
  <div v-if="mode === 'checkbox'" class="recaptcha-box">
    <div ref="host" />
    <div v-if="error" class="text-negative text-caption q-mt-xs">{{ error }}</div>
  </div>
  <div v-else-if="mode === 'invisible'" ref="host" />
</template>

<script setup>
/*
 * reCAPTCHA for one storefront form (form type = a key of the public config's perFormSettings, e.g. 'comment').
 * Follows the admin reCAPTCHA settings: nothing when the form is not protected or no site key is set;
 * v2 checkbox → renders Google's widget here; v2 invisible → an invisible widget run on submit; v3 → a scored
 * token. Call the exposed getToken() on submit: it resolves to the token, or null when the form is not
 * protected, and throws a message when the v2 box was not ticked.
 */
import { ref, onMounted, onBeforeUnmount, nextTick } from 'vue'
import { useRecaptcha } from 'modules/storefront/composables/useRecaptcha'

const props = defineProps({
  formType: { type: String, required: true }
})

const { ensureConfig, getToken: getV3Token } = useRecaptcha()
const host = ref(null)
const mode = ref(null) // null | 'checkbox' | 'invisible' | 'v3'
const error = ref('')
let widgetId = null
let pendingResolve = null
let siteKey = null

// One loader for the v2 (explicit render) script.
let explicitScript = null
function loadExplicitScript () {
  if (window.grecaptcha && window.grecaptcha.render) return Promise.resolve()
  if (!explicitScript) {
    explicitScript = new Promise((resolve) => {
      const cb = '__recaptchaExplicitLoaded'
      window[cb] = () => resolve()
      const s = document.createElement('script')
      s.src = `https://www.google.com/recaptcha/api.js?onload=${cb}&render=explicit`
      s.async = true
      s.defer = true
      s.onerror = () => resolve()
      document.head.appendChild(s)
    })
  }
  return explicitScript
}

function isOn (cfg) {
  return !!(cfg && cfg.siteKey && cfg.perFormSettings && cfg.perFormSettings[props.formType])
}

function versionOf (cfg) {
  const v = cfg.version
  if (v === 'V3' || v === 2) return 'v3'
  if (v === 'V2Invisible' || v === 1) return 'invisible'
  return 'checkbox'
}

onMounted(async () => {
  const cfg = await ensureConfig()
  if (!isOn(cfg)) return
  siteKey = cfg.siteKey
  mode.value = versionOf(cfg)
  if (mode.value === 'v3') return
  await loadExplicitScript()
  await nextTick()
  const g = window.grecaptcha
  if (!g || !g.render || !host.value) return
  g.ready(() => {
    widgetId = g.render(host.value, {
      sitekey: siteKey,
      size: mode.value === 'invisible' ? 'invisible' : 'normal',
      callback: (token) => {
        error.value = ''
        if (pendingResolve) { pendingResolve(token); pendingResolve = null }
      },
      'expired-callback': () => { if (mode.value === 'checkbox') error.value = 'The check expired, please tick the box again.' }
    })
  })
})

onBeforeUnmount(() => { pendingResolve = null })

async function getToken () {
  if (!mode.value) return null
  if (mode.value === 'v3') return getV3Token(props.formType)
  const g = window.grecaptcha
  if (!g || widgetId === null) return null // Google unreachable: the server's fail behaviour decides
  if (mode.value === 'checkbox') {
    const token = g.getResponse(widgetId)
    if (!token) {
      error.value = 'Please tick "I\'m not a robot".'
      throw new Error(error.value)
    }
    return token
  }
  // v2 invisible: run the challenge and wait for its callback.
  return new Promise((resolve) => {
    pendingResolve = resolve
    g.execute(widgetId)
  })
}

function reset () {
  error.value = ''
  if (widgetId !== null && window.grecaptcha && window.grecaptcha.reset) window.grecaptcha.reset(widgetId)
}

defineExpose({ getToken, reset })
</script>
