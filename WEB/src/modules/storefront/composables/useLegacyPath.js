/*
 * Old-URL handling for the storefront: a path the router has no page for is looked up on the API
 * (URL redirects, renamed PHP paths, then CMS page / category / product / brand slugs, like the PHP site's
 * catch-all route) and the visitor is moved there. Old links in search engines and bookmarks keep working.
 */
import { useRoute, useRouter } from 'vue-router'
import { storefrontApi } from 'modules/storefront/api'

export function useLegacyPath () {
  const route = useRoute()
  const router = useRouter()

  /** Moves to the new URL for `path` and returns true, or returns false when the path is unknown. */
  async function redirectLegacyPath (path) {
    let result
    try {
      result = await storefrontApi.resolvePath(path)
    } catch {
      return false
    }
    const target = (result?.url || '').trim()
    if (!target) return false
    if (result.isExternal) {
      window.location.replace(target)
      return true
    }
    const to = router.resolve(target)
    // Never bounce back to the page that asked (would loop).
    const trim = (p) => p.replace(/\/+$/, '')
    if (trim(to.path) === trim(route.path)) return false
    // Keep the visitor's query (utm tags etc.) unless the target brings its own.
    const query = Object.keys(to.query).length ? to.query : route.query
    router.replace({ path: to.path, query, hash: to.hash || route.hash })
    return true
  }

  return { redirectLegacyPath }
}
