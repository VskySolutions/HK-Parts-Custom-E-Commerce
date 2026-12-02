<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? `New ${singular}` : (entity?.name || singular)"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: component?.name || alias, to: { name: 'layout-entries', params: { alias } } },
        { label: isCreate ? `New ${singular}` : (entity?.name || singular) }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-entries', params: { alias } })"
    >
      <template #actions>
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading || !component" color="primary" />
    <q-banner v-if="!loading && component && !isCreate && !entity" class="bg-grey-2 rounded-borders">Entry not found.</q-banner>

    <template v-if="component && (isCreate || entity)">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-7">
          <AppSection title="Content">
            <AppTextField v-model="form.name" :label="component.nameLabel || 'Name'" required :v="v$.name" :disable="!canWrite" />
            <AppTextField v-if="has('slug')" v-model="form.slug" :label="lbl('slug')" :hint="help('slug')" :placeholder="slugify(form.name)" :disable="!canWrite" />
            <AppTextField v-if="has('subtitle')" v-model="form.subtitle" :label="lbl('subtitle')" :hint="help('subtitle')" :disable="!canWrite" />
            <AppRichText v-if="has('summary')" v-model="form.summary" :label="lbl('summary')" :hint="help('summary')" min-height="6rem" />
            <AppRichText v-if="has('body')" v-model="form.body" :label="lbl('body')" :hint="help('body')" min-height="12rem" />
          </AppSection>

          <AppSection v-if="has('url') || has('video') || has('email') || has('phone')" title="Links & contact">
            <template v-if="has('url')">
              <AppTextField v-model="form.url" :label="lbl('url')" :hint="help('url')" :disable="!canWrite" />
              <div class="row q-col-gutter-sm">
                <div class="col-12 col-sm-6"><AppTextField v-model="form.urlLabel" label="URL label" :disable="!canWrite" /></div>
                <div class="col-12 col-sm-6"><AppSelect v-model="form.urlTarget" label="URL target" :options="urlTargetOptions" :disable="!canWrite" /></div>
              </div>
            </template>
            <AppTextField v-if="has('video')" v-model="form.videoUrl" :label="lbl('video')" :hint="help('video')" :disable="!canWrite" />
            <div class="row q-col-gutter-sm">
              <div v-if="has('email')" class="col-12 col-sm-6"><AppTextField v-model="form.email" :label="lbl('email')" :hint="help('email')" type="email" :disable="!canWrite" /></div>
              <div v-if="has('phone')" class="col-12 col-sm-6"><AppTextField v-model="form.phone" :label="lbl('phone')" :hint="help('phone')" :disable="!canWrite" /></div>
            </div>
          </AppSection>

          <AppSection v-if="hasAlt" title="Extra fields">
            <q-toggle v-if="has('altYn')" v-model="form.altYn" :label="lbl('altYn')" :disable="!canWrite" />
            <div v-if="has('altYn') && help('altYn')" class="text-caption text-grey-6 q-mb-sm">{{ help('altYn') }}</div>
            <template v-for="k in ['alt1', 'alt2', 'alt3', 'alt4']" :key="k">
              <AppTextField v-if="has(k)" v-model="form[k]" :label="lbl(k)" :hint="help(k)" :disable="!canWrite" />
            </template>
          </AppSection>

          <AppSection v-if="has('products')" :title="lbl('products')" :subtitle="help('products') || 'Products shown with this entry, in order.'">
            <ProductPicker :exclude-ids="form.products.map((p) => p.id)" :disable="!canWrite" @select="addProduct" />
            <q-list bordered separator class="rounded-borders q-mt-sm">
              <q-item v-for="(p, i) in form.products" :key="p.id" dense>
                <q-item-section>
                  <q-item-label>{{ p.name }}</q-item-label>
                  <q-item-label v-if="p.sku" caption>SKU: {{ p.sku }}</q-item-label>
                </q-item-section>
                <q-item-section v-if="canWrite" side>
                  <div class="row no-wrap">
                    <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="i === 0" @click="form.products = moveInArray(form.products, i, -1)" />
                    <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="i === form.products.length - 1" @click="form.products = moveInArray(form.products, i, 1)" />
                    <q-btn flat round dense size="sm" icon="o_close" color="negative" @click="form.products = form.products.filter((x) => x.id !== p.id)" />
                  </div>
                </q-item-section>
              </q-item>
              <q-item v-if="!form.products.length"><q-item-section class="text-grey-6">No products yet.</q-item-section></q-item>
            </q-list>
          </AppSection>
        </div>

        <div class="col-12 col-md-5">
          <AppSection title="Status & schedule">
            <AppSelect v-if="has('category')" v-model="form.categoryId" :label="lbl('category')" :hint="help('category')" :options="categoryOptions" clearable :disable="!canWrite" />
            <div v-if="has('date') || has('date2')" class="row q-col-gutter-sm">
              <div v-if="has('date')" class="col-6"><AppDateField v-model="form.date" :label="lbl('date')" /></div>
              <div v-if="has('date2')" class="col-6"><AppDateField v-model="form.date2" :label="lbl('date2')" /></div>
            </div>
            <div class="row q-col-gutter-sm">
              <div class="col-6"><AppDateField v-model="form.activeAtUtc" label="Active from" /></div>
              <div class="col-6"><AppDateField v-model="form.expireAtUtc" label="Expires" /></div>
            </div>
            <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
            <q-toggle v-if="has('featured')" v-model="form.isFeatured" :label="lbl('featured')" color="amber-8" :disable="!canWrite" />
          </AppSection>

          <AppSection v-if="has('pages') || has('productCategories') || has('tags')" title="Placement">
            <PageSelect v-if="has('pages')" v-model="form.pageIds" multiple :label="lbl('pages')" :hint="help('pages')" :disable="!canWrite" />
            <CategorySelect v-if="has('productCategories')" v-model="form.productCategoryIds" :label="lbl('productCategories')" :hint="help('productCategories')" :disable="!canWrite" />
            <AppTextField v-if="has('tags')" v-model="form.tags" :label="lbl('tags')" :hint="help('tags') || 'Comma separated'" :disable="!canWrite" />
          </AppSection>

          <AppSection v-if="has('image') || has('image2') || has('document')" title="Media">
            <template v-if="has('image')">
              <AppFileUpload media v-model="form.imageMediaId" v-model:preview-url="form.imageUrl" :label="lbl('image')" :hint="help('image')" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="form.imageAlt" label="Image alt text" :disable="!canWrite" />
            </template>
            <template v-if="has('image2')">
              <q-separator class="q-my-sm" />
              <AppFileUpload media v-model="form.image2MediaId" v-model:preview-url="form.image2Url" :label="lbl('image2')" :hint="help('image2')" accept="image/*" :disable="!canWrite" />
              <AppTextField v-model="form.image2Alt" label="Image 2 alt text" :disable="!canWrite" />
            </template>
            <template v-if="has('document')">
              <q-separator class="q-my-sm" />
              <AppFileUpload media v-model="form.documentMediaId" v-model:preview-url="form.documentUrl" :label="lbl('document')" :hint="help('document')" accept=".pdf,.doc,.docx,.xls,.xlsx,.zip" extensions-label="PDF, Office, ZIP" :single-max-mb="20" :disable="!canWrite" />
              <a v-if="entity?.documentUrl && form.documentMediaId === entity?.documentMediaId" :href="$media(entity.documentUrl)" target="_blank" class="text-caption">{{ entity.documentFileName || 'Open document' }}</a>
            </template>
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" :label="`Create ${singular}`" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Layout → component entry create/manage (PHP components add_entry). Which inputs appear, and their
 * labels/help, come from the component's field settings. Auto-saves like the other detail pages.
 */
import { ref, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { componentApi, componentEntryApi, componentCategoryApi, urlTargetOptions, dayOnly } from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import CategorySelect from 'modules/layout/components/CategorySelect.vue'
import ProductPicker from 'modules/cms-dynamic/components/ProductPicker.vue'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { slugify } from 'src/utils/slug'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength } from 'validators'

const route = useRoute()
const router = useRouter()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))

const alias = computed(() => route.params.alias)
const component = ref(null)
const categories = ref([])
let componentPromise = null

// The component is resolved from the route alias; every API call waits for it (it carries the id).
function ensureComponent () {
  if (!componentPromise || component.value?.alias !== alias.value) {
    componentPromise = componentApi.getByAlias(alias.value).then(async (c) => {
      component.value = c
      const catOn = c.fields.some((f) => f.key === 'category' && f.enabled)
      categories.value = catOn ? await componentCategoryApi.list(c.id) : []
      return c
    })
  }
  return componentPromise
}
watch(alias, () => { componentPromise = null; ensureComponent() }, { immediate: true })

const fieldMap = computed(() => Object.fromEntries((component.value?.fields || []).map((f) => [f.key, f])))
function has (key) { return !!fieldMap.value[key]?.enabled }
function lbl (key) { return fieldMap.value[key]?.label || key }
function help (key) { return fieldMap.value[key]?.help || '' }
const hasAlt = computed(() => ['altYn', 'alt1', 'alt2', 'alt3', 'alt4'].some(has))
const singular = computed(() => (component.value?.nameLabel || 'entry').toLowerCase())
const categoryOptions = computed(() => categories.value.map((c) => ({ label: c.name, value: c.id })))

const entryApi = {
  get: async (id) => componentEntryApi.get((await ensureComponent()).id, id),
  create: async (payload) => componentEntryApi.create((await ensureComponent()).id, payload),
  update: async (id, payload) => componentEntryApi.update((await ensureComponent()).id, id, payload)
}

function addProduct (p) {
  if (!form.products.some((x) => x.id === p.id)) form.products = [...form.products, { id: p.id, name: p.name, sku: p.sku }]
}

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-entry-new',
  detailRouteName: 'layout-entry-detail',
  entityLabel: 'entry',
  api: entryApi,
  buildPayload: (f) => ({
    name: f.name,
    categoryId: f.categoryId || null,
    slug: f.slug || (has('slug') ? slugify(f.name) : null) || null,
    subtitle: f.subtitle || null,
    date: f.date || null,
    date2: f.date2 || null,
    videoUrl: f.videoUrl || null,
    imageMediaId: f.imageMediaId || null,
    imageAlt: f.imageAlt || null,
    image2MediaId: f.image2MediaId || null,
    image2Alt: f.image2Alt || null,
    url: f.url || null,
    urlLabel: f.urlLabel || null,
    urlTarget: f.urlTarget || null,
    documentMediaId: f.documentMediaId || null,
    summary: f.summary || null,
    body: f.body || null,
    email: f.email || null,
    phone: f.phone || null,
    altYn: !!f.altYn,
    alt1: f.alt1 || null,
    alt2: f.alt2 || null,
    alt3: f.alt3 || null,
    alt4: f.alt4 || null,
    tags: f.tags || null,
    isFeatured: !!f.isFeatured,
    activeAtUtc: f.activeAtUtc || null,
    expireAtUtc: f.expireAtUtc || null,
    isActive: f.isActive,
    productIds: (f.products || []).map((p) => p.id),
    productCategoryIds: f.productCategoryIds || [],
    pageIds: f.pageIds || []
  }),
  empty: {
    name: '', categoryId: null, slug: '', subtitle: '', date: '', date2: '', videoUrl: '',
    imageMediaId: null, imageUrl: '', imageAlt: '', image2MediaId: null, image2Url: '', image2Alt: '',
    url: '', urlLabel: '', urlTarget: '', documentMediaId: null, documentUrl: '',
    summary: '', body: '', email: '', phone: '', altYn: false, alt1: '', alt2: '', alt3: '', alt4: '',
    tags: '', isFeatured: false, activeAtUtc: '', expireAtUtc: '', isActive: true,
    products: [], productCategoryIds: [], pageIds: []
  },
  hydrateForm: (f, e) => {
    f.date = dayOnly(e.date)
    f.date2 = dayOnly(e.date2)
    f.activeAtUtc = dayOnly(e.activeAtUtc)
    f.expireAtUtc = dayOnly(e.expireAtUtc)
    f.products = (e.products || []).map((p) => ({ id: p.id, name: p.name, sku: p.sku }))
    f.productCategoryIds = (e.productCategories || []).map((c) => c.id)
    f.pageIds = (e.pages || []).map((p) => p.id)
  },
  rules: { name: { required, maxLength: maxLength(300) } }
})
</script>
