<template>
  <!-- eslint-disable-next-line vue/no-v-html -->
  <component :is="tag" class="storefront-rich-text" v-html="safeHtml" @click="onClick" />
</template>

<script setup>
/*
 * Admin-authored HTML from the Layout content (block bodies, captions, overlay bodies): sanitised,
 * /uploads/ media pointed at the API origin, and same-site links (including PHP-era paths such as
 * /about-us or /shipping) opened through the SPA router instead of a full page load.
 */
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { sanitizeCmsHtml } from 'modules/storefront/catalog-cms-api'
import { absolutizeMedia, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'

const props = defineProps({
  html: { type: String, default: '' },
  tag: { type: String, default: 'div' }
})

const router = useRouter()
const safeHtml = computed(() => absolutizeMedia(sanitizeCmsHtml(props.html || '')))

function onClick (e) {
  if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return
  const a = e.target.closest && e.target.closest('a[href]')
  if (!a || (a.target && a.target !== '_self')) return
  const href = a.getAttribute('href')
  if (!isInternalUrl(href)) return
  e.preventDefault()
  router.push(siteUrl(href))
}
</script>
