<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New widget' : (entity?.name || 'Widget')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Widgets', to: { name: 'layout-widgets' } },
        { label: isCreate ? 'New widget' : (entity?.name || 'Widget') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-widgets' })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Widget not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-7">
          <AppSection title="Content">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" :disable="!canWrite" />
            <AppTextField v-model="form.title" label="Title" hint="Default heading; a page can override it below" :disable="!canWrite" />
            <AppRichText v-model="form.summary" label="Summary" min-height="5rem" />
            <AppRichText v-model="form.body" label="Body" min-height="8rem" />
          </AppSection>

          <AppSection title="Pages" subtitle="Pages this widget appears on, where on the page (location), and optional per-page heading, summary and class.">
            <PageSelect :model-value="null" label="Add a page" :disable="!canWrite" @update:model-value="addPage" />
            <q-list bordered separator class="rounded-borders q-mt-sm">
              <q-item v-for="p in form.pages" :key="p.pageId" class="q-py-sm">
                <q-item-section>
                  <div class="text-weight-medium q-mb-xs">{{ pageTitle(p.pageId) }}</div>
                  <div class="row q-col-gutter-sm">
                    <div class="col-12 col-sm-3">
                      <q-select v-model="p.location" :options="widgetLocationOptions" emit-value map-options dense outlined label="Location" :disable="!canWrite" />
                    </div>
                    <div class="col-12 col-sm-3"><q-input v-model="p.heading" dense outlined label="Heading" :disable="!canWrite" /></div>
                    <div class="col-12 col-sm-4"><q-input v-model="p.summary" dense outlined label="Summary" :disable="!canWrite" /></div>
                    <div class="col-12 col-sm-2"><q-input v-model="p.cssClass" dense outlined label="Class" :disable="!canWrite" /></div>
                  </div>
                </q-item-section>
                <q-item-section v-if="canWrite" side top>
                  <q-btn flat round dense icon="o_close" color="negative" @click="form.pages = form.pages.filter((x) => x.pageId !== p.pageId)" />
                </q-item-section>
              </q-item>
              <q-item v-if="!form.pages.length"><q-item-section class="text-grey-6">Not placed on any page yet.</q-item-section></q-item>
            </q-list>
          </AppSection>

          <AppSection title="Advanced">
            <AppTextField v-model="form.embed" label="Embed object" type="textarea" autogrow :disable="!canWrite" />
            <AppTextField v-model="form.styles" label="Custom styles (CSS)" type="textarea" autogrow :disable="!canWrite" />
            <AppTextField v-model="form.scripts" label="Custom scripts (JS)" type="textarea" autogrow :disable="!canWrite" />
          </AppSection>
        </div>

        <div class="col-12 col-md-5">
          <AppSection title="Source & display">
            <AppSelect v-model="form.componentId" label="Component" :options="componentOptions" clearable hint="Whose entries this widget shows" :disable="!canWrite" />
            <AppSelect
              v-model="form.template"
              label="Template"
              :options="widgetTemplateOptions"
              use-input
              fill-input
              hide-selected
              new-value-mode="add-unique"
              input-debounce="0"
              hint="Storefront template key; type a custom one if needed"
              :disable="!canWrite"
            />
            <div class="row q-col-gutter-sm">
              <div class="col-7"><AppSelect v-model="form.orderBy" label="Order entries by" :options="widgetOrderOptions" :disable="!canWrite" /></div>
              <div class="col-5 q-pt-md"><q-toggle v-model="form.orderDescending" label="Descending" :disable="!canWrite || !form.orderBy || form.orderBy === 'random'" /></div>
            </div>
            <AppTextField v-model="form.limit" label="Limit" type="number" hint="Maximum entries to show" :v="v$.limit" :disable="!canWrite" />
            <AppTextField v-model="form.cssClass" label="Custom class" :disable="!canWrite" />
            <q-toggle v-model="form.featuredOnly" label="Featured entries only" :disable="!canWrite" />
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
          </AppSection>
          <AppSection title="Images">
            <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" label="Image" hint="e.g. section background" accept="image/*" :disable="!canWrite" />
            <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="!canWrite" />
            <q-separator class="q-my-sm" />
            <AppFileUpload media v-model="form.image2MediaId" v-model:preview-url="form.image2Url" label="Secondary image" accept="image/*" :disable="!canWrite" />
            <AppTextField v-model="form.image2Alt" label="Image 2 alt text" :disable="!canWrite" />
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create widget" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/* Layout → Widget create/manage (PHP widgets add/edit + widget-page heading/summary), auto-save. */
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { widgetApi, componentApi, widgetTemplateOptions, widgetOrderOptions, widgetLocationOptions, loadCmsPages } from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength, minValue } from 'validators'

const router = useRouter()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))

const components = ref([])
const pages = ref([])
const componentOptions = computed(() => components.value.map((c) => ({ label: c.name, value: c.id })))
function pageTitle (id) { return pages.value.find((p) => p.id === id)?.title || 'Page' }

function addPage (pageId) {
  if (!pageId || form.pages.some((p) => p.pageId === pageId)) return
  form.pages = [...form.pages, { pageId, location: 'after_content', heading: '', summary: '', cssClass: '' }]
}

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-widget-new',
  detailRouteName: 'layout-widget-detail',
  entityLabel: 'widget',
  api: widgetApi,
  buildPayload: (f) => ({
    name: f.name,
    componentId: f.componentId || null,
    title: f.title || null,
    summary: f.summary || null,
    body: f.body || null,
    cssClass: f.cssClass || null,
    template: f.template || null,
    featuredOnly: !!f.featuredOnly,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    image2MediaId: f.image2MediaId || null,
    image2Alt: f.image2Alt || null,
    embed: f.embed || null,
    styles: f.styles || null,
    scripts: f.scripts || null,
    orderBy: f.orderBy || null,
    orderDescending: !!f.orderDescending,
    limit: Number(f.limit) || 100,
    isActive: f.isActive,
    pages: (f.pages || []).map((p) => ({ pageId: p.pageId, location: p.location || 'after_content', heading: p.heading || null, summary: p.summary || null, cssClass: p.cssClass || null }))
  }),
  empty: {
    name: '', componentId: null, title: '', summary: '', body: '', cssClass: '', template: '', featuredOnly: false,
    imageMediaId: null, imageUrl: '', imageAlt: '', image2MediaId: null, image2Url: '', image2Alt: '',
    embed: '', styles: '', scripts: '', orderBy: '', orderDescending: false, limit: 100, isActive: true, pages: []
  },
  hydrateForm: (f, e) => {
    f.orderBy = e.orderBy || ''
    f.pages = (e.pages || []).map((p) => ({ pageId: p.pageId, location: p.location || 'after_content', heading: p.heading || '', summary: p.summary || '', cssClass: p.cssClass || '' }))
  },
  rules: { name: { required, maxLength: maxLength(200) }, limit: { minValue: minValue(1) } }
})

onMounted(async () => {
  const [c, p] = await Promise.all([componentApi.list(), loadCmsPages().catch(() => [])])
  components.value = c
  pages.value = p
})
</script>
