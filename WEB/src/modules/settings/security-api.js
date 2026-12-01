/*
 * Security API (PHP /echo/firewall): admin two-factor settings + trusted IP list.
 *
 *   GET/PUT /api/admin/security/settings          { twoFactorEnabled, validDays }
 *   GET     /api/admin/security/trusted-ips        -> TrustedIpDto[]
 *   POST    /api/admin/security/trusted-ips        { ipAddress, validDays|null, note }
 *   DELETE  /api/admin/security/trusted-ips/:id
 *   GET     /api/admin/security/my-ip              -> { ipAddress }
 */
import { api, unwrap } from 'services/api'

const BASE = '/api/admin/security'

export const securityApi = {
  getSettings () {
    return api.get(`${BASE}/settings`).then(unwrap)
  },
  updateSettings (payload) {
    return api.put(`${BASE}/settings`, payload).then(unwrap)
  },
  listTrustedIps () {
    return api.get(`${BASE}/trusted-ips`).then(unwrap)
  },
  addTrustedIp (payload) {
    return api.post(`${BASE}/trusted-ips`, payload).then(unwrap)
  },
  removeTrustedIp (id) {
    return api.delete(`${BASE}/trusted-ips/${id}`).then(unwrap)
  },
  myIp () {
    return api.get(`${BASE}/my-ip`).then(unwrap)
  }
}

export default securityApi
