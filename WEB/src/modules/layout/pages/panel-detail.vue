<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New marketing panel' : (entity?.name || 'Marketing panel')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Marketing Panels', to: { name: 'layout-panels' } },
        { label: isCreate ? 'New panel' : (entity?.name || 'Panel') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-panels' })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Panel not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-7">
          <AppSection title="Content">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" :disable="!canWrite" />
            <AppRichText v-if="!fields.hidden('caption')" v-model="form.caption" :label="fields.label('caption', 'Caption')" :hint="fields.helper('caption')" placeholder="Panel caption…" />
            <AppTextField v-if="!fields.hidden('class')" v-model="form.cssClass" :label="fields.label('class', 'Custom class')" :hint="fields.helper('class') || undefined" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Link">
            <AppTextField v-model="form.url" label="Panel URL" placeholder="/shop/c/sale" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div class="col-12 col-sm-6"><AppTextField v-model="form.urlLabel" label="URL label" :disable="!canWrite" /></div>
              <div class="col-12 col-sm-6"><AppSelect v-model="form.urlTarget" label="URL target" :options="urlTargetOptions" emit-value map-options :disable="!canWrite" /></div>
            </div>
          </AppSection>
          <AppSection title="Video & embed">
            <AppTextField v-model="form.videoUrl" :label="fields.label('video', 'Video URL')" :hint="fields.helper('video') || undefined" placeholder="https://www.youtube.com/watch?v=…" :disable="!canWrite" />
            <AppTextField v-model="form.embed" label="Embed object" type="textarea" autogrow hint="Raw HTML embed code" :disable="!canWrite" />
          </AppSection>
        </div>

        <div class="col-12 col-md-5">
          <AppSection title="Schedule & status">
            <div class="row q-col-gutter-sm">
              <div class="col-6"><AppDateField v-model="form.activeAtUtc" label="Active from" /></div>
              <div class="col-6"><AppDateField v-model="form.expireAtUtc" label="Expires" /></div>
            </div>
            <div class="text-caption text-grey-6 q-mb-sm">Leave both empty to keep the panel always on.</div>
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Images">
            <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" :label="fields.label('image1', 'Panel image')" :hint="fields.helper('image1')" accept="image/*" :disable="!canWrite" />
            <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="!canWrite" />
            <template v-if="!fields.hidden('image2')">
              <q-separator class="q-my-sm" />
              <AppFileUpload media v-model="form.image2MediaId" v-model:preview-url="form.image2Url" :label="fields.label('image2', 'Secondary image')" :hint="fields.helper('image2')" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="form.image2Alt" label="Image 2 alt text" :disable="!canWrite" />
            </template>
          </AppSection>
          <AppSection title="File upload">
            <AppFileUpload media v-model="form.uploadMediaId" v-model:preview-url="form.uploadUrl" :label="fields.label('upload', 'Downloadable file')" :hint="fields.helper('upload')" accept=".pdf,.doc,.docx,.xls,.xlsx,.zip,image/*" extensions-label="PDF, Office, ZIP, images" :single-max-mb="20" :disable="!canWrite" />
            <a v-if="entity?.uploadUrl && form.uploadMediaId === entity?.uploadMediaId" :href="$media(entity.uploadUrl)" target="_blank" class="text-caption">{{ entity.uploadFileName || 'Open file' }}</a>
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create panel" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → Marketing Panel create/manage (PHP marketing-panels add/edit), auto-save. */
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { panelApi, urlTargetOptions, dayOnly } from 'modules/layout/api'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { useEditorFieldSettings } from 'composables/useEditorFieldSettings'
import { required, maxLength } from 'validators'

const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))
// Labels / helpers / hidden fields from Settings → System (panels_*), as on the PHP editor.
const fields = useEditorFieldSettings('panels')

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-panel-new',
  detailRouteName: 'layout-panel-detail',
  entityLabel: 'panel',
  api: panelApi,
  buildPayload: (f) => ({
    name: f.name,
    cssClass: f.cssClass || null,
    caption: f.caption || null,
    url: f.url || null,
    urlLabel: f.urlLabel || null,
    urlTarget: f.urlTarget || null,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    image2MediaId: f.image2MediaId || null,
    image2Alt: f.image2Alt || null,
    videoUrl: f.videoUrl || null,
    embed: f.embed || null,
    uploadMediaId: f.uploadMediaId || null,
    activeAtUtc: f.activeAtUtc || null,
    expireAtUtc: f.expireAtUtc || null,
    isActive: f.isActive
  }),
  empty: {
    name: '', cssClass: '', caption: '', url: '', urlLabel: '', urlTarget: '',
    imageMediaId: null, imageUrl: '', imageAlt: '', image2MediaId: null, image2Url: '', image2Alt: '',
    videoUrl: '', embed: '', uploadMediaId: null, uploadUrl: '', activeAtUtc: '', expireAtUtc: '', isActive: true
  },
  hydrateForm: (f, e) => {
    f.activeAtUtc = dayOnly(e.activeAtUtc)
    f.expireAtUtc = dayOnly(e.expireAtUtc)
  },
  rules: { name: { required, maxLength: maxLength(200) } }
})
</script>
