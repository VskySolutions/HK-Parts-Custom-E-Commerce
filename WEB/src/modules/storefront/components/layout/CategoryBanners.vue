<template>
  <q-carousel
    v-if="banners.length"
    v-model="slide"
    animated
    infinite
    swipeable
    :navigation="banners.length > 1"
    :autoplay="banners.length > 1 ? 7000 : false"
    transition-prev="fade"
    transition-next="fade"
    height="auto"
    class="cms-cat-banners q-mb-md"
  >
    <q-carousel-slide
      v-for="(b, i) in banners"
      :key="b.id"
      :name="i"
      class="cms-cat-banner q-pa-none"
      :style="b.image2Url ? { backgroundImage: `url('${mediaUrl(b.image2Url)}')` } : null"
    >
      <div class="cms-cat-banner__shade" />
      <div class="cms-cat-banner__info">
        <img v-if="b.imageUrl" :src="mediaUrl(b.imageUrl)" :alt="b.imageAlt || b.name">
        <CmsHtml v-if="b.summary" :html="b.summary" class="cms-cat-banner__summary" />
        <a v-if="b.url" class="cms-cat-banner__btn" :href="siteUrl(b.url)" :target="b.urlTarget || undefined" @click="onClick(b, $event)">
          {{ b.urlLabel || 'Learn More' }}
        </a>
      </div>
    </q-carousel-slide>
  </q-carousel>
</template>

<script setup>
/*
 * Category Banners component entries attached to a catalog category (PHP Ecommerce/category banners:
 * background image2, logo image, summary, button). Emits the count so the page can drop its own banner
 * image when CMS banners exist, as PHP did. Pass `items` to show already-loaded entries instead.
 */
import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { mediaUrl } from 'services/api'
import { layoutApi, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'
import CmsHtml from './CmsHtml.vue'

const props = defineProps({
  categoryId: { type: String, default: null },
  items: { type: Array, default: null }
})
const emit = defineEmits(['loaded'])
const router = useRouter()
const banners = ref([])
const slide = ref(0)

watch([() => props.categoryId, () => props.items], async ([id, items]) => {
  banners.value = items || []
  slide.value = 0
  if (items) return
  if (!id) { emit('loaded', 0); return }
  try {
    const rows = await layoutApi.entries('category-banners', { productCategoryId: id })
    if (id === props.categoryId) banners.value = Array.isArray(rows) ? rows : []
  } catch { /* no banners */ }
  emit('loaded', banners.value.length)
}, { immediate: true })

function onClick (b, e) {
  const href = siteUrl(b.url)
  if ((b.urlTarget && b.urlTarget !== '_self') || !isInternalUrl(href)) return
  e.preventDefault()
  router.push(href)
}
</script>

<style scoped lang="scss">
.cms-cat-banner { position: relative; min-height: 220px; background: #333 center / cover no-repeat; }
.cms-cat-banner__shade { position: absolute; inset: 0; background: rgba(0, 0, 0, 0.5); }
.cms-cat-banner__info {
  position: relative; min-height: 220px; padding: 24px; color: #fff; text-align: center;
  display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 12px;
  img { max-height: 90px; max-width: 60%; }
}
.cms-cat-banner__summary :deep(*) { color: #fff; }
.cms-cat-banner__btn { padding: 10px 24px; background: var(--sf-accent); color: #fff; font-weight: 700; text-transform: uppercase; text-decoration: none; }
</style>
