<template>
  <div class="sf-listbar">
    <div class="sf-listbar__left">
      <span class="sf-listbar__count">{{ countText }}</span>
      <div v-if="totalPages > 0" class="sf-listbar__pager">
        <button type="button" class="sf-listbar__arrow" :disabled="page <= 1" aria-label="Previous page" @click="go(page - 1)">
          <q-icon name="o_chevron_left" size="20px" />
        </button>
        <span class="sf-listbar__pageof">{{ page }} <span class="text-grey-7">of</span> {{ totalPages }}</span>
        <button type="button" class="sf-listbar__arrow" :disabled="page >= totalPages" aria-label="Next page" @click="go(page + 1)">
          <q-icon name="o_chevron_right" size="20px" />
        </button>
      </div>
    </div>

    <div v-if="!pagerOnly" class="sf-listbar__right">
      <slot name="extra" />
      <label class="sf-listbar__field">
        <span class="sf-listbar__label">Show</span>
        <select class="sf-listbar__select" :value="pageSize" @change="onSize($event.target.value)">
          <option v-for="n in pageSizes" :key="n" :value="n">{{ n }}</option>
        </select>
      </label>
      <label class="sf-listbar__field">
        <span class="sf-listbar__label">Sort By</span>
        <select class="sf-listbar__select sf-listbar__select--sort" :value="sort ?? ''" @change="onSort($event.target.value)">
          <option v-for="o in sortOptions" :key="String(o.value)" :value="o.value ?? ''">{{ o.label }}</option>
        </select>
      </label>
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
const emit = defineEmits(['update:page', 'update:pageSize', 'update:sort', 'page-change', 'page-size-change', 'sort-change'])

const countText = computed(() => props.countLabel || `${props.totalCount} ${props.totalCount === 1 ? 'Item' : 'Items'}`)

function go (p) {
  const next = Math.min(Math.max(1, p), Math.max(1, props.totalPages))
  if (next === props.page) return
  emit('update:page', next)
  emit('page-change', next)
}
function onSize (v) {
  const n = Number(v) || props.pageSize
  emit('update:pageSize', n)
  emit('page-size-change', n)
}
function onSort (v) {
  // Restore the option's original value type (a blank option means "default order").
  const opt = props.sortOptions.find((o) => String(o.value ?? '') === v)
  const value = opt ? opt.value : v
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
.sf-listbar__left, .sf-listbar__right {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 12px 18px;
}
.sf-listbar__count { font-size: 15px; color: #333; }
.sf-listbar__pager { display: flex; align-items: center; gap: 10px; }
.sf-listbar__arrow {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 42px;
  height: 34px;
  background: #fff;
  border: 1px solid #d5d5d5;
  border-radius: 2px;
  cursor: pointer;
  color: #222;
  &:disabled { opacity: .45; cursor: default; }
  &:not(:disabled):hover { border-color: #999; }
}
.sf-listbar__pageof { font-size: 14px; min-width: 52px; text-align: center; }
.sf-listbar__field { display: inline-flex; align-items: center; gap: 8px; }
.sf-listbar__label { font-weight: 600; font-size: 15px; color: #444; }
.sf-listbar__select {
  height: 36px;
  padding: 0 8px;
  background: #fff;
  border: 1px solid #d5d5d5;
  border-radius: 2px;
  font-size: 14px;
  min-width: 64px;
  cursor: pointer;
}
.sf-listbar__select--sort { min-width: 180px; }
@media (max-width: 600px) {
  .sf-listbar { justify-content: center; }
  .sf-listbar__right { justify-content: center; }
}
</style>
