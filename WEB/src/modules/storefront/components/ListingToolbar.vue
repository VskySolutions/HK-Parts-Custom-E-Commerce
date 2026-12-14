<template>
  <div class="sf-listbar" :class="{ 'sf-listbar--pager': pagerOnly }">
    <div class="sf-listbar__inner">
      <div class="sf-listbar__left">
        <span class="sf-listbar__count">{{ countText }}</span>
        <div v-if="totalPages > 0" class="sf-listbar__pager">
          <q-btn flat dense icon="o_chevron_left" class="sf-listbar__arrow" padding="0" :disable="page <= 1" aria-label="Previous page" @click="go(page - 1)" />
          <span class="sf-listbar__pageof">{{ page }} <span class="sf-listbar__muted">of</span> {{ totalPages }}</span>
          <q-btn flat dense icon="o_chevron_right" class="sf-listbar__arrow" padding="0" :disable="page >= totalPages" aria-label="Next page" @click="go(page + 1)" />
        </div>
      </div>

      <div v-if="!pagerOnly" class="sf-listbar__right">
        <div v-if="$slots.extra" class="sf-listbar__extra"><slot name="extra" /></div>
        <div class="sf-listbar__field">
          <span class="sf-listbar__label">Show</span>
          <q-select :model-value="pageSize" :options="pageSizes" aria-label="Items per page" dense outlined options-dense emit-value map-options class="sf-listbar__select" @update:model-value="onSize" />
        </div>
        <div class="sf-listbar__field sf-listbar__field--sort">
          <span class="sf-listbar__label">Sort By</span>
          <q-select :model-value="sort" :options="sortOptions" aria-label="Sort by" dense outlined options-dense emit-value map-options class="sf-listbar__select sf-listbar__select--sort" option-label="label" option-value="value" @update:model-value="onSort" />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
/*
 * Product listing toolbar — PHP parity (theme productList header):
 *   "630 Items  ‹ 1 of 27 ›                     Show [24]   Sort By [Relevance]"
 * Used by the category and search pages, at the top and (with pager-only) again below the products.
 * Native <select>s, as on the PHP site (compact, and the phone's own picker on mobile).
 */
import { computed } from 'vue'

const props = defineProps({
  totalCount: { type: Number, default: 0 },
  page: { type: Number, default: 1 },
  totalPages: { type: Number, default: 1 },
  pageSize: { type: Number, default: 24 },
  pageSizes: { type: Array, default: () => [12, 24, 48, 96] },
  sort: { type: [String, Number, null], default: '' },
  sortOptions: { type: Array, default: () => [] },
  // Optional replacement for "{n} Items" (the search page's configurable count label).
  countLabel: { type: String, default: '' },
  // Bottom-of-list copy: item count + pager only (no Show / Sort By).
  pagerOnly: { type: Boolean, default: false }
})

const emit = defineEmits([
  'update:page',
  'update:pageSize',
  'update:sort',
  'page-change',
  'page-size-change',
  'sort-change'
])

const countText = computed(() => props.countLabel || `${props.totalCount} ${props.totalCount === 1 ? 'Item' : 'Items'}`)

function go (p) {
  const next = Math.min(
    Math.max(1, p),
    Math.max(1, props.totalPages)
  )
  if (next === props.page) return
  emit('update:page', next)
  emit('page-change', next)
}

function onSize (value) {
  const n = Number(value) || props.pageSize
  emit('update:pageSize', n)
  emit('page-size-change', n)
}

function onSort (value) {
  emit('update:sort', value)
  emit('sort-change', value)
}
</script>