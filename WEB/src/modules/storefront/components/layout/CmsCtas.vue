<template>
  <div v-if="ctas.length" class="cms-ctas">
    <component
      :is="c.url ? 'a' : 'div'"
      v-for="c in ctas"
      :key="c.id"
      class="cms-cta"
      :class="c.cssClass && !isIcon(c.cssClass) ? c.cssClass : null"
      :href="c.url ? siteUrl(c.url) : undefined"
      :target="c.urlTarget || undefined"
      @click="onClick(c, $event)"
    >
      <div class="cms-cta__bg" :style="c.imageUrl ? { backgroundImage: `url('${mediaUrl(c.imageUrl)}')` } : null" />
      <div class="cms-cta__shade" />
      <div class="cms-cta__info">
        <div class="cms-cta__icon">
          <img v-if="c.image2Url" :src="mediaUrl(c.image2Url)" :alt="c.image2Alt || ''">
          <q-icon v-else :name="isIcon(c.cssClass) ? faIcon(c.cssClass) : 'fas fa-chevron-right'" size="22px" />
        </div>
        <div class="cms-cta__title">{{ c.title || c.name }}</div>
      </div>
    </component>
  </div>
</template>

<script setup>
/*
 * Layout → CTAs as PHP side CTAs (layouts/includes/ctas + ctaEcom): background image, darkened, with an
 * icon (second image, else the Font Awesome class, else a chevron) and the CTA name. Content pages show
 * the 'left' CTAs linked to the page; category and brand pages show every 'product_left' CTA.
 */
import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { mediaUrl } from 'services/api'
import { layoutApi, siteUrl, isInternalUrl, faIcon } from 'modules/storefront/layout-api'

const props = defineProps({
  location: { type: String, required: true },
  pageSlug: { type: String, default: '' }
})

const emit = defineEmits(['loaded'])
const router = useRouter()
const ctas = ref([])
const isIcon = (cls) => /(^|\s)fa-/.test(cls || '')

watch(() => props.location + '|' + props.pageSlug, async () => {
  try {
    const rows = await layoutApi.ctas({ location: props.location, pageSlug: props.pageSlug || undefined })
    ctas.value = Array.isArray(rows) ? rows : []
  } catch {
    ctas.value = []
  }
  emit('loaded', ctas.value.length)
}, { immediate: true })

function onClick (c, e) {
  const href = siteUrl(c.url)
  if (!href || (c.urlTarget && c.urlTarget !== '_self') || !isInternalUrl(href)) return
  e.preventDefault()
  router.push(href)
}
</script>

<style scoped lang="scss">
.cms-ctas { display: flex; flex-direction: column; gap: 12px; margin-top: 16px; }
.cms-cta {
  position: relative; display: block; min-height: 120px; overflow: hidden; color: #fff; text-decoration: none;
  &:hover .cms-cta__bg { transform: scale(1.05); }
}
.cms-cta__bg { position: absolute; inset: 0; background: #333 center / cover no-repeat; transition: transform 0.4s; }
.cms-cta__shade { position: absolute; inset: 0; background: rgba(0, 0, 0, 0.55); }
.cms-cta__info { position: relative; min-height: 120px; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; padding: 16px; text-align: center; }
.cms-cta__icon {
  width: 44px; height: 44px; border-radius: 50%; background: var(--sf-accent);
  display: flex; align-items: center; justify-content: center;
  img { max-width: 28px; max-height: 28px; }
}
.cms-cta__title { font-size: 17px; font-weight: 800; text-transform: uppercase; letter-spacing: 0.5px; }
</style>
