import { api, unwrap, qsSerializer } from 'services/api'

const SEO = '/api/admin/seo'
const REDIRECTS = `${SEO}/redirects`

// SEO admin: robots.txt editor + sitemap status/refresh (WO-57). Schema markup is automatic (no config).
export const seoApi = {
  getSettings () { return api.get(`${SEO}/settings`).then(unwrap) },
  updateRobots (content) { return api.put(`${SEO}/robots`, { content }).then(unwrap) },
  sitemapStatus () { return api.get(`${SEO}/sitemap/status`).then(unwrap) },
  refreshSitemap () { return api.post(`${SEO}/sitemap/refresh`).then(unwrap) }
}

// URL redirects: old site paths (PHP slug redirects) → new URL.
export const redirectApi = {
  list (params = {}) { return api.get(REDIRECTS, { params, paramsSerializer: qsSerializer }).then(unwrap) },
  create (payload) { return api.post(REDIRECTS, payload).then(unwrap) },
  update (id, payload) { return api.put(`${REDIRECTS}/${id}`, payload).then(unwrap) },
  remove (id) { return api.delete(`${REDIRECTS}/${id}`).then(unwrap) },
  // Where a path would send a visitor right now; rejects with 404 when nothing matches.
  test (path) { return api.get(`${REDIRECTS}/test`, { params: { path } }).then(unwrap) }
}
