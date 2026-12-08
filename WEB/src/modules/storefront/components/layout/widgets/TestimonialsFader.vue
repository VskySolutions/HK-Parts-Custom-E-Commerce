<template>
  <section v-if="widget.entries.length" class="cms-w-testimonials" :style="bg">
    <div class="cms-w-testimonials__shade" />
    <div class="sf-container cms-w-testimonials__inner text-center">
      <div class="cms-w-testimonials__stars" aria-label="5 stars">
        <q-icon v-for="n in 5" :key="n" name="o_star" size="22px" />
      </div>
      <transition name="cms-w-fade" mode="out-in">
        <div :key="current.id" class="cms-w-testimonials__slide">
          <h3 v-if="current.bodyHeading" class="cms-w-testimonials__heading">{{ current.bodyHeading }}</h3>
          <CmsHtml :html="current.body || current.summary" class="cms-w-testimonials__body" />
          <div class="cms-w-testimonials__name">- <strong>{{ current.name }}</strong></div>
        </div>
      </transition>
      <div v-if="widget.entries.length > 1" class="cms-w-testimonials__dots">
        <button
          v-for="(t, i) in widget.entries"
          :key="t.id"
          type="button"
          :class="{ active: i === index }"
          :aria-label="'Testimonial ' + (i + 1)"
          @click="goTo(i)"
        />
      </div>
    </div>
  </section>
</template>

<script setup>
/* Widget template "testimonials-full-fader" (PHP flexslider, 12 s per slide, no arrows): one testimonial
   at a time over the widget's background image. */
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { mediaUrl } from 'services/api'
import CmsHtml from '../CmsHtml.vue'

const props = defineProps({ widget: { type: Object, required: true } })
const index = ref(0)
const current = computed(() => props.widget.entries[index.value] || props.widget.entries[0] || {})
const bg = computed(() => props.widget.imageUrl ? { backgroundImage: `url('${mediaUrl(props.widget.imageUrl)}')` } : null)

let timer = null
function restart () {
  clearInterval(timer)
  if (props.widget.entries.length > 1) {
    timer = setInterval(() => { index.value = (index.value + 1) % props.widget.entries.length }, 12000)
  }
}
function goTo (i) { index.value = i; restart() }
onMounted(restart)
onBeforeUnmount(() => clearInterval(timer))
</script>

<style scoped lang="scss">
.cms-w-testimonials { position: relative; background: #ededed center / cover no-repeat; padding: 56px 0; color: #fff; }
.cms-w-testimonials__shade { position: absolute; inset: 0; background: rgba(0, 0, 0, 0.6); }
.cms-w-testimonials__inner { position: relative; max-width: 860px; }
.cms-w-testimonials__stars { color: #f5b301; margin-bottom: 14px; }
.cms-w-testimonials__body { font-size: 20px; line-height: 1.5; :deep(p) { margin: 0; } :deep(br) { display: none; } }
.cms-w-testimonials__heading { font-size: 20px; font-weight: 700; margin: 0 0 10px; color: inherit; }
.cms-w-testimonials__name { margin-top: 14px; font-size: 15px; }
.cms-w-testimonials__dots {
  margin-top: 18px; display: flex; justify-content: center; gap: 8px;
  button { width: 10px; height: 10px; border-radius: 50%; border: 0; padding: 0; background: rgba(255, 255, 255, 0.45); cursor: pointer; }
  button.active { background: #fff; }
}
.cms-w-fade-enter-active, .cms-w-fade-leave-active { transition: opacity 0.6s; }
.cms-w-fade-enter-from, .cms-w-fade-leave-to { opacity: 0; }
</style>
