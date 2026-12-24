<template>
  <q-card flat bordered class="cms-media-card full-height column">
    <component :is="link.external ? 'a' : 'router-link'" v-bind="linkAttrs" class="cms-media-card__img">
      <div v-if="date" class="cms-media-card__date">
        <div class="cms-media-card__month">{{ date.month }}</div>
        <div class="cms-media-card__day">{{ date.day }}</div>
      </div>
      <img v-if="thumb" :src="thumb" :alt="entry.imageAlt || entry.name">
      <div v-else class="cms-media-card__icon"><q-icon :name="entry.documentUrl && !entry.url ? 'o_cloud_download' : 'o_article'" size="320px" /></div>
    </component>
    <q-card-section class="col">
      <h4 class="cms-media-card__title">
        <component :is="link.external ? 'a' : 'router-link'" v-bind="linkAttrs">{{ entry.name }}</component>
      </h4>
      <div class="text-body2 text-grey-8">{{ summary }}</div>
    </q-card-section>
    <q-card-section class="q-pt-none">
      <component :is="link.external ? 'a' : 'router-link'" v-bind="linkAttrs" class="cms-media-card__more">Read More</component>
    </q-card-section>
  </q-card>
</template>

<script setup>
/* One Media Center entry as a card — PHP latest-media / media list "brick": links to the external URL
   (new tab), else the document download, else the on-site article page. An entry with Component Relations
   or linked products always opens its article page: that is where they show (it keeps a button to the URL / document). */
import { computed } from 'vue'
import { mediaUrl } from 'services/api'
import { youtubeId } from 'modules/storefront/layout-api'

const props = defineProps({ entry: { type: Object, required: true } })

const link = computed(() => {
  const e = props.entry
  const article = { external: false, to: { name: 'shop-media-detail', params: { slug: e.slug || e.id } } }
  if (e.slug && (e.related?.length || e.products?.length)) return article
  if (e.url) return { external: true, href: e.url }
  if (e.documentUrl) return { external: true, href: mediaUrl(e.documentUrl) }
  return article
})
const linkAttrs = computed(() => link.value.external
  ? { href: link.value.href, target: '_blank', rel: 'noopener' }
  : { to: link.value.to })

const thumb = computed(() => {
  if (props.entry.imageUrl) return mediaUrl(props.entry.imageUrl)
  const yt = youtubeId(props.entry.videoUrl)
  return yt ? `https://img.youtube.com/vi/${yt}/mqdefault.jpg` : null
})

const date = computed(() => {
  if (!props.entry.date) return null
  const d = new Date(props.entry.date)
  if (isNaN(d)) return null
  return { month: d.toLocaleString('en-US', { month: 'short' }), day: String(d.getDate()).padStart(2, '0') }
})

const summary = computed(() => {
  const text = (props.entry.summary || props.entry.body || '').replace(/<[^>]*>/g, ' ').replace(/&nbsp;/g, ' ').replace(/&amp;/g, '&').replace(/\s+/g, ' ').trim()
  if (text.length <= 155) return text
  const cut = text.slice(0, 155)
  return cut.slice(0, cut.lastIndexOf(' ')) + '...'
})
</script>

<style scoped lang="scss">
.cms-media-card__img {
  position: relative; display: block; aspect-ratio: 16 / 9; overflow: hidden; background: #f2f2f2;
  img { width: 100%; height: 100%; object-fit: cover; display: block; }
}
.cms-media-card__icon { height: 100%; display: flex; align-items: center; justify-content: center; color: #999; }
.cms-media-card__date {
  position: absolute; top: 10px; left: 10px; z-index: 1;
  background: var(--sf-accent); color: #fff; text-align: center; padding: 4px 10px; line-height: 1.1;
}
.cms-media-card__month { font-size: 12px; text-transform: uppercase; }
.cms-media-card__day { font-size: 20px; font-weight: 700; }
.cms-media-card__title { margin: 0 0 8px; font-size: 17px; font-weight: 700; line-height: 1.3; a { color: inherit; text-decoration: none; } }
.cms-media-card__more { font-weight: 600; color: var(--sf-accent); text-decoration: none; }
</style>
