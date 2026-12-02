/*
 * Layout → Blocks on the storefront (PHP LayoutCache::cmsBlock). Blocks are fetched by alias, batched
 * across components mounted in the same tick, and cached for the session: one request serves the
 * footer, checkout and any page that shows a block.
 */
import { reactive } from 'vue'
import { layoutApi } from 'modules/storefront/layout-api'

// alias → block | null (null = asked for, not active / not found). Absent = never requested.
const cache = reactive({})
let queue = new Set()
let pending = null

function flush () {
  const aliases = [...queue]
  queue = new Set()
  pending = null
  return layoutApi.blocks(aliases)
    .then((rows) => {
      const found = new Map((rows || []).map((b) => [b.alias, b]))
      aliases.forEach((a) => { cache[a] = found.get(a) || null })
    })
    .catch(() => { aliases.forEach((a) => { if (!(a in cache)) cache[a] = null }) })
}

/** Requests the given aliases (no-op for ones already cached). Resolves when they are loaded. */
export function loadBlocks (aliases) {
  const missing = aliases.filter((a) => a && !(a in cache))
  if (!missing.length) return Promise.resolve()
  missing.forEach((a) => queue.add(a))
  if (!pending) pending = Promise.resolve().then(flush)
  return pending
}

export function useCmsBlocks (aliases = []) {
  if (aliases.length) loadBlocks(aliases)
  return {
    blocks: cache,
    /** The active block for an alias, or null while loading / when missing. */
    block: (alias) => cache[alias] || null,
    /** True once the alias has been looked up (found or not). */
    resolved: (alias) => alias in cache,
    loadBlocks
  }
}
