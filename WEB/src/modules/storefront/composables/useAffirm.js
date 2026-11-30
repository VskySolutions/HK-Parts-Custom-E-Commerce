/*
 * Affirm: loads affirm.js for the store's public key and opens the checkout in a modal. Resolves with the checkout token,
 * or null when the buyer closes it without finishing.
 */
let loadedFor = null
let loading = null

// The queue Affirm's own snippet installs: calls made before affirm.js is ready are replayed by it.
function affirmStub () {
  const b = {}
  const queue = (name, method) => function () { b[name]._.push([method, arguments]) }
  b.checkout = queue('checkout', 'set')
  b.checkout._ = []
  b.ui = { _: [], ready: queue('ui', 'ready') }
  b._ = []
  b.jsReady = function () { b._.push(['ready', arguments]) }
  for (const m of ['set', 'add', 'save', 'post', 'open', 'empty', 'reset', 'on', 'off', 'trigger', 'ready', 'setProduct']) b.checkout[m] = queue('checkout', m)
  for (const m of ['get', 'token', 'url', 'items']) b.checkout[m] = () => {}
  return b
}

function loadAffirm (publicKey, scriptUrl) {
  const key = publicKey + '|' + scriptUrl
  if (loadedFor === key && window.affirm?.checkout) return Promise.resolve()
  if (!loading) {
    loading = new Promise((resolve, reject) => {
      window._affirm_config = { public_api_key: publicKey }
      if (!window.affirm) window.affirm = affirmStub()
      const s = document.createElement('script')
      s.src = scriptUrl
      s.async = true
      s.onload = () => { loadedFor = key; resolve() }
      s.onerror = () => reject(new Error('Could not load Affirm. Check your connection and try again.'))
      document.head.appendChild(s)
    }).finally(() => { loading = null })
  }
  return loading
}

export async function openAffirm ({ keyId, data }, returnUrls) {
  await loadAffirm(keyId, data.scriptUrl)
  if (!window.affirm) throw new Error('Could not load Affirm. Please try again.')
  const checkout = JSON.parse(data.checkout)
  checkout.merchant.user_confirmation_url ||= returnUrls.confirm
  checkout.merchant.user_cancel_url ||= returnUrls.cancel
  return new Promise((resolve) => {
    window.affirm.ui.ready(() => {
      window.affirm.checkout(checkout)
      window.affirm.checkout.open({
        onSuccess: (r) => resolve(r?.checkout_token || null),
        onFail: () => resolve(null)
      })
    })
  })
}
