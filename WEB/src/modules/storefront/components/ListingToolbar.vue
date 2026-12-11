
<template>
  <div class="sf-listbar">
    <div class="sf-listbar__left">
      <span class="sf-listbar__count">{{ countText }}</span>
      <div v-if="totalPages > 0" class="sf-listbar__pager">
        <q-btn flat unelevated dense square icon="o_chevron_left" class="sf-listbar__arrow bg-white" :disable="page <= 1" aria-label="Previous page" @click="go(page - 1)" padding="0" />
        <span class="sf-listbar__pageof">
          {{ page }} <span class="text-grey-7">of</span> {{ totalPages }}
        </span>
        <q-btn flat unelevated dense square icon="o_chevron_right" class="sf-listbar__arrow bg-white" :disable="page >= totalPages" aria-label="Next page" @click="go(page + 1)" padding="0" />
      </div>
    </div>

    <div v-if="!pagerOnly" class="sf-listbar__right">
      <slot name="extra" />
      <div class="sf-listbar__field">
        <span class="sf-listbar__label">Show</span>
        <q-select :model-value="pageSize" :options="pageSizes" dense outlined options-dense emit-value map-options class="sf-listbar__select" @update:model-value="onSize" />
      </div>
      <div class="sf-listbar__field">
        <span class="sf-listbar__label">Sort By</span>
        <q-select :model-value="sort" :options="sortOptions" dense outlined options-dense emit-value map-options class="sf-listbar__select sf-listbar__select--sort" option-label="label" option-value="value" @update:model-value="onSort"
        />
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

<style scoped lang="scss">
.sf-listbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px 24px;
  background: #ececec;
  padding: 14px 16px;
  margin-bottom: 20px;
}

.sf-listbar__left,
.sf-listbar__right {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px 18px;
}

.sf-listbar__count {
  font-size: 15px;
  color: #333;
}

.sf-listbar__pager {
  display: flex;
  align-items: center;
  gap: 10px;
}

.sf-listbar__arrow {
  background: #fff;
  border: 1px solid #d5d5d5;
  border-radius: 10px;
  color: #222;
  &:disabled {
    opacity: .45 !important;
  }

  &:not(.disabled):hover {
    border-color: #999;
  }
}

.sf-listbar__pageof {
  font-size: 14px;
  min-width: 52px;
  text-align: center;
}

.sf-listbar__field {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.sf-listbar__label {
  font-weight: 600;
  font-size: 15px;
  color: #444;
  white-space: nowrap;
}

.sf-listbar__select {
  width: 85px;

  :deep(.q-field__control) {
    background: #fff;
  }

  :deep(.q-field__native),
  :deep(.q-field__input) {
    font-size: 14px;
  }
}

.sf-listbar__select--sort {
  width: 180px;
}

@media (max-width: 600px) {
  .sf-listbar {
    justify-content: center;
  }

  .sf-listbar__left,
  .sf-listbar__right {
    justify-content: center;
  }
}
</style>
