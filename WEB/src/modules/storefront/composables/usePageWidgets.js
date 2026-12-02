/*
 * Layout → Widgets placed on a CMS page (PHP widgets.blade include per location). One request per page
 * slug, shared by every CmsWidgets area on the page; cached for the session.
 */
import { ref, watch, unref } from 'vue'
import { layoutApi } from 'modules/storefront/layout-api'

const cache = new Map() // slug → Promise<widget[]>

export function fetchPageWidgets (slug) {
  if (!slug) return Promise.resolve([])
  if (!cache.has(slug)) {
    cache.set(slug, layoutApi.widgets(slug).then((r) => (Array.isArray(r) ? r : [])).catch(() => {
      cache.delete(slug)
      return []
    }))
  }
  return cache.get(slug)
}

/** Reactive widgets for a page slug (ref or string), optionally narrowed to one location. */
export function usePageWidgets (slugRef, location = null) {
  const widgets = ref([])
  watch(() => unref(slugRef), async (slug) => {
    const all = await fetchPageWidgets(slug)
    if (slug !== unref(slugRef)) return
    widgets.value = location ? all.filter((w) => (w.location || 'after_content') === location) : all
  }, { immediate: true })
  return { widgets }
}
