<template>
  <div class="cms-related">
    <section v-for="g in groups" :key="g.alias" class="cms-related__group">
      <FeaturesSection v-if="g.alias === 'features'" :widget="{ heading: g.name, entries: g.entries }" />
      <TestimonialsFader v-else-if="g.alias === 'testimonials'" :widget="{ entries: g.entries }" />
      <template v-else-if="g.alias === 'featured-products'">
        <PageRelatedProducts v-for="b in g.entries" :key="b.id" :widget="{ heading: b.name, entries: [b] }" />
      </template>
      <CategoryBanners v-else-if="g.alias === 'category-banners'" :items="g.entries" />
      <template v-else>
        <h2 class="cms-related__heading">Related {{ g.name }}</h2>
        <div class="row q-col-gutter-lg">
          <div v-for="e in g.entries" :key="e.id" class="col-12 col-sm-6 col-md-4">
            <MediaCard v-if="g.alias === 'media'" :entry="e" />
            <q-card v-else flat bordered class="full-height">
              <img v-if="e.imageUrl" :src="$media(e.imageUrl)" :alt="e.imageAlt || e.name">
              <q-card-section>
                <h3 class="cms-related__title">{{ e.name }}</h3>
                <CmsHtml v-if="e.summary || e.body" :html="e.summary || e.body" />
                <a v-if="e.url" :href="siteUrl(e.url)" :target="e.urlTarget || undefined" class="text-primary">{{ e.urlLabel || 'Learn More' }}</a>
              </q-card-section>
            </q-card>
          </div>
        </div>
      </template>
    </section>
  </div>
</template>

<script setup>
/*
 * Component Relations of an entry (Layout → entry → Component Relations): the linked entries, grouped by
 * component and shown the way the rest of the site shows that component. Components without a design of
 * their own fall back to a card (image, name, text, link). PHP stored the links but had no template for them.
 */
import { computed } from 'vue'
import { siteUrl } from 'modules/storefront/layout-api'
import CmsHtml from './CmsHtml.vue'
import MediaCard from './MediaCard.vue'
import CategoryBanners from './CategoryBanners.vue'
import FeaturesSection from './widgets/FeaturesSection.vue'
import TestimonialsFader from './widgets/TestimonialsFader.vue'
import PageRelatedProducts from './widgets/PageRelatedProducts.vue'

// [{ id, name, slug, componentAlias, componentName, entry }] in the saved order
const props = defineProps({ related: { type: Array, required: true } })

const groups = computed(() => {
  const map = new Map()
  for (const r of props.related) {
    if (!r.entry) continue
    if (!map.has(r.componentAlias)) map.set(r.componentAlias, { alias: r.componentAlias, name: r.componentName, entries: [] })
    map.get(r.componentAlias).entries.push(r.entry)
  }
  return [...map.values()]
})

console.log("Media Feature Bg Image URL:", groups.value)
</script>

<style scoped lang="scss">
.cms-related__group { margin-bottom: 32px; }
.cms-related__heading { font-size: 22px; font-weight: 700; margin: 0 0 12px; }
.cms-related__title { font-size: 17px; font-weight: 700; line-height: 1.3; margin: 0 0 8px; }
</style>
