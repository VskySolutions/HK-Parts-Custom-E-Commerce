<template>
  <q-carousel
    v-if="panels.length"
    v-model="slide"
    animated
    infinite
    swipeable
    :navigation="panels.length > 1"
    :autoplay="panels.length > 1 ? 7000 : false"
    transition-prev="fade"
    transition-next="fade"
    class="cms-panels"
    :height="$q.screen.lt.sm ? '320px' : '520px'"
  >
    <q-carousel-slide
      v-for="(p, i) in panels"
      :key="p.id"
      :name="i"
      class="cms-panel q-pa-none"
      :class="p.cssClass"
      :img-src="p.imageUrl ? $media(p.imageUrl) : undefined"
    >
      <div v-if="p.embed" class="cms-panel__embed"><CmsHtml :html="p.embed" /></div>
      <div class="cms-panel__hold">
        <div class="cms-panel__caption">
          <CmsHtml v-if="p.caption" :html="p.caption" />
          <a
            v-if="p.url"
            class="cms-panel__btn"
            :href="siteUrl(p.url)"
            :target="p.urlTarget || undefined"
            @click="onClick(p, $event)"
          >{{ p.urlLabel || 'Learn More' }}</a>
        </div>
      </div>
    </q-carousel-slide>
  </q-carousel>
</template>

<script setup>
/*
 * Layout → Marketing Panels as the PHP home flexslider (layouts/includes/marketing-flexslider): active,
 * in-window panels in order, each a full-width background image with its caption and button
 * (url_label, else "Learn More"). Emits whether any panel exists so the page can choose its fallback.
 */
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { layoutApi, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'
import CmsHtml from './CmsHtml.vue'

const emit = defineEmits(['loaded'])
const router = useRouter()
const panels = ref([])
const slide = ref(0)

onMounted(async () => {
  try {
    const rows = await layoutApi.marketingPanels()
    panels.value = Array.isArray(rows) ? rows : []
  } catch {
    panels.value = []
  }
  emit('loaded', panels.value.length)
})

function onClick (p, e) {
  const href = siteUrl(p.url)
  if ((p.urlTarget && p.urlTarget !== '_self') || !isInternalUrl(href)) return
  e.preventDefault()
  router.push(href)
}
</script>

<style scoped lang="scss">
.cms-panels { background: #111; }
.cms-panel { background-size: cover; background-position: center; }
.cms-panel__hold { position: absolute; inset: 0; display: flex; align-items: center; background: linear-gradient(90deg, rgba(0, 0, 0, 0.6), rgba(0, 0, 0, 0.1)); }
.cms-panel__caption {
  max-width: 1200px; width: 100%; margin: 0 auto; padding: 0 32px; color: #fff;
  :deep(h2), :deep(h3) { color: #fff; font-weight: 800; margin: 0 0 8px; line-height: 1.15; }
  :deep(h2) { font-size: clamp(26px, 4vw, 46px); }
  :deep(h3) { font-size: clamp(22px, 3.2vw, 38px); }
  :deep(p) { font-size: clamp(14px, 1.6vw, 20px); margin: 0 0 18px; }
}
.cms-panel__btn {
  display: inline-block; padding: 12px 28px; background: var(--sf-accent); color: #fff;
  font-weight: 700; text-transform: uppercase; text-decoration: none; letter-spacing: 0.5px;
}
.cms-panel__embed { position: absolute; inset: 0; :deep(iframe), :deep(video) { width: 100%; height: 100%; } }
</style>
