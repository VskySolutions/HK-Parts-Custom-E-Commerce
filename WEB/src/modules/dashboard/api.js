/* Admin home dashboard API layer (PHP /echo/dashboard). */
import { api, unwrap } from 'services/api'

export const dashboardApi = {
  get () { return api.get('/api/admin/dashboard').then(unwrap) }
}

export default dashboardApi
