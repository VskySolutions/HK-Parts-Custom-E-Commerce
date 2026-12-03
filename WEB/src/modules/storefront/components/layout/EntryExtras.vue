<template>
  <div class="cms-entry-extras">
    <!-- Component security (PHP RestrictedFiles): the content or the files were withheld -->
    <q-banner v-if="entry.deniedMessage" class="bg-grey-2 text-grey-9 rounded-borders q-mb-lg">
      <template #avatar><q-icon name="o_lock" color="grey-7" /></template>
      <CmsHtml :html="entry.deniedMessage" />
    </q-banner>

    <!-- Extra Fields (WYSIWYGs / text areas with their headings, then the short values) -->
    <template v-for="x in blocks" :key="x.key">
      <h2 v-if="x.heading" class="cms-media-detail__heading">{{ x.heading }}</h2>
      <CmsHtml v-if="x.type === 'wysiwyg'" :html="x.value" class="cms-media-detail__body q-mb-md" />
      <p v-else class="cms-entry-extras__text q-mb-md">{{ x.value }}</p>
    </template>

    <dl v-if="facts.length" class="cms-entry-extras__facts q-mb-md">
      <template v-for="x in facts" :key="x.key">
        <dt>{{ x.label }}</dt>
        <dd>{{ x.display }}</dd>
      </template>
    </dl>

    <div v-if="uploads.length" class="row q-gutter-md q-mb-md">
      <template v-for="x in uploads" :key="x.key">
        <a v-if="isImage(x)" :href="$media(x.url)" target="_blank" rel="noopener" class="cms-entry-extras__thumb">
          <img :src="$media(x.url)" :alt="x.label">
        </a>
        <q-btn v-else outline no-caps color="primary" icon="o_attach_file" :label="x.label || x.fileName" :href="$media(x.url)" target="_blank" />
      </template>
    </div>

    <!-- has_address / has_latlong -->
    <div v-if="address || hasCoords" class="q-mb-md">
      <h2 class="cms-media-detail__heading">Location</h2>
      <address v-if="address" class="cms-entry-extras__address">{{ address }}</address>
      <a :href="mapUrl" target="_blank" rel="noopener" class="text-primary">View on map</a>
    </div>

    <!-- has_hours -->
    <div v-if="openDays.length" class="q-mb-md">
      <h2 class="cms-media-detail__heading">Hours</h2>
      <table class="cms-entry-extras__hours">
        <tr v-for="d in entry.hours" :key="d.day">
          <th class="text-capitalize">{{ d.day }}</th>
          <td>{{ dayText(d) }}</td>
        </tr>
      </table>
      <div v-if="timezoneLabel" class="text-caption text-grey-6">{{ timezoneLabel }}</div>
    </div>

    <!-- Component Relations -->
    <div v-if="entry.related?.length" class="q-mb-md">
      <h2 class="cms-media-detail__heading">Related</h2>
      <ul class="cms-entry-extras__related">
        <li v-for="r in entry.related" :key="r.id">
          <router-link v-if="r.componentAlias === 'media' && r.slug" :to="{ name: 'shop-media-detail', params: { slug: r.slug } }">{{ r.name }}</router-link>
          <span v-else>{{ r.name }}</span>
        </li>
      </ul>
    </div>
  </div>
</template>

<script setup>
/*
 * Storefront rendering of the component settings an entry carries beyond the base fields (PHP Manage Components):
 * Extra Fields, address / latitude-longitude, hours, related entries, and the component-security message.
 */
import { computed } from 'vue'
import CmsHtml from 'modules/storefront/components/layout/CmsHtml.vue'

const props = defineProps({ entry: { type: Object, required: true } })

const TIMEZONES = {
  'America/New_York': 'Eastern Time', 'America/Chicago': 'Central Time', 'America/Denver': 'Mountain Time',
  'America/Phoenix': 'Mountain Time (no DST)', 'America/Los_Angeles': 'Pacific Time', 'America/Anchorage': 'Alaska Time',
  'America/Adak': 'Hawaii-Aleutian Time', 'Pacific/Honolulu': 'Hawaii Time'
}

const extras = computed(() => props.entry.extraFields || [])
const blocks = computed(() => extras.value.filter((x) => x.type === 'wysiwyg' || x.type === 'textarea'))
const facts = computed(() => extras.value.filter((x) => x.type === 'text' || x.type === 'yesno' || x.type === 'select'))
const uploads = computed(() => extras.value.filter((x) => x.type === 'upload' && x.url))
function isImage (x) { return (x.contentType || '').startsWith('image/') }

const address = computed(() => {
  const e = props.entry
  const line1 = [e.address1, e.address2].filter(Boolean).join(', ')
  const line2 = [e.city, [e.state, e.zip].filter(Boolean).join(' ')].filter(Boolean).join(', ')
  return [line1, line2].filter(Boolean).join('\n')
})
const hasCoords = computed(() => props.entry.latitude != null && props.entry.longitude != null)
const mapUrl = computed(() => hasCoords.value
  ? `https://www.google.com/maps/search/?api=1&query=${props.entry.latitude},${props.entry.longitude}`
  : `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(address.value.replace('\n', ', '))}`)

const openDays = computed(() => (props.entry.hours || []).filter((d) => d.start || d.end))
const timezoneLabel = computed(() => TIMEZONES[props.entry.hoursTimezone] || props.entry.hoursTimezone || '')

function time (t) {
  if (!t) return ''
  const [h, m] = t.split(':').map(Number)
  const d = new Date(2000, 0, 1, h, m)
  return d.toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' })
}
function dayText (d) {
  if (!d.start && !d.end) return 'Closed'
  const open = `${time(d.start)} – ${time(d.end)}`
  return d.lunchStart && d.lunchEnd ? `${open} (closed ${time(d.lunchStart)} – ${time(d.lunchEnd)})` : open
}
</script>

<style scoped>
.cms-entry-extras__text { white-space: pre-line; }
.cms-entry-extras__facts { display: grid; grid-template-columns: max-content 1fr; gap: 4px 16px; margin: 0; }
.cms-entry-extras__facts dt { font-weight: 600; }
.cms-entry-extras__facts dd { margin: 0; }
.cms-entry-extras__address { font-style: normal; white-space: pre-line; margin-bottom: 4px; }
.cms-entry-extras__hours th { text-align: left; padding: 2px 16px 2px 0; font-weight: 600; }
.cms-entry-extras__hours td { padding: 2px 0; }
.cms-entry-extras__thumb img { max-width: 220px; max-height: 160px; border-radius: 4px; display: block; }
.cms-entry-extras__related { margin: 0; padding-left: 20px; }
</style>
