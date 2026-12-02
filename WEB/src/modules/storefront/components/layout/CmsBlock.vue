<template>
  <div v-if="current" class="cms-block" :class="'cms-block--' + alias">
    <img v-if="current.imageUrl" :src="$media(current.imageUrl)" :alt="current.imageAlt || current.name" class="cms-block__img">
    <CmsHtml :html="current.body" />
  </div>
  <slot v-else-if="resolved(alias)" />
</template>

<script setup>
/*
 * One Layout → Block by alias, rendered like PHP's <div class="cms-block">body</div>. When the block is
 * missing or inactive the default slot (the built-in fallback content) is shown instead.
 */
import { computed } from 'vue'
import { useCmsBlocks } from 'modules/storefront/composables/useCmsBlocks'
import CmsHtml from './CmsHtml.vue'

const props = defineProps({ alias: { type: String, required: true } })
const { block, resolved } = useCmsBlocks([props.alias])
const current = computed(() => block(props.alias))
</script>

<style scoped>
.cms-block__img { max-width: 100%; display: block; margin-bottom: 8px; }
</style>
