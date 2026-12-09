<template>
  <div ref="el" class="cms-raw-html" />
</template>

<script setup>
/*
 * Renders admin-entered markup as-is, including <style> and <script> tags (PHP output {!! $page->styles !!},
 * {!! $page->scripts !!} and the embed object unescaped). v-html never runs scripts, so each <script> is re-created
 * as a live element. Only for fields that staff control and PHP printed raw — page body HTML still goes through the
 * sanitiser.
 */
import { ref, watch, onMounted } from 'vue'

const props = defineProps({ html: { type: String, default: '' } })
const el = ref(null)

function render () {
  const host = el.value
  if (!host) return
  host.innerHTML = props.html || ''
  for (const old of Array.from(host.querySelectorAll('script'))) {
    const s = document.createElement('script')
    for (const a of Array.from(old.attributes)) s.setAttribute(a.name, a.value)
    s.text = old.textContent || ''
    old.replaceWith(s)
  }
}

onMounted(render)
watch(() => props.html, render)
</script>
