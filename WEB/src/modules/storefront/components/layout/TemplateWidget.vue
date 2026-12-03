<template>
  <div v-if="widget && templates[widget.template]" class="cms-widget" :class="[widget.cssClass, 'cms-widget--' + widget.template]">
    <component :is="templates[widget.template]" :widget="widget" />
  </div>
</template>

<script setup>
/*
 * Renders the first active Layout widget that uses `template`, independent of any CMS page. The PHP theme
 * included these straight into its category template: "Testimonials Full" (testimonials-full-fader) on
 * every category, and the Features section on the "All" category.
 */
import { ref, watch } from 'vue'
import { layoutApi } from 'modules/storefront/layout-api'
import FeaturesSection from './widgets/FeaturesSection.vue'
import TestimonialsFader from './widgets/TestimonialsFader.vue'
import LatestMedia from './widgets/LatestMedia.vue'
import ImageCarousel from './widgets/ImageCarousel.vue'

const props = defineProps({ template: { type: String, required: true } })

const templates = {
  'features-section': FeaturesSection,
  'testimonials-full-fader': TestimonialsFader,
  'latest-media': LatestMedia,
  'image-carousel': ImageCarousel
}

const widget = ref(null)

watch(() => props.template, async (t) => {
  widget.value = null
  if (!t) return
  try {
    const w = await layoutApi.widgetByTemplate(t)
    if (t === props.template) widget.value = w && (w.entries?.length || w.template === 'features-section') ? w : null
  } catch { /* nothing to show */ }
}, { immediate: true })
</script>
