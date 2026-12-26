/*
 * Single-store vs multi-store admin mode (Stores.MultiStoreEnabled, default off = PHP parity: one store).
 *
 * In single-store mode the admin edits the one store on "Store Information", and the store pickers on other
 * pages (Inventory, Product, System Settings, Price Rules, Reports, Inquiries, eBay …) are hidden: those pages
 * act on the primary store. Loaded once from GET /api/admin/store-mode and shared across pages.
 */
import { ref, computed } from 'vue'
import { api, unwrap } from 'services/api'

const state = ref(null) // { multiStoreEnabled, primaryStoreId, primaryStoreName }
const asked = ref(false) // a request has finished, successfully or not (so no page waits forever)
let pending = null

export function loadStoreMode (force = false) {
  if (state.value && !force) return Promise.resolve(state.value)
  if (pending && !force) return pending
  pending = api.get('/api/admin/store-mode').then(unwrap)
    .then((dto) => { state.value = dto || { multiStoreEnabled: false }; return state.value })
    // Never remember a failure (e.g. the 401 before login): without primaryStoreId pages would act on the wrong
    // store. Leaving the state empty makes the next page ask again.
    .catch(() => state.value || { multiStoreEnabled: false })
    .finally(() => { pending = null; asked.value = true })
  return pending
}

/** Update the cached mode after the Store Information page switches it (no reload needed). */
export function setStoreMode (patch) {
  state.value = { ...(state.value || {}), ...patch }
}

export function useStoreMode () {
  if (!state.value) loadStoreMode()
  const loaded = computed(() => state.value !== null || asked.value)
  const multiStore = computed(() => state.value?.multiStoreEnabled === true)
  const singleStore = computed(() => !multiStore.value)
  const primaryStoreId = computed(() => state.value?.primaryStoreId || null)

  /** In single-store mode keep only the primary store (or the first one when it is unknown). */
  function visibleStores (stores) {
    const list = Array.isArray(stores) ? stores : []
    if (multiStore.value || list.length <= 1) return list
    const primary = list.find((s) => (s.id ?? s.value) === primaryStoreId.value)
    return primary ? [primary] : list.slice(0, 1)
  }

  return { loaded, multiStore, singleStore, primaryStoreId, visibleStores, ready: () => loadStoreMode() }
}
