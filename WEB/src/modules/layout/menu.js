/*
 * Layout menu store: the active components (Media, Features, Testimonials …) shown as items in the
 * admin "Layout" menu group between CTAs and Widgets — mirroring the PHP nav, which listed
 * components dynamically. Loaded once after sign-in; Manage Components calls refresh() on change.
 */
import { defineStore } from 'pinia'
import { componentApi } from 'modules/layout/api'

export const useLayoutMenuStore = defineStore('layoutMenu', {
  state: () => ({ items: [], loaded: false, loading: false }),
  actions: {
    async load () {
      if (this.loaded || this.loading) return
      await this.refresh()
    },
    async refresh () {
      this.loading = true
      try {
        this.items = await componentApi.menu()
        this.loaded = true
      } catch {
        // Not fatal: the menu just shows the static Layout items.
      } finally {
        this.loading = false
      }
    }
  }
})
