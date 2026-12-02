<template>
  <section v-if="widget.entries.length" class="sf-section">
    <div class="sf-container">
      <h2 class="cms-w-heading">{{ widget.heading }}</h2>
      <div class="row q-col-gutter-lg">
        <div v-for="e in widget.entries" :key="e.id" class="col-12 col-sm-6 col-md-4">
          <MediaCard :entry="e" />
        </div>
      </div>
    </div>
  </section>
</template>

<script setup>
/* Widget template "latest-media" (PHP components/Widgets/latest-media): the newest Media Center entries
   as cards (date box, image or video thumbnail, title, summary, Read More). */
import MediaCard from '../MediaCard.vue'

defineProps({ widget: { type: Object, required: true } })
</script>
