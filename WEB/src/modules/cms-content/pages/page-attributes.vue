<template>
  <q-page class="app-page">
    <AppDetailHeader
      title="Page attributes"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'CMS' },
        { label: 'Pages', to: { name: 'cms-pages' } },
        { label: 'Page attributes' }
      ]"
      show-back
      @back="router.push({ name: 'cms-pages' })"
    >
      <template #actions>
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Save" :loading="saving" :disable="loading" @click="save" />
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />

    <q-card v-if="!loading" flat bordered class="app-section">
      <q-card-section>
        <div class="text-caption text-grey-7 q-mb-md">
          These settings apply to every page. Switched-on attributes appear in a “Page attributes” block on each page's
          Content tab and show on the website; “Has Tabs?” adds a Tabs tab with up to 20 tabs per page.
        </div>
        <div class="row q-col-gutter-md">
          <div class="col-12 col-sm-6 col-md-3">
            <AppSelect v-model="form.hasAttributes" label="Turn on Attributes?" :options="yesNoOptions" :disable="!canWrite" />
          </div>
          <div class="col-12 col-sm-6 col-md-3">
            <AppSelect v-model="form.hasTabs" label="Has Tabs?" :options="yesNoOptions" :disable="!canWrite" />
          </div>
        </div>
      </q-card-section>
      <q-separator />
      <q-card-section :class="{ 'attr-off': !form.hasAttributes }">
        <ExtraFieldsEditor :groups="groups" :can-write="canWrite" />
      </q-card-section>
    </q-card>
  </q-page>
</template>

<script setup>
/*
 * CMS → Pages → Page attributes (PHP echo/pages-attributes, content_pages_attributes): one configuration for all pages —
 * Turn on Attributes?, Has Tabs?, and the alt / WYSIWYG / select / textarea / upload slots with label, help text and
 * (selects) type + options. Saved explicitly (not auto-saved) because it changes every page's form at once.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { cmsPageApi } from '../api'
import { yesNoOptions } from 'modules/layout/api'
import ExtraFieldsEditor, { catalogExtras, extraPayload, buildExtraGroups } from 'modules/layout/components/ExtraFieldsEditor'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))

const loading = ref(true)
const saving = ref(false)
const catalog = ref([])
const form = reactive({ hasAttributes: false, hasTabs: false, fields: [] })

const groups = computed(() => buildExtraGroups(form.fields, catalog.value))

function hydrate (data) {
  catalog.value = data.catalog || []
  form.hasAttributes = !!data.hasAttributes
  form.hasTabs = !!data.hasTabs
  form.fields = catalogExtras(catalog.value, data.fields || [])
}

async function load () {
  loading.value = true
  try { hydrate(await cmsPageApi.attributes()) } catch (err) { notify.error(getApiErrorMessage(err)) } finally { loading.value = false }
}

async function save () {
  saving.value = true
  try {
    hydrate(await cmsPageApi.saveAttributes({ hasAttributes: form.hasAttributes, hasTabs: form.hasTabs, fields: extraPayload(form.fields) }))
    notify.success('Page attributes saved')
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally { saving.value = false }
}

onMounted(load)
</script>

<style scoped>
.attr-off { opacity: 0.6; }
</style>
