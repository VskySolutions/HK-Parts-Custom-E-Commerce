/*
 * useLayoutList — server-paged list state shared by the Layout list pages (AppDataTable @request).
 * `load(params)` receives { page, pageSize, search, sortBy, sortDescending } and returns a
 * PaginatedList or array.
 */
import { ref } from 'vue'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { pageItems } from 'modules/layout/api'

export function useLayoutList (load, { rowsPerPage = 10 } = {}) {
  const notify = useNotify()
  const rows = ref([])
  const loading = ref(false)
  const search = ref('')
  const pagination = ref({ page: 1, rowsPerPage, rowsNumber: 0 })

  async function fetch (props) {
    const p = props?.pagination || pagination.value
    loading.value = true
    try {
      const result = await load({
        page: p.page,
        pageSize: p.rowsPerPage,
        search: search.value || undefined,
        sortBy: p.sortBy || undefined,
        sortDescending: !!p.descending
      })
      const { items, total } = pageItems(result)
      rows.value = items
      pagination.value = { ...p, rowsNumber: total }
    } catch (err) {
      rows.value = []
      pagination.value = { ...p, rowsNumber: 0 }
      notify.error(getApiErrorMessage(err))
    } finally {
      loading.value = false
    }
  }

  function onRequest (props) { fetch(props) }
  function reload () { return fetch({ pagination: { ...pagination.value, page: 1 } }) }
  function refresh () { return fetch() }

  return { rows, loading, search, pagination, fetch, onRequest, reload, refresh }
}
