<template>
  <div v-if="widgets.length" class="cms-widgets" :class="'cms-widgets--' + location">
    <div v-for="w in widgets" :key="w.id" class="cms-widget" :class="[w.cssClass, 'cms-widget--' + (w.template || 'none')]">
      <component :is="'style'" v-if="widgetCss(w)">{{ widgetCss(w) }}</component>
      <component :is="templates[w.template]" v-if="templates[w.template]" :widget="w" />
      <!-- No template: the widget's own heading / body / embed, like a plain PHP widget. -->
      <div v-else class="sf-container sf-section">
        <h2 v-if="w.heading" class="cms-w-heading">{{ w.heading }}</h2>
        <CmsHtml v-if="w.summary" :html="w.summary" />
        <CmsHtml v-if="w.body" :html="w.body" />
      </div>
    </div>
  </div>
</template>

<script setup>
/*
 * The widgets placed on a CMS page at one location (after_content | upper_body | middle_body | lower_body),
 * each rendered by its PHP template. Used on the home page (system page "home-page") and on CMS pages.
 */
import { toRef } from 'vue'
import { usePageWidgets } from 'modules/storefront/composables/usePageWidgets'
import CmsHtml from './CmsHtml.vue'
import FeaturesSection from './widgets/FeaturesSection.vue'
import TestimonialsFader from './widgets/TestimonialsFader.vue'
import LatestMedia from './widgets/LatestMedia.vue'
import ImageCarousel from './widgets/ImageCarousel.vue'
import PageRelatedProducts from './widgets/PageRelatedProducts.vue'

const props = defineProps({
  pageSlug: { type: String, default: '' },
  location: { type: String, default: 'after_content' }
})

const templates = {
  'features-section': FeaturesSection,
  'testimonials-full-fader': TestimonialsFader,
  'latest-media': LatestMedia,
  'image-carousel': ImageCarousel,
  'page-related-products': PageRelatedProducts
}

const { widgets } = usePageWidgets(toRef(props, 'pageSlug'), props.location)

// Widget "styles" were raw <style> blocks in PHP; keep only the CSS.
function widgetCss (w) {
  if (!w.styles) return ''
  const blocks = [...w.styles.matchAll(/<style[^>]*>([\s\S]*?)<\/style>/gi)].map((m) => m[1])
  const css = blocks.length ? blocks.join('\n') : (w.styles.includes('<') ? '' : w.styles)
  return css.replace(/<\/?[a-z][^>]*>/gi, '')
}
</script>

<style lang="scss">
.cms-w-heading {
  text-align: center;
  font-size: 26px;
  font-weight: 800;
  text-transform: uppercase;
  margin: 0 0 24px;
  &::after { content: ''; display: block; width: 60px; height: 3px; background: var(--sf-accent); margin: 10px auto 0; }
}
</style>
