<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New overlay' : (entity?.name || 'Overlay')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Overlay Manager', to: { name: 'layout-campaigns' } },
        { label: campaign?.name || 'Campaign', to: { name: 'layout-campaign-detail', params: { id: campaignId } } },
        { label: isCreate ? 'New overlay' : (entity?.name || 'Overlay') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-campaign-detail', params: { id: campaignId } })"
    >
      <template #actions>
        <template v-if="!isCreate && entity">
          <q-chip square dense icon="o_visibility" class="q-mr-xs">{{ entity.views }} views</q-chip>
          <q-chip square dense icon="o_ads_click" class="q-mr-sm">{{ entity.conversions }} conversions</q-chip>
          <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_restart_alt" label="Reset stats" class="q-mr-sm" @click="resetStats" />
        </template>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Overlay not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-7">
          <AppSection title="Overlay">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" :disable="!canWrite" />
            <AppSelect v-model="form.template" label="Template" :options="templateOptions" :disable="!canWrite" />
            <AppRichText v-model="form.body" label="Content" min-height="12rem" />
            <AppTextField v-model="form.url" label="Overlay URL" hint="Where a click on the overlay goes" :disable="!canWrite" />
            <AppTextField v-model="form.cssClass" label="Custom class" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Behaviour">
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-sm-6"><q-toggle v-model="form.closeShow" label="Show close link" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6"><q-toggle v-model="form.closeOffClick" label="Close on off-click" :disable="!canWrite" /></div>
            </div>
            <AppTextField v-model="form.closeLinkText" label="Close link text" placeholder="No thanks" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-sm-6"><AppTextField v-model="form.trigger" label="Trigger class" hint="For click/hover delay types" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6"><AppTextField v-model="form.scrollTo" label="Scroll to height" hint="Scroll delay type: pixels from the top, e.g. 800" :disable="!canWrite" /></div>
            </div>
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-sm-6"><AppSelect v-model="form.screens" label="Active on screens" :options="screensOptions" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6"><AppTextField v-model="form.ageRestriction" label="Age restriction" type="number" hint="Minimum age (age-verify template)" :disable="!canWrite" /></div>
            </div>
            <AppTextField v-model="form.clickTracking" label="Click tracking code" type="textarea" autogrow :disable="!canWrite" />
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
        </div>

        <div class="col-12 col-md-5">
          <AppSection title="Look">
            <div class="row q-col-gutter-sm">
              <div v-for="c in colorFields" :key="c.key" class="col-6">
                <q-input v-model="form[c.key]" dense outlined :label="c.label" :disable="!canWrite" placeholder="#ffffff">
                  <template #append>
                    <q-icon name="o_colorize" class="cursor-pointer" :style="form[c.key] ? { color: form[c.key] } : {}">
                      <q-popup-proxy cover transition-show="scale" transition-hide="scale">
                        <q-color v-model="form[c.key]" format-model="hexa" />
                      </q-popup-proxy>
                    </q-icon>
                  </template>
                </q-input>
              </div>
            </div>
            <div class="row q-col-gutter-sm q-mt-xs">
              <div class="col-6"><AppTextField v-model="form.bodyBorder" label="Body border" placeholder="1px solid #ccc" :disable="!canWrite" /></div>
              <div class="col-6"><AppTextField v-model="form.bodyBorderRadius" label="Border radius" placeholder="8px" :disable="!canWrite" /></div>
              <div class="col-6"><AppTextField v-model="form.bodyMaxWidth" label="Body max width" placeholder="600px" :disable="!canWrite" /></div>
              <div class="col-6"><AppTextField v-model="form.bannerHeight" label="Banner height" placeholder="60px" hint="Top-banner template" :disable="!canWrite" /></div>
            </div>
            <AppTextField v-model="form.styles" label="Custom styles (CSS)" type="textarea" autogrow :disable="!canWrite" />
          </AppSection>
          <AppSection title="Images">
            <AppFileUpload media v-model="form.backgroundImageMediaId" v-model:preview-url="form.backgroundImageUrl" label="Background image" accept="image/*" :disable="!canWrite" />
            <q-separator class="q-my-sm" />
            <AppFileUpload media v-model="form.mainImageMediaId" v-model:preview-url="form.mainImageUrl" label="Main image" accept="image/*" :disable="!canWrite" />
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create overlay" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → Overlay create/manage (PHP overlays add/edit + reset), auto-save. */
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { campaignApi, overlayApi, overlayTemplatesByType, campaignTypeOptions, screensOptions } from 'modules/layout/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength } from 'validators'

const route = useRoute()
const router = useRouter()
const notify = useNotify()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))
const campaignId = computed(() => route.params.campaignId)
const campaign = ref(null)

// PHP templates for the campaign's type (plus the current value, for overlays saved before the split).
const templateOptions = computed(() => {
  const list = overlayTemplatesByType[campaign.value?.type] || Object.values(overlayTemplatesByType).flat()
  const current = form.template
  if (current && !list.some((o) => o.value === current)) {
    const legacy = campaignTypeOptions.find((o) => o.value === current)
    return [...list, { label: legacy ? legacy.label + ' (old)' : current, value: current }]
  }
  return list
})

const colorFields = [
  { key: 'maskColor', label: 'Mask colour' },
  { key: 'bodyColor', label: 'Body background' },
  { key: 'bodyTextColor', label: 'Body text' },
  { key: 'bodyHeadersColor', label: 'Body headers' },
  { key: 'bodyLinkColor', label: 'Body links' }
]

const api = {
  get: (id) => overlayApi.get(campaignId.value, id),
  create: (p) => overlayApi.create(campaignId.value, p),
  update: (id, p) => overlayApi.update(campaignId.value, id, p)
}

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-overlay-new',
  detailRouteName: 'layout-overlay-detail',
  entityLabel: 'overlay',
  api,
  buildPayload: (f) => ({
    name: f.name,
    template: f.template,
    closeShow: !!f.closeShow,
    closeOffClick: !!f.closeOffClick,
    closeLinkText: f.closeLinkText || null,
    trigger: f.trigger || null,
    scrollTo: f.scrollTo || null,
    clickTracking: f.clickTracking || null,
    screens: f.screens,
    ageRestriction: f.ageRestriction ? Number(f.ageRestriction) : null,
    bannerHeight: f.bannerHeight || null,
    maskColor: f.maskColor || null,
    bodyColor: f.bodyColor || null,
    bodyBorder: f.bodyBorder || null,
    bodyBorderRadius: f.bodyBorderRadius || null,
    bodyMaxWidth: f.bodyMaxWidth || null,
    bodyTextColor: f.bodyTextColor || null,
    bodyHeadersColor: f.bodyHeadersColor || null,
    bodyLinkColor: f.bodyLinkColor || null,
    styles: f.styles || null,
    url: f.url || null,
    cssClass: f.cssClass || null,
    body: f.body || null,
    backgroundImageMediaId: f.backgroundImageMediaId || null,
    mainImageMediaId: f.mainImageMediaId || null,
    isActive: f.isActive
  }),
  empty: {
    name: '', template: 'custom', closeShow: true, closeOffClick: true, closeLinkText: '', trigger: '', scrollTo: '',
    clickTracking: '', screens: 'desktop_mobile', ageRestriction: '', bannerHeight: '', maskColor: '', bodyColor: '',
    bodyBorder: '', bodyBorderRadius: '', bodyMaxWidth: '', bodyTextColor: '', bodyHeadersColor: '', bodyLinkColor: '',
    styles: '', url: '', cssClass: '', body: '', backgroundImageMediaId: null, backgroundImageUrl: '',
    mainImageMediaId: null, mainImageUrl: '', isActive: true
  },
  hydrateForm: (f, e) => { f.ageRestriction = e.ageRestriction ?? '' },
  rules: { name: { required, maxLength: maxLength(200) } }
})

async function resetStats () {
  try {
    entity.value = await overlayApi.resetStats(campaignId.value, entity.value.id)
    notify.success('Stats reset')
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}

onMounted(async () => {
  try {
    campaign.value = await campaignApi.get(campaignId.value)
    // New overlays default to the first PHP template of the campaign's type.
    const first = overlayTemplatesByType[campaign.value?.type]?.[0]
    if (isCreate.value && first) form.template = first.value
  } catch { /* breadcrumb falls back to "Campaign" */ }
})
</script>
