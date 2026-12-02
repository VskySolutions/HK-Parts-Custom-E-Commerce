<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New block' : (entity?.name || 'Block')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Blocks', to: { name: 'layout-blocks' } },
        { label: isCreate ? 'New block' : (entity?.name || 'Block') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-blocks' })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Block not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-8">
          <AppSection title="Content">
            <AppRichText v-model="form.body" label="Body" placeholder="Block content…" min-height="14rem" />
          </AppSection>
        </div>
        <div class="col-12 col-md-4">
          <AppSection title="Settings">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" :disable="!canWrite" />
            <AppTextField v-model="form.alias" label="Alias" required :v="v$.alias" hint="Unique key templates use to load this block, e.g. footer-about" :disable="!canWrite" />
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Image">
            <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" label="Image" accept="image/*" extensions-label="PNG, JPG, WEBP" :disable="!canWrite" />
            <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="!canWrite" />
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create block" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → Block create/manage (auto-save). */
import { computed } from 'vue'
import { useRouter } from 'vue-router'
import { blockApi } from 'modules/layout/api'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength } from 'validators'
import { slugify } from 'src/utils/slug'

const router = useRouter()
const { has } = usePermissions()
const canWrite = computed(() => has('Cms.Write'))

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-block-new',
  detailRouteName: 'layout-block-detail',
  entityLabel: 'block',
  api: blockApi,
  buildPayload: (f) => ({
    name: f.name,
    alias: slugify(f.alias || f.name),
    body: f.body || null,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    isActive: f.isActive
  }),
  empty: { name: '', alias: '', body: '', imageMediaId: null, imageUrl: '', imageAlt: '', isActive: true },
  rules: { name: { required, maxLength: maxLength(200) }, alias: { required, maxLength: maxLength(150) } }
})
</script>
