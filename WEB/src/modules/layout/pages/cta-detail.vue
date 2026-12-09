<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New CTA' : (entity?.name || 'CTA')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'CTAs', to: { name: 'layout-ctas' } },
        { label: isCreate ? 'New CTA' : (entity?.name || 'CTA') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-ctas' })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">CTA not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-7">
          <AppSection title="Content">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" hint="Internal name" :disable="!canWrite" />
            <AppTextField v-model="form.title" label="Title" :disable="!canWrite" />
            <AppRichText v-if="!fields.hidden('content')" v-model="form.body" :label="fields.label('content', 'Content')" :hint="fields.helper('content')" placeholder="CTA content…" />
            <AppTextField v-if="!fields.hidden('class')" v-model="form.cssClass" :label="fields.label('class', 'Custom class')" :hint="fields.helper('class') || undefined" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Link">
            <AppTextField v-model="form.url" label="CTA URL" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-sm-6"><AppTextField v-model="form.urlLabel" label="URL label" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6"><AppSelect v-model="form.urlTarget" label="URL target" :options="urlTargetOptions" :disable="!canWrite" /></div>
            </div>
          </AppSection>
        </div>

        <div class="col-12 col-md-5">
          <AppSection title="Placement">
            <AppSelect
              v-model="form.location"
              label="Location"
              :options="ctaLocationOptions"
              use-input
              fill-input
              hide-selected
              new-value-mode="add-unique"
              input-debounce="0"
              hint="Pick a slot or type a custom location key"
              :disable="!canWrite"
            />
            <PageSelect v-model="form.pageIds" multiple label="Show on pages" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Schedule & status">
            <div class="row q-col-gutter-sm">
              <div class="col-6"><AppDateField v-model="form.activeAtUtc" label="Active from" /></div>
              <div class="col-6"><AppDateField v-model="form.expireAtUtc" label="Expires" /></div>
            </div>
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
          <AppSection v-if="!fields.hidden('image1') || !fields.hidden('image2')" title="Images">
            <template v-if="!fields.hidden('image1')">
              <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" :label="fields.label('image1', 'Image')" :hint="fields.helper('image1')" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="!canWrite" />
            </template>
            <q-separator v-if="!fields.hidden('image1') && !fields.hidden('image2')" class="q-my-sm" />
            <template v-if="!fields.hidden('image2')">
              <AppFileUpload media v-model="form.image2MediaId" v-model:preview-url="form.image2Url" :label="fields.label('image2', 'Secondary image')" :hint="fields.helper('image2')" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="form.image2Alt" label="Image 2 alt text" :disable="!canWrite" />
            </template>
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create CTA" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → CTA create/manage (PHP ctas add/edit), auto-save. */
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { ctaApi, urlTargetOptions, ctaLocationOptions, dayOnly } from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { useEditorFieldSettings } from 'composables/useEditorFieldSettings'
import { required, maxLength } from 'validators'

const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))
// Labels / helpers / hidden fields from Settings → System (ctas_*), as on the PHP editor.
const fields = useEditorFieldSettings('ctas')

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-cta-new',
  detailRouteName: 'layout-cta-detail',
  entityLabel: 'CTA',
  api: ctaApi,
  buildPayload: (f) => ({
    name: f.name,
    title: f.title || null,
    body: f.body || null,
    url: f.url || null,
    urlLabel: f.urlLabel || null,
    urlTarget: f.urlTarget || null,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    image2MediaId: f.image2MediaId || null,
    image2Alt: f.image2Alt || null,
    cssClass: f.cssClass || null,
    location: f.location || null,
    activeAtUtc: f.activeAtUtc || null,
    expireAtUtc: f.expireAtUtc || null,
    isActive: f.isActive,
    pageIds: f.pageIds || []
  }),
  empty: {
    name: '', title: '', body: '', url: '', urlLabel: '', urlTarget: '',
    imageMediaId: null, imageUrl: '', imageAlt: '', image2MediaId: null, image2Url: '', image2Alt: '',
    cssClass: '', location: '', activeAtUtc: '', expireAtUtc: '', isActive: true, pageIds: []
  },
  hydrateForm: (f, e) => {
    f.activeAtUtc = dayOnly(e.activeAtUtc)
    f.expireAtUtc = dayOnly(e.expireAtUtc)
    f.pageIds = (e.pages || []).map((p) => p.pageId)
  },
  rules: { name: { required, maxLength: maxLength(200) } }
})
</script>
