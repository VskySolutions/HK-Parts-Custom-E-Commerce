<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New campaign' : (entity?.name || 'Campaign')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Overlay Manager', to: { name: 'layout-campaigns' } },
        { label: isCreate ? 'New campaign' : (entity?.name || 'Campaign') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-campaigns' })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Campaign not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-6">
          <AppSection title="Campaign">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" :disable="!canWrite" />
            <AppSelect v-model="form.type" label="Type" :options="campaignTypeOptions" :disable="!canWrite" />
            <AppTextField v-model="form.cookieLifeDays" label="Cookie life span (days)" type="number" hint="How long a shopper who saw it won't see it again. Default 30" :disable="!canWrite" />
            <AppSelect v-model="form.loginRequired" label="Login required" :options="[{ label: 'No', value: false }, { label: 'Yes — signed-in shoppers only', value: true }]" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Timing">
            <AppSelect v-model="form.delayType" label="Delay type" :options="delayTypeOptions" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div v-if="['seconds', 'both', 'inactivity', 'sequence_delay'].includes(form.delayType)" class="col-6">
                <AppTextField v-model="form.delaySeconds" label="Seconds to delay" type="number" hint="Seconds delay or inactivity timeout" :disable="!canWrite" />
              </div>
              <div v-if="['pages', 'both'].includes(form.delayType)" class="col-6">
                <AppTextField v-model="form.delayPageViews" label="Page views to delay" type="number" :disable="!canWrite" />
              </div>
            </div>
            <AppTextField v-model="form.sequence" label="Sequence pages allowed" hint="Sequence delay types: the ?page= numbers the overlay may show on (no ?page counts as 1), e.g. 1,3,5" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div class="col-6"><AppDateField v-model="form.activeAtUtc" label="Active from" required :v="v$.activeAtUtc" /></div>
              <div class="col-6"><AppDateField v-model="form.expireAtUtc" label="Expires" /></div>
            </div>
            <div class="text-caption text-grey-6 q-mb-sm">Leave the expiry empty and the campaign won't expire.</div>
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
        </div>

        <div class="col-12 col-md-6">
          <AppSection title="Where it shows">
            <q-option-group v-model="form.targeting" :options="targetingOptions" inline :disable="!canWrite" class="q-mb-sm" />
            <template v-if="form.targeting === 0">
              <PageSelect v-model="form.pageIds" multiple label="Select pages" :disable="!canWrite" />
              <AppTextField v-model="form.urlWhitelist" label="Allow other URLs" type="textarea" autogrow hint="One path per line, e.g. /shop/c/rifles — end with * to match a prefix" :disable="!canWrite" />
            </template>
            <AppTextField v-if="form.targeting === 2" v-model="form.activeFlag" label="Template flag" :v="v$.activeFlag" hint="Pages that set this flag show the campaign" :disable="!canWrite" />
            <AppTextField v-model="form.urlBlacklist" label="Disable on URLs" type="textarea" autogrow hint="One path per line; always wins, e.g. /checkout*" :disable="!canWrite" />
          </AppSection>

          <AppSection v-if="!isCreate" title="Overlays" subtitle="The popup designs in this campaign.">
            <template #actions>
              <q-btn v-if="canWrite" flat dense no-caps color="primary" icon="o_add" label="New overlay" @click="router.push({ name: 'layout-overlay-new', params: { campaignId: id } })" />
            </template>
            <q-list bordered separator class="rounded-borders">
              <q-item v-for="o in overlays" :key="o.id" clickable @click="router.push({ name: 'layout-overlay-detail', params: { campaignId: id, id: o.id } })">
                <q-item-section>
                  <q-item-label>{{ o.name }} <q-badge v-if="!o.isActive" color="grey" label="Inactive" class="q-ml-xs" /></q-item-label>
                  <q-item-label caption>{{ optionLabel(campaignTypeOptions, o.template) }} · {{ optionLabel(screensOptions, o.screens) }} · {{ o.views }} views / {{ o.conversions }} conversions</q-item-label>
                </q-item-section>
                <q-item-section v-if="canWrite" side>
                  <q-btn flat round dense icon="o_delete" color="negative" @click.stop="deleteOverlay(o)" />
                </q-item-section>
              </q-item>
              <q-item v-if="!overlays.length"><q-item-section class="text-grey-6">No overlays yet — add one to make the campaign show.</q-item-section></q-item>
            </q-list>
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create campaign" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → Overlay campaign create/manage (PHP overlays/campaigns add/edit + overlays listing). */
import { ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import {
  campaignApi, overlayApi, campaignTypeOptions, delayTypeOptions, targetingOptions, screensOptions, optionLabel, dayOnly
} from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { required, maxLength, requiredIf } from 'validators'

const router = useRouter()
const notify = useNotify()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))
const overlays = ref([])

const today = () => new Date().toISOString().slice(0, 10)

const { form, v$, entity, loading, creating, isCreate, saveStatus, create, id } = useDetailForm({
  createRouteName: 'layout-campaign-new',
  detailRouteName: 'layout-campaign-detail',
  entityLabel: 'campaign',
  api: campaignApi,
  buildPayload: (f) => ({
    name: f.name,
    type: f.type,
    cookieLifeDays: Number(f.cookieLifeDays) || 0,
    delayType: f.delayType,
    delaySeconds: Number(f.delaySeconds) || 0,
    delayPageViews: Number(f.delayPageViews) || 0,
    sequence: f.sequence || null,
    loginRequired: !!f.loginRequired,
    targeting: Number(f.targeting),
    activeFlag: f.activeFlag || null,
    urlWhitelist: f.urlWhitelist || null,
    urlBlacklist: f.urlBlacklist || null,
    activeAtUtc: f.activeAtUtc || null,
    expireAtUtc: f.expireAtUtc || null,
    isActive: f.isActive,
    pageIds: f.pageIds || []
  }),
  empty: {
    name: '', type: 'newsletter', cookieLifeDays: 30, delayType: 'none', delaySeconds: 0, delayPageViews: 0, sequence: '',
    loginRequired: false, targeting: 1, activeFlag: '', urlWhitelist: '', urlBlacklist: '', activeAtUtc: today(), expireAtUtc: '',
    isActive: true, pageIds: []
  },
  hydrateForm: (f, e) => {
    f.activeAtUtc = dayOnly(e.activeAtUtc)
    f.expireAtUtc = dayOnly(e.expireAtUtc)
    f.pageIds = (e.pages || []).map((p) => p.pageId)
  },
  afterLoad: async (e) => { overlays.value = await overlayApi.list(e.id) },
  resetExtra: () => { overlays.value = [] },
  rules: {
    name: { required, maxLength: maxLength(200) },
    activeAtUtc: { required },
    activeFlag: { requiredIf: requiredIf(() => Number(form.targeting) === 2) }
  }
})

async function deleteOverlay (o) {
  if (!(await deleteConfirmation(`the overlay "${o.name}"`))) return
  try {
    await overlayApi.remove(id.value, o.id)
    overlays.value = overlays.value.filter((x) => x.id !== o.id)
  } catch (err) { notify.error(getApiErrorMessage(err)) }
}
</script>
