import { ref } from 'vue'
import { anonApi, unwrap } from 'services/api'

/*
 * Hosted card fields of CardPointe and Hosted PCI. Each gateway draws the card inputs in its own iframe and posts back a
 * token (window.postMessage); the store never sees the card number. Messages are accepted only from the gateway's origin
 * and from our own iframe.
 */
const HPCI_ORIGIN = 'https://cc.hostedpci.com'

function useConfig (path) {
  const config = ref(null)
  let pending = null
  function load () {
    if (config.value) return Promise.resolve(config.value)
    if (!pending) {
      pending = anonApi.get(path).then(unwrap).then((c) => c || {}).catch(() => ({})).then((c) => { pending = null; return (config.value = c) })
    }
    return pending
  }
  return { config, load }
}

const cardPointeStore = useConfig('/api/storefront/config/cardpointe')
const hostedPciStore = useConfig('/api/storefront/config/hostedpci')

// CardPointe: the tokenizer posts JSON { message: token, validationError } each time the card changes.
export function useCardPointePayment () {
  const frame = ref(null)
  const token = ref('')
  const error = ref('')

  function onMessage (e) {
    const url = cardPointeStore.config.value?.tokenizerUrl
    if (!url || e.origin !== new URL(url).origin || !frame.value || e.source !== frame.value.contentWindow) return
    let data = e.data
    try { if (typeof data === 'string') data = JSON.parse(data) } catch (err) { return }
    token.value = data?.message || data?.token || ''
    error.value = token.value ? '' : (data?.validationError || data?.errorMessage || '')
  }
  function reset () { token.value = ''; error.value = '' }

  return { config: cardPointeStore.config, load: cardPointeStore.load, frame, token, error, onMessage, reset }
}

// Hosted PCI: ask the frame to map the card ("mapcc-url=…"); it answers with a query string.
export function useHostedPciPayment () {
  const frame = ref(null)

  function frameUrl () {
    const c = hostedPciStore.config.value
    if (!c?.configured) return null
    return HPCI_ORIGIN + '/iSynSApp/showPxyPage!ccFrame.action?' + new URLSearchParams({
      pgmode1: 'prod',
      locationName: c.location,
      sid: c.siteId,
      reportCCType: 'Y',
      reportCCDigits: 'N',
      reportCVVDigits: 'N',
      fullParentHost: window.location.origin,
      fullParentQStr: window.location.pathname
    }).toString()
  }

  /*
   * The frame's page is the Hosted PCI template set up for the location, so its look is not ours to set. Its
   * "changestyle" message (hpci-cciframe-1.0.js sendHPCIChangeStyleMsg) restyles the two card inputs to match the
   * checkout's outlined fields. ccNum / ccCVV are the ids of the standard template; a custom template without them
   * just ignores the messages.
   */
  const INPUT_STYLE = {
    boxSizing: 'border-box',
    height: '40px',
    padding: '0 12px',
    border: '1px solid #c2c2c2',
    borderRadius: '4px',
    fontSize: '14px',
    color: '#1d1d1d',
    outline: 'none'
  }
  const INPUT_WIDTH = { ccNum: '260px', ccCVV: '110px' }

  function styleFrame () {
    const target = frame.value?.contentWindow
    if (!target) return
    for (const id of Object.keys(INPUT_WIDTH)) {
      for (const [prop, value] of Object.entries({ ...INPUT_STYLE, width: INPUT_WIDTH[id] })) {
        const msg = 'msgCmd=changestyle&elementId=' + encodeURIComponent(id) +
          '&propName=' + encodeURIComponent(prop) + '&propValue=' + encodeURIComponent(value)
        target.postMessage(msg, HPCI_ORIGIN)
      }
    }
  }

  function tokenize () {
    return new Promise((resolve, reject) => {
      const target = frame.value?.contentWindow
      if (!target) { reject(new Error('The card form is still loading. Please try again.')); return }
      function done (fn, value) {
        clearTimeout(timer)
        window.removeEventListener('message', onMessage)
        fn(value)
      }
      function onMessage (e) {
        if (e.origin !== HPCI_ORIGIN || e.source !== target || typeof e.data !== 'string') return
        const p = new URLSearchParams(e.data)
        // Key-press and card-type reports carry hpciRespMode; only the mapping answer is wanted.
        if (p.get('hpciRespMode') || !p.has('hpciStatus')) return
        if (p.get('hpciStatus') === 'success' && p.get('hpciCC')) {
          done(resolve, { cc: p.get('hpciCC'), cvv: p.get('hpciCVV') })
        } else {
          done(reject, new Error(p.get('hpciErrMsg') || 'Please check your card details and try again.'))
        }
      }
      const timer = setTimeout(() => done(reject, new Error('The card form did not answer. Please try again.')), 20000)
      window.addEventListener('message', onMessage)
      target.postMessage('mapcc-url=' + encodeURIComponent(window.location.href), HPCI_ORIGIN)
    })
  }

  return { config: hostedPciStore.config, load: hostedPciStore.load, frame, frameUrl, styleFrame, tokenize }
}
