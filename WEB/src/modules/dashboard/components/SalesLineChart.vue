<template>
  <div class="slc" @mouseleave="active = null">
    <svg
      class="slc-svg"
      :viewBox="`0 0 ${W} ${H}`"
      role="img"
      :aria-label="summary"
      tabindex="0"
      @mousemove="onMove"
      @keydown.left.prevent="step(-1)"
      @keydown.right.prevent="step(1)"
      @blur="active = null"
    >
      <g v-for="t in ticks" :key="t.value">
        <line class="slc-grid" :x1="L" :x2="W - R" :y1="t.y" :y2="t.y" />
        <text class="slc-axis" :x="L - 8" :y="t.y + 4" text-anchor="end">{{ t.label }}</text>
      </g>
      <text v-for="p in points" :key="p.date" class="slc-axis" :x="p.x" :y="H - 10" text-anchor="middle">{{ p.short }}</text>
      <template v-if="points.length">
        <polygon class="slc-area" :points="area" />
        <polyline class="slc-line" :points="line" />
        <line v-if="current" class="slc-cross" :x1="current.x" :x2="current.x" :y1="T" :y2="H - B" />
        <circle v-for="(p, i) in points" :key="'c' + p.date" class="slc-dot" :cx="p.x" :cy="p.y" :r="i === active ? 6 : 4" />
      </template>
    </svg>
    <div v-if="current" class="slc-tip" :style="tipStyle">
      <div class="text-caption text-grey-7">{{ current.full }}</div>
      <div class="text-weight-bold">{{ money(current.sales) }}</div>
    </div>
  </div>
</template>

<script setup>
/* SalesLineChart: one dependency-free SVG line of daily sales, with a hover / arrow-key tooltip. */
import { computed, ref } from 'vue'
import { formatDate } from 'src/utils/datetime'

const props = defineProps({
  // [{ date: 'YYYY-MM-DD', sales: number }], oldest first
  data: { type: Array, default: () => [] },
  money: { type: Function, required: true }
})

const W = 560
const H = 270
const L = 64
const R = 24
const T = 16
const B = 34

const active = ref(null)

// Round the top of the axis up to 1, 2, 2.5 or 5 × 10^n per quarter so the ticks are clean numbers.
const top = computed(() => {
  const max = Math.max(0, ...props.data.map((d) => Number(d.sales) || 0))
  if (!max) return 100
  const raw = max / 4
  const mag = 10 ** Math.floor(Math.log10(raw))
  const unit = [1, 2, 2.5, 5, 10].find((m) => m * mag >= raw) * mag
  return unit * 4
})
const yOf = (v) => H - B - (v / top.value) * (H - T - B)
const axisMoney = (v) => '$' + (v >= 1000 ? (v / 1000).toLocaleString('en-US', { maximumFractionDigits: 2 }) + 'K' : v.toLocaleString('en-US', { maximumFractionDigits: 2 }))
const ticks = computed(() => [0, 1, 2, 3, 4].map((i) => {
  const value = (top.value / 4) * i
  return { value, y: yOf(value), label: axisMoney(value) }
}))
const points = computed(() => {
  const gap = (W - L - R) / Math.max(1, props.data.length - 1)
  return props.data.map((d, i) => {
    const full = formatDate(d.date)
    const sales = Number(d.sales) || 0
    return { date: d.date, sales, full, short: full.slice(0, 5), x: L + gap * i, y: yOf(sales) }
  })
})
const line = computed(() => points.value.map((p) => `${p.x},${p.y}`).join(' '))
const area = computed(() => {
  const ps = points.value
  return `${ps[0].x},${H - B} ${line.value} ${ps[ps.length - 1].x},${H - B}`
})
const current = computed(() => (active.value == null ? null : points.value[active.value] || null))
const tipStyle = computed(() => ({
  left: `${Math.min(86, Math.max(14, (current.value.x / W) * 100))}%`,
  top: `${(current.value.y / H) * 100}%`,
  // Below the point when it is near the top, so the tooltip is never cut off.
  transform: current.value.y < 70 ? 'translate(-50%, 14px)' : 'translate(-50%, calc(-100% - 12px))'
}))
const summary = computed(() => 'Daily sales: ' + points.value.map((p) => `${p.full} ${props.money(p.sales)}`).join(', '))

function onMove (e) {
  const box = e.currentTarget.getBoundingClientRect()
  const x = ((e.clientX - box.left) / box.width) * W
  let best = null
  points.value.forEach((p, i) => { if (best == null || Math.abs(p.x - x) < Math.abs(points.value[best].x - x)) best = i })
  active.value = best
}
function step (by) {
  const last = points.value.length - 1
  active.value = active.value == null ? last : Math.min(last, Math.max(0, active.value + by))
}
</script>

<style scoped>
.slc { position: relative; }
.slc-svg { display: block; width: 100%; height: auto; outline-offset: 2px; }
.slc-grid { stroke: rgba(0, 0, 0, 0.08); }
.slc-axis { font-size: 12px; fill: #616161; }
.slc-line { fill: none; stroke: #2482b0; stroke-width: 2; stroke-linejoin: round; stroke-linecap: round; }
.slc-area { fill: #2482b0; opacity: 0.1; }
.slc-cross { stroke: rgba(0, 0, 0, 0.25); }
.slc-dot { fill: #2482b0; stroke: #fff; stroke-width: 2; }
.slc-tip {
  position: absolute;
  pointer-events: none;
  white-space: nowrap;
  padding: 6px 10px;
  border-radius: 6px;
  background: #fff;
  box-shadow: 0 2px 10px rgba(0, 0, 0, 0.18);
}
</style>
