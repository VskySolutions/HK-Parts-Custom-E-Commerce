<template>
  <div v-if="images.length" class="sf-container q-py-md">
    <h2 v-if="widget.heading" class="cms-w-heading">{{ widget.heading }}</h2>
    <q-carousel
      v-model="slide"
      animated
      swipeable
      infinite
      navigation
      :autoplay="pages.length > 1 ? 5000 : false"
      transition-prev="slide-right"
      transition-next="slide-left"
      height="auto"
      class="cms-w-carousel"
    >
      <q-carousel-slide v-for="(page, i) in pages" :key="i" :name="i" class="q-pa-none">
        <div class="row q-col-gutter-md">
          <div v-for="img in page" :key="img.id" :class="perSlide === 1 ? 'col-12' : 'col-6'">
            <img :src="$media(img.imageUrl)" :alt="img.imageAlt || img.name" class="cms-w-carousel__img">
          </div>
        </div>
      </q-carousel-slide>
    </q-carousel>
  </div>
</template>

<script setup>
/* Widget template "image-carousel" (PHP slick: 2 per slide, dots, autoplay): entry images. */
import { ref, computed } from 'vue'
import { useQuasar } from 'quasar'

const props = defineProps({ widget: { type: Object, required: true } })
const $q = useQuasar()
const slide = ref(0)
const images = computed(() => props.widget.entries.filter((e) => e.imageUrl))
const perSlide = computed(() => ($q.screen.lt.sm ? 1 : 2))
const pages = computed(() => {
  const out = []
  for (let i = 0; i < images.value.length; i += perSlide.value) out.push(images.value.slice(i, i + perSlide.value))
  return out
})
</script>

<style scoped>
.cms-w-carousel { background: transparent; }
.cms-w-carousel__img { width: 100%; display: block; }
</style>
