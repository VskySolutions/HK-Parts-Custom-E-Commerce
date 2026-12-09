<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New page' : (entity?.title || 'Page')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'CMS' },
        { label: 'Pages', to: { name: 'cms-pages' } },
        ...(entity?.parentId ? [{ label: entity.parentTitle || 'Parent', to: { name: 'cms-page-detail', params: { id: entity.parentId } } }] : []),
        { label: isCreate ? 'New page' : (entity?.title || 'Page') }
      ]"
      :status="!isCreate && entity ? statusLabel(form.status) : ''"
      :status-color="statusColor(form.status)"
      show-back
      @back="router.push({ name: 'cms-pages' })"
    >
      <template #actions>
        <q-chip v-if="!isCreate && entity?.isSystemPage" icon="o_lock" color="blue-grey-1" text-color="blue-grey-8" square dense class="q-mr-sm text-caption">System page</q-chip>
        <q-chip v-if="locked" icon="o_lock" color="orange-1" text-color="orange-9" square dense class="q-mr-sm text-caption">Locked — read only</q-chip>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />
          {{ saveStatus.label }}
        </q-chip>
        <template v-if="!isCreate && entity">
          <q-btn outline color="primary" no-caps icon="o_visibility" label="Preview page" class="q-mr-sm" :href="previewUrl" target="_blank" />
          <q-btn v-if="canWrite" outline color="primary" no-caps icon="o_content_copy" label="Duplicate page" @click="dupOpen = true" />
        </template>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading || !configReady" color="primary" />

    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Page not found.</q-banner>

    <template v-if="configReady && (isCreate || entity)">
      <div v-if="!isCreate" class="row items-center text-caption text-grey-5 q-mb-sm q-px-xs">
        <q-icon name="o_cloud_sync" size="16px" class="q-mr-xs" />
        Changes are saved to the live page automatically as you edit. To prepare changes without publishing them, use the Drafts tab.
      </div>

      <q-card flat bordered class="app-section">
        <q-tabs v-model="tab" align="left" active-color="primary" indicator-color="primary" class="text-grey-7 app-detail-tabs" no-caps inline-label>
          <q-tab name="content" icon="o_description" label="Content" />
          <q-tab v-if="attrConfig.hasTabs" name="tabs" icon="o_tab" label="Tabs" />
          <q-tab name="seo" icon="o_search" label="SEO" :disable="isCreate" />
          <q-tab name="settings" icon="o_settings" label="Settings" />
          <q-tab name="widgets" icon="o_widgets" label="Widgets" :disable="isCreate" />
          <q-tab name="drafts" icon="o_history" :label="`Drafts${drafts.length ? ` (${drafts.length})` : ''}`" :disable="isCreate" />
        </q-tabs>
        <q-separator />

        <q-tab-panels v-model="tab" animated keep-alive>
          <!-- ============ CONTENT ============ -->
          <q-tab-panel name="content" class="q-gutter-y-sm">
            <div class="text-subtitle2">Page content</div>
            <AppTextField
              v-if="!isCreate"
              v-model="h1"
              label="H1 tag text"
              :placeholder="form.title"
              hint="If left empty will default to the Name field text."
              maxlength="300"
              :disable="ro || !h1Loaded"
            />
            <AppRichText v-if="!fields.hidden('short')" v-model="form.shortDescription" :label="fields.label('short', 'Short description')" :hint="fields.helper('short')" placeholder="Optional summary…" min-height="6rem" :disable="ro" />
            <AppRichText v-model="form.body" :label="fields.label('body', 'Body')" :hint="fields.helper('body')" placeholder="Write the page content…" min-height="16rem" :disable="ro" />

            <div v-if="!fields.hidden('image1') || !fields.hidden('image2')" class="row q-col-gutter-md">
              <div v-if="!fields.hidden('image1')" class="col-12 col-md-6 q-gutter-y-sm">
                <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" :label="fields.label('image1', 'Header image')" :hint="fields.helper('image1')" accept="image/*" :disable="ro" />
                <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="ro" />
              </div>
              <div v-if="!fields.hidden('image2')" class="col-12 col-md-6 q-gutter-y-sm">
                <AppFileUpload media v-model="form.image2MediaId" v-model:preview-url="form.image2Url" :label="fields.label('image2', 'Secondary image')" :hint="fields.helper('image2')" accept="image/*" :disable="ro" />
                <AppTextField v-model="form.image2Alt" label="Image alt text" :disable="ro" />
              </div>
            </div>

            <AppTextField v-if="!fields.hidden('embed')" v-model="form.embed" :label="fields.label('embed', 'Embed object')" type="textarea" autogrow :hint="fields.helper('embed') || 'Add script / iframe markup for an embedded object (video, map, form…)'" :disable="ro" />
            <AppTextField v-if="mayStyle" v-model="form.styles" label="Custom page styles" type="textarea" autogrow hint="Include the <style> tags" :disable="ro" />
            <AppTextField v-if="mayScript" v-model="form.scripts" label="Custom page scripts" type="textarea" autogrow hint="Include the <script> tags" :disable="ro" />

            <template v-if="attrConfig.hasAttributes && enabledAttributes.length">
              <q-separator class="q-my-md" />
              <div class="row items-center">
                <div class="text-subtitle2">Page attributes</div>
                <q-space />
                <q-btn flat dense no-caps color="primary" icon="o_settings" label="Configure" :to="{ name: 'cms-page-attributes' }" />
              </div>
              <ExtraValuesForm v-model="form.extra" v-model:previews="form.extraPreview" :fields="enabledAttributes" :disable="ro" />
            </template>
          </q-tab-panel>

          <!-- ============ TABS ============ -->
          <q-tab-panel v-if="attrConfig.hasTabs" name="tabs" class="q-gutter-y-md">
            <div class="text-caption text-grey-7">Up to {{ maxTabs }} tabs, shown on the page in sort order. Empty tabs are dropped.</div>
            <q-card v-for="(t, i) in form.tabs" :key="t.key" flat bordered class="q-pa-md">
              <div class="row q-col-gutter-md items-start">
                <div class="col-12 col-md-8"><AppTextField v-model="t.label" :label="`Tab ${i + 1} label`" :disable="ro" /></div>
                <div class="col-8 col-md-3"><AppSelect v-model="t.sort" label="Sort order" :options="sortOptions" :disable="ro" /></div>
                <div class="col-4 col-md-1 text-right">
                  <q-btn v-if="!ro" flat round dense icon="o_delete" color="negative" @click="form.tabs.splice(i, 1)"><q-tooltip>Remove tab</q-tooltip></q-btn>
                </div>
                <div class="col-12"><AppRichText v-model="t.body" :label="`Tab ${i + 1} body`" min-height="8rem" :disable="ro" /></div>
              </div>
            </q-card>
            <div class="row justify-end">
              <q-btn v-if="!ro && form.tabs.length < maxTabs" unelevated color="positive" no-caps icon="o_add" label="Add another tab" @click="addTab" />
            </div>
          </q-tab-panel>

          <!-- ============ SEO ============ -->
          <q-tab-panel name="seo">
            <AppSeoPanel
              entity-type="CmsPage"
              :entity-id="entity?.id"
              :slug="form.slug"
              :fallback-title="form.title"
              :fallback-description="form.body"
              :generate-summary="form.shortDescription"
              :h1-value="h1Loaded ? h1 : undefined"
              fallback-label="page name"
              :disable="ro"
              :run-save="runSave"
            />
          </q-tab-panel>

          <!-- ============ SETTINGS ============ -->
          <q-tab-panel name="settings" class="q-gutter-y-sm">
            <div class="text-subtitle2">Page settings / configuration</div>
            <div class="row q-col-gutter-md">
              <div class="col-12 col-md-6"><AppSelect v-model="form.parentId" label="Parent" :options="parentOptions" :disable="ro" /></div>
              <div class="col-12 col-md-6"><AppTextField v-model="form.title" label="Name" required :v="v$.title" placeholder="e.g. About us" :disable="ro" /></div>
              <div class="col-12">
                <AppTextField
                  v-model="form.slug"
                  label="Page URL"
                  :v="v$.slug"
                  placeholder="e.g. about-us"
                  :readonly="urlLocked"
                  :hint="urlLocked ? 'This page URL is important, and can not be changed.' : 'Website address /shop/page/… — auto-filled from the name until you edit it'"
                  :disable="ro"
                />
              </div>
              <div class="col-12 col-md-6"><AppSelect v-model="form.template" label="View template" :options="templateOptions" :disable="ro" /></div>
              <div v-if="!fields.hidden('class')" class="col-12 col-md-6"><AppTextField v-model="form.cssClass" :label="fields.label('class', 'Custom class')" :hint="fields.helper('class') || 'CSS class added to the page wrapper'" :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppSelect v-model="form.displayInSitemap" label="Display in sitemap?" :options="yesNoOptions" :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppSelect v-model="form.showInTopBar" label="Display in site navigation?" :options="yesNoOptions" :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppTextField v-model="form.menuText" label="Navigation text" hint="If left empty will default to the Name field text." :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppSelect v-model="form.showInFooter" label="Display in footer links?" :options="yesNoOptions" :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppSelect v-model="form.pageGroupId" label="Footer link group" :options="groupOptions" hint="Groups related pages (footer columns)" :disable="ro" /></div>
              <div class="col-12 col-md-4"><AppSelect v-model="form.status" label="Status" :options="pageStatusOptions" :disable="ro" /></div>
              <div class="col-12 col-md-6">
                <q-input v-model="form.activeAt" type="datetime-local" outlined dense stack-label label="Active date/time" hint="Empty = show immediately" :disable="ro" />
              </div>
              <div class="col-12 col-md-6">
                <q-input v-model="form.expireAt" type="datetime-local" outlined dense stack-label label="Expiration date/time" hint="If left empty the page will not expire." :error="!!expireError" :error-message="expireError" :disable="ro" />
              </div>
            </div>

            <template v-if="isSuper">
              <q-separator class="q-my-md" />
              <div class="text-subtitle2 text-orange-9">SuperAdmin only settings</div>
              <div class="text-caption text-grey-7 q-mb-sm">These restrict every other user on this page (PHP “Edreamz Only Settings”).</div>
              <div class="row q-col-gutter-md">
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canEdit" label="Can edit?" :options="yesNoOptions" /></div>
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canDelete" label="Can delete?" :options="yesNoOptions" /></div>
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canEditUrl" label="Can edit URL?" :options="yesNoOptions" /></div>
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canStyle" label="Can add style?" :options="yesNoOptions" /></div>
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canScript" label="Can add script?" :options="yesNoOptions" /></div>
                <div class="col-12 col-sm-6 col-md-4"><AppSelect v-model="form.canHaveSubpages" label="Can have subpages?" :options="yesNoOptions" /></div>
              </div>
            </template>
          </q-tab-panel>

          <!-- ============ WIDGETS ============ -->
          <q-tab-panel name="widgets" class="q-gutter-y-md">
            <PageWidgetsPanel v-if="entity" :page-id="entity.id" :can-write="canWrite" />
          </q-tab-panel>

          <!-- ============ DRAFTS ============ -->
          <q-tab-panel name="drafts">
            <PageDraftsPanel v-if="entity" :page="entity" :drafts="drafts" :can-write="canWrite && !locked" @changed="loadDrafts" @published="onPublished" />
          </q-tab-panel>
        </q-tab-panels>

        <template v-if="isCreate">
          <q-separator />
          <q-card-actions class="q-pa-md">
            <div class="text-caption text-grey-7">Create the page to unlock SEO, widgets and drafts — all auto-saved from then on.</div>
            <q-space />
            <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create page" :loading="creating" @click="create" />
          </q-card-actions>
        </template>
      </q-card>
    </template>

    <AppRecordMeta entity-type="cms-page" :record-id="entity?.id" />
    <DuplicatePageDialog v-if="entity" v-model="dupOpen" :source="entity" :pages="allPages" @duplicated="(p) => router.push({ name: 'cms-page-detail', params: { id: p.id } })" />
  </q-page>
</template>

<script setup>
/*
 * CMS page create + manage (PHP echo/pages/add|edit). Tabs as in PHP: Content (short description, body, header /
 * secondary image, embed, custom styles / scripts, page attributes), Tabs (when "Has Tabs?" is on), SEO, Settings
 * (parent, name, URL, view template, class, sitemap / navigation flags, status, active / expiry dates, and the
 * SuperAdmin-only "Edreamz" locks), Widgets and Drafts. Core fields auto-save (useDetailForm); widgets and drafts
 * save through their own panels.
 */
import { ref, computed, watch, onMounted } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import {
  cmsPageApi, cmsPageGroupApi, statusColor, templateOptions, pageStatusOptions, toLocalInput, fromLocalInput
} from '../api'
import { yesNoOptions } from 'modules/layout/api'
import { debounce } from 'quasar'
import { seoMetadataApi } from 'services/api'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { useEditorFieldSettings } from 'composables/useEditorFieldSettings'
import { useAuthStore } from 'stores/auth'
import { required, maxLength } from 'validators'
import { slugify } from 'src/utils/slug'
import ExtraValuesForm from 'modules/layout/components/ExtraValuesForm.vue'
import DuplicatePageDialog from '../components/DuplicatePageDialog.vue'
import PageWidgetsPanel from '../components/PageWidgetsPanel.vue'
import PageDraftsPanel from '../components/PageDraftsPanel.vue'

const router = useRouter()
const route = useRoute()
const { has } = usePermissions()
const auth = useAuthStore()
const canWrite = computed(() => has('Cms.Write'))
const isSuper = computed(() => auth.roles.includes('SuperAdmin'))
// Labels / helpers / hidden fields from Settings → System (page_*), as on the PHP editor.
const fields = useEditorFieldSettings('page')

const maxTabs = 20
const sortOptions = Array.from({ length: maxTabs }, (_, i) => ({ label: String(i + 1), value: i + 1 }))
const tab = ref(route.query.tab || 'content')

// ---- page attribute configuration + reference data ----
const attrConfig = ref({ hasAttributes: false, hasTabs: false, fields: [] })
const configReady = ref(false)
const enabledAttributes = computed(() => (attrConfig.value.fields || []).filter((f) => f.enabled))
const groups = ref([])
const allPages = ref([])

const configPromise = Promise.all([
  cmsPageApi.attributes().then((c) => { attrConfig.value = c }).catch(() => {}),
  cmsPageGroupApi.list().then((r) => { groups.value = Array.isArray(r) ? r : r?.items || [] }).catch(() => {}),
  cmsPageApi.list({ page: 1, pageSize: 0 }).then((r) => { allPages.value = Array.isArray(r) ? r : r?.items || [] }).catch(() => {})
]).finally(() => { configReady.value = true })

const groupOptions = computed(() => [{ label: '— None —', value: null }, ...groups.value.map((g) => ({ label: g.name, value: g.id }))])

// Parent: pages that can have sub-pages, minus this page and its descendants (PHP buildSelect).
const parentOptions = computed(() => {
  const self = entity.value?.id
  const blocked = new Set(self ? [self] : [])
  let grew = true
  while (grew) {
    grew = false
    for (const p of allPages.value) if (p.parentId && blocked.has(p.parentId) && !blocked.has(p.id)) { blocked.add(p.id); grew = true }
  }
  return [
    { label: 'No parent (top level)', value: null },
    ...allPages.value
      .filter((p) => !blocked.has(p.id) && (p.canHaveSubpages !== false || p.id === form.parentId))
      .map((p) => ({ label: p.title, value: p.id }))
  ]
})

function statusLabel (s) { return s === 'Published' ? 'Active' : s === 'Draft' ? 'Inactive' : s }

function newTab (t = {}, i = 0) {
  return { key: Math.random().toString(36).slice(2), label: t.label || '', body: t.body || '', sort: t.sort || i + 1 }
}
function addTab () { form.tabs.push(newTab({}, form.tabs.length)) }

function buildPayload (f) {
  return {
    title: f.title,
    slug: f.slug || null,
    body: f.body || null,
    pageGroupId: f.pageGroupId || null,
    status: f.status,
    displayOrder: Number(f.displayOrder) || 0,
    showInTopBar: !!f.showInTopBar,
    showInFooter: !!f.showInFooter,
    parentId: f.parentId || null,
    template: f.template || '1column',
    cssClass: f.cssClass || null,
    menuText: f.menuText || null,
    displayInSitemap: !!f.displayInSitemap,
    shortDescription: f.shortDescription || null,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    image2MediaId: f.image2MediaId || null,
    image2Alt: f.image2Alt || null,
    embed: f.embed || null,
    styles: f.styles || null,
    scripts: f.scripts || null,
    activeAtUtc: fromLocalInput(f.activeAt),
    expireAtUtc: fromLocalInput(f.expireAt),
    canEdit: !!f.canEdit,
    canDelete: !!f.canDelete,
    canEditUrl: !!f.canEditUrl,
    canStyle: !!f.canStyle,
    canScript: !!f.canScript,
    canHaveSubpages: !!f.canHaveSubpages,
    tabs: (f.tabs || []).map((t) => ({ label: t.label || '', body: t.body || null, sort: Number(t.sort) || 0 })),
    extra: { ...(f.extra || {}) }
  }
}

const {
  form, v$, entity, loading, creating, isCreate, saveStatus, create, runSave, reload
} = useDetailForm({
  createRouteName: 'cms-page-new',
  detailRouteName: 'cms-page-detail',
  entityLabel: 'page',
  api: {
    get: async (id) => { await configPromise; return cmsPageApi.get(id) },
    create: (p) => cmsPageApi.create(p),
    update: (id, p) => cmsPageApi.update(id, p)
  },
  buildPayload,
  empty: {
    title: '', slug: '', body: '', pageGroupId: null, status: 'Published', displayOrder: 0,
    showInTopBar: false, showInFooter: false, parentId: null, template: '1column', cssClass: '', menuText: '',
    displayInSitemap: true, shortDescription: '', imageMediaId: null, imageUrl: '', imageAlt: '',
    image2MediaId: null, image2Url: '', image2Alt: '', embed: '', styles: '', scripts: '', activeAt: '', expireAt: '',
    canEdit: true, canDelete: true, canEditUrl: true, canStyle: false, canScript: false, canHaveSubpages: true,
    tabs: [], extra: {}, extraPreview: {}
  },
  hydrateForm: (f, e) => {
    f.activeAt = toLocalInput(e.activeAtUtc)
    f.expireAt = toLocalInput(e.expireAtUtc)
    f.tabs = (e.tabs || []).map((t, i) => newTab(t, i))
    f.extra = { ...(e.extra || {}) }
    f.extraPreview = Object.fromEntries(Object.entries(e.extraUploads || {}).map(([k, m]) => [k, m.url]))
    f.template = e.template || '1column'
    f.cssClass = e.cssClass || ''
    f.menuText = e.menuText || ''
    f.shortDescription = e.shortDescription || ''
    f.embed = e.embed || ''
    f.styles = e.styles || ''
    f.scripts = e.scripts || ''
    f.imageUrl = e.imageUrl || ''
    f.image2Url = e.image2Url || ''
    f.imageAlt = e.imageAlt || ''
    f.image2Alt = e.image2Alt || ''
  },
  afterLoad: async () => { await loadDrafts() },
  rules: {
    title: { required, maxLength: maxLength(300) },
    slug: { maxLength: maxLength(300) }
  }
})

const locked = computed(() => !isCreate.value && !!entity.value && !entity.value.canEdit && !isSuper.value)
const ro = computed(() => !canWrite.value || locked.value)
const urlLocked = computed(() => !isCreate.value && !!entity.value && !entity.value.canEditUrl && !isSuper.value)
const mayStyle = computed(() => isSuper.value || !!entity.value?.canStyle)
const mayScript = computed(() => isSuper.value || !!entity.value?.canScript)
const expireError = computed(() => form.activeAt && form.expireAt && form.expireAt <= form.activeAt ? 'Must be after the active date/time' : '')
const previewUrl = computed(() => router.resolve({ name: 'shop-cms-page', params: { slug: entity.value?.slug || form.slug } }).href)

// ---- local slug derivation from the name ----
let lastAutoSlug = ''
watch(() => form.title, (title) => {
  if (urlLocked.value) return
  if (!form.slug || form.slug === lastAutoSlug) {
    lastAutoSlug = slugify(title)
    form.slug = lastAutoSlug
  }
})

// ---- drafts ----
const drafts = ref([])
async function loadDrafts () {
  if (!entity.value?.id) { drafts.value = []; return }
  try { drafts.value = await cmsPageApi.drafts(entity.value.id) } catch { drafts.value = [] }
}
async function onPublished () { await reload(); await loadDrafts() }

const dupOpen = ref(false)

// ---- H1 tag text (PHP shows it at the top of the Content tab; it lives in the page's SEO record) ----
const SEO_KEYS = ['metaTitle', 'metaDescription', 'metaKeywords', 'canonicalUrl', 'h1', 'metaImageMediaId', 'metaOpenGraph', 'metaCustomTags', 'metaFooterTags', 'noIndex']
const h1 = ref('')
const h1Loaded = ref(false)
let h1Saved = ''

async function loadH1 () {
  h1Loaded.value = false
  if (!entity.value?.id) return
  try {
    const dto = await seoMetadataApi.get('CmsPage', entity.value.id)
    h1.value = dto?.h1 || ''
    h1Saved = h1.value
    h1Loaded.value = true
  } catch { /* leave disabled */ }
}

// Merge-save: re-read the SEO record so the other SEO fields are kept, change only the H1.
const saveH1 = debounce(async () => {
  if (!h1Loaded.value || ro.value || !entity.value?.id) return
  const value = (h1.value || '').trim()
  if (value === h1Saved) return
  await runSave(async () => {
    const dto = await seoMetadataApi.get('CmsPage', entity.value.id)
    const body = Object.fromEntries(SEO_KEYS.map((k) => [k, dto?.[k] ?? null]))
    body.h1 = value || null
    await seoMetadataApi.save('CmsPage', entity.value.id, body)
    h1Saved = value
  })
}, 800)
watch(h1, () => saveH1())
watch(() => entity.value?.id, loadH1, { immediate: true })

onMounted(async () => {
  await configPromise
  if (isCreate.value) tab.value = route.query.tab || 'settings'
})
</script>

<style scoped lang="scss">
.app-detail-tabs {
  :deep(.q-tab) { min-height: 44px; }
}
</style>
