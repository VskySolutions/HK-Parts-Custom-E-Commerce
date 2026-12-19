<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? `New ${singular}` : (entity?.name || singular)"
      :breadcrumbs="breadcrumbs"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push(listRoute)"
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
      <q-card flat bordered class="app-section">
        <q-tabs v-model="tab" align="left" active-color="primary" indicator-color="primary" class="text-grey-7 app-detail-tabs" no-caps inline-label>
          <q-tab name="content" icon="o_article" label="Content" />
          <q-tab v-if="has('hours')" name="hours" icon="o_schedule" label="Hours" />
          <q-tab v-if="has('seo')" name="seo" icon="o_search" label="SEO" :disable="isCreate" />
          <q-tab v-if="has('category')" name="categories" icon="o_category" label="Categories" />
          <q-tab v-if="relatedComponents.length" name="relations" icon="o_hub" label="Component Relations" />
          <q-tab v-if="has('products') || has('productCategories')" name="catalog" icon="o_inventory_2" label="Catalog Assn." />
          <q-tab v-if="has('pages')" name="pages" icon="o_description" label="Page Assn." />
          <q-tab v-if="has('comments')" name="comments" icon="o_forum" :disable="isCreate" :label="commentsLabel" />
        </q-tabs>
        <q-separator />

        <q-tab-panels v-model="tab" animated keep-alive>
          <!-- ============ CONTENT (PHP: Entry Settings / Entry Information) ============ -->
          <q-tab-panel name="content">
            <div class="row q-col-gutter-md">
              <div class="col-12" :class="{ 'col-md-7': hasMedia }">
                <div class="text-subtitle2 q-mb-sm">Entry settings</div>
                <div class="row q-col-gutter-sm">
                  <div class="col-12 col-sm-6"><AppTextField v-model="form.name" :label="component.nameLabel || 'Name'" required :v="v$.name" :disable="!canWrite" /></div>
                  <div class="col-12 col-sm-6"><AppTextField v-model="form.alias" required :v="v$.alias" label="Alias" :placeholder="aliasOf(form.name)" hint="Recommended to use the auto-generated alias. Do not use spaces." :disable="!canWrite" /></div>
                </div>
                <AppTextField v-if="has('slug')" v-model="form.slug" :label="lbl('slug')" :hint="help('slug') || slugHint" :placeholder="slugify(form.name)" :disable="!canWrite" />
                <div class="row q-col-gutter-sm items-start">
                  <div class="col-6 col-sm-4"><AppDateField v-model="form.activeAtUtc" label="Active date" required :v="v$.activeAtUtc" /></div>
                  <div class="col-6 col-sm-4"><AppDateField v-model="form.expireAtUtc" label="Expiration date" hint="If left empty the entry will not expire." /></div>
                  <div class="col-12 col-sm-4 q-mt-lg"><q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" /></div>
                </div>

                <q-separator class="q-my-md" />
                <div class="text-subtitle2 q-mb-sm">Entry information</div>
                <AppTextField v-model="form.h1Tag" label="H1 Tag" :placeholder="h1Placeholder" :disable="!canWrite" />
                <AppTextField v-if="has('subtitle')" v-model="form.subtitle" :label="lbl('subtitle')" :hint="help('subtitle')" :disable="!canWrite" />
                <div v-if="has('date') || has('date2')" class="row q-col-gutter-sm">
                  <div v-if="has('date')" class="col-6"><AppDateField v-model="form.date" :label="lbl('date')" :hint="help('date')" /></div>
                  <div v-if="has('date2')" class="col-6"><AppDateField v-model="form.date2" :label="lbl('date2')" :hint="help('date2')" /></div>
                </div>
                <template v-if="has('url')">
                  <AppTextField v-model="form.url" :label="lbl('url')" :hint="help('url')" :disable="!canWrite" />
                  <div class="row q-col-gutter-sm">
                    <div class="col-12 col-sm-6"><AppTextField v-model="form.urlLabel" label="Label" :disable="!canWrite" /></div>
                    <div class="col-12 col-sm-6"><AppSelect v-model="form.urlTarget" label="Target" :options="urlTargetOptions" :disable="!canWrite" /></div>
                  </div>
                </template>
                <div v-if="has('email') || has('phone')" class="row q-col-gutter-sm">
                  <div v-if="has('email')" class="col-12 col-sm-6"><AppTextField v-model="form.email" :label="lbl('email')" :hint="help('email')" type="email" :disable="!canWrite" /></div>
                  <div v-if="has('phone')" class="col-12 col-sm-6"><AppTextField v-model="form.phone" :label="lbl('phone')" :hint="help('phone')" :disable="!canWrite" /></div>
                </div>
                <AppTextField v-if="has('video')" v-model="form.videoUrl" :label="lbl('video')" :hint="help('video')" :disable="!canWrite" />
                <div v-if="has('featured') || has('altYn')" class="row q-col-gutter-sm">
                  <div v-if="has('featured')" class="col-12 col-sm-6"><q-toggle v-model="form.isFeatured" :label="lbl('featured')" color="amber-8" :disable="!canWrite" /></div>
                  <div v-if="has('altYn')" class="col-12 col-sm-6"><q-toggle v-model="form.altYn" :label="lbl('altYn')" :disable="!canWrite" /></div>
                </div>
                <template v-for="k in ['alt1', 'alt2', 'alt3', 'alt4']" :key="k">
                  <AppTextField v-if="has(k)" v-model="form[k]" :label="lbl(k)" :hint="help(k)" :disable="!canWrite" />
                </template>
                <template v-if="has('summary')">
                  <AppTextField v-if="has('summaryHeading')" v-model="form.summaryHeading" :label="lbl('summaryHeading')" :hint="help('summaryHeading')" :disable="!canWrite" />
                  <AppRichText v-model="form.summary" :label="lbl('summary')" :hint="help('summary')" min-height="6rem" />
                </template>
                <template v-if="has('body')">
                  <AppTextField v-if="has('bodyHeading')" v-model="form.bodyHeading" :label="lbl('bodyHeading')" :hint="help('bodyHeading')" :disable="!canWrite" />
                  <AppRichText v-model="form.body" :label="lbl('body')" :hint="help('body')" min-height="12rem" />
                </template>
                <AppTextField v-if="has('tags')" v-model="form.tags" :label="lbl('tags')" :hint="help('tags') || 'Comma separated'" :disable="!canWrite" />

                <!-- PHP has_address / has_latlong -->
                <template v-if="has('address') || has('latLong')">
                  <q-separator class="q-my-md" />
                  <div class="text-subtitle2 q-mb-sm">Location</div>
                  <template v-if="has('address')">
                    <div class="row q-col-gutter-sm">
                      <div class="col-12 col-sm-8"><AppTextField v-model="form.address1" label="Street Address" :disable="!canWrite" /></div>
                      <div class="col-12 col-sm-4"><AppTextField v-model="form.address2" label="Suite/Apt." :disable="!canWrite" /></div>
                      <div class="col-12 col-sm-5"><AppTextField v-model="form.city" label="City" :disable="!canWrite" /></div>
                      <div class="col-6 col-sm-4"><AppTextField v-model="form.state" label="State" :disable="!canWrite" /></div>
                      <div class="col-6 col-sm-3"><AppTextField v-model="form.zip" label="Zip Code" :disable="!canWrite" /></div>
                    </div>
                  </template>
                  <div v-if="has('latLong')" class="row q-col-gutter-sm">
                    <div class="col-6"><AppTextField v-model="form.latitude" label="Latitude" type="number" step="any" :v="v$.latitude" placeholder="e.g. 37.270970" :disable="!canWrite" /></div>
                    <div class="col-6"><AppTextField v-model="form.longitude" label="Longitude" type="number" step="any" :v="v$.longitude" placeholder="e.g. -79.941427" :disable="!canWrite" /></div>
                  </div>
                </template>

                <!-- PHP Extra Fields tab slots -->
                <template v-if="extrasOn.length">
                  <q-separator class="q-my-md" />
                  <div class="text-subtitle2 q-mb-sm">Additional information</div>
                  <template v-for="x in extrasOn" :key="x.key">
                    <AppTextField v-if="x.type === 'text'" v-model="form.extra[x.key]" :label="x.label" :hint="x.help" :disable="!canWrite" />
                    <template v-else-if="x.type === 'wysiwyg'">
                      <AppTextField v-if="x.showHeading" v-model="form.extra[x.key + 'Heading']" :label="`${x.label} Heading`" :disable="!canWrite" />
                      <AppRichText v-model="form.extra[x.key]" :label="x.label" :hint="x.help" min-height="8rem" />
                    </template>
                    <div v-else-if="x.type === 'yesno'" class="q-mb-sm">
                      <q-toggle :model-value="form.extra[x.key] === '1'" :label="x.label" :disable="!canWrite" @update:model-value="(v) => (form.extra[x.key] = v ? '1' : '0')" />
                      <div v-if="x.help" class="text-caption text-grey-6">{{ x.help }}</div>
                    </div>
                    <template v-else-if="x.type === 'select'">
                      <AppSelect v-if="x.selectType !== 'checkboxes'" v-model="form.extra[x.key]" :label="x.label" :hint="x.help" :options="[{ label: '—', value: '' }, ...parseSelectOptions(x.options)]" :disable="!canWrite" />
                      <div v-else class="q-mb-sm">
                        <div class="text-caption text-weight-medium">{{ x.label }}</div>
                        <q-option-group inline type="checkbox" :options="parseSelectOptions(x.options)" :model-value="splitValues(form.extra[x.key])" :disable="!canWrite" @update:model-value="(v) => (form.extra[x.key] = v.join(','))" />
                        <div v-if="x.help" class="text-caption text-grey-6">{{ x.help }}</div>
                      </div>
                    </template>
                    <AppFileUpload v-else-if="x.type === 'upload'" media v-model="form.extra[x.key]" v-model:preview-url="form.extraPreview[x.key]" :label="x.label" :hint="x.help" accept="image/*,.pdf,.doc,.docx,.xls,.xlsx,.csv,.txt,.zip,.mp3,.mp4" extensions-label="Images, PDF, Office, ZIP, audio/video" :single-max-mb="20" :disable="!canWrite" />
                    <template v-else-if="x.type === 'textarea'">
                      <AppTextField v-if="x.showHeading" v-model="form.extra[x.key + 'Heading']" :label="`${x.label} Heading`" :disable="!canWrite" />
                      <AppTextField v-model="form.extra[x.key]" :label="x.label" :hint="x.help" type="textarea" autogrow :disable="!canWrite" />
                    </template>
                  </template>
                </template>
              </div>

              <div v-if="hasMedia" class="col-12 col-md-5">
                <div class="text-subtitle2 q-mb-sm">Media</div>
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
              </div>
            </div>
          </q-tab-panel>

          <!-- ============ HOURS (PHP has_hours) ============ -->
          <q-tab-panel v-if="has('hours')" name="hours">
            <div class="text-caption text-grey-7 q-mb-sm">Times are in {{ timezoneLabel }}. Leave a day empty when closed.</div>
            <q-markup-table flat dense bordered separator="horizontal" class="hours-table">
              <thead>
                <tr><th class="text-left">Day</th><th class="text-left">Start</th><th class="text-left">End</th><th class="text-left">Lunch start</th><th class="text-left">Lunch end</th></tr>
              </thead>
              <tbody>
                <tr v-for="d in form.hours" :key="d.day">
                  <td class="text-capitalize text-weight-medium">{{ d.day }}</td>
                  <td v-for="k in ['start', 'end', 'lunchStart', 'lunchEnd']" :key="k">
                    <q-input v-model="d[k]" type="time" dense borderless clearable :disable="!canWrite" />
                  </td>
                </tr>
              </tbody>
            </q-markup-table>
          </q-tab-panel>

          <!-- ============ COMPONENT RELATIONS (PHP siblings) ============ -->
          <q-tab-panel v-if="relatedComponents.length" name="relations">
            <div v-for="rc in relatedComponents" :key="rc.componentId" class="q-mb-lg">
              <div class="text-subtitle2 q-mb-xs">Related {{ rc.name }}</div>
              <q-input v-model="relSearch[rc.componentId]" dense outlined clearable placeholder="Search" class="q-mb-sm" style="max-width: 320px">
                <template #prepend><q-icon name="o_search" /></template>
              </q-input>
              <q-list bordered separator dense class="rounded-borders rel-list">
                <q-item v-for="opt in relOptions(rc)" :key="opt.id" tag="label">
                  <q-item-section side><q-checkbox :model-value="form.relatedIds.includes(opt.id)" dense :disable="!canWrite" @update:model-value="(v) => toggleRelation(opt.id, v)" /></q-item-section>
                  <q-item-section>{{ opt.name }}</q-item-section>
                </q-item>
                <q-item v-if="!relOptions(rc).length"><q-item-section class="text-grey-6">No entries.</q-item-section></q-item>
              </q-list>
              <template v-if="rc.isSortable && selectedOf(rc).length > 1">
                <div class="text-caption text-weight-medium q-mt-sm">Selected order</div>
                <q-list bordered separator dense class="rounded-borders">
                  <q-item v-for="(opt, i) in selectedOf(rc)" :key="opt.id">
                    <q-item-section>{{ opt.name }}</q-item-section>
                    <q-item-section v-if="canWrite" side>
                      <div class="row no-wrap">
                        <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="i === 0" @click="moveRelation(rc, i, -1)" />
                        <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="i === selectedOf(rc).length - 1" @click="moveRelation(rc, i, 1)" />
                      </div>
                    </q-item-section>
                  </q-item>
                </q-list>
              </template>
            </div>
          </q-tab-panel>

          <!-- ============ SEO (PHP has_seo) ============ -->
          <q-tab-panel v-if="has('seo')" name="seo">
            <AppSeoPanel
              entity-type="ComponentEntry"
              :entity-id="entity?.id"
              :slug="form.slug"
              :fallback-title="form.h1Tag || form.name"
              :fallback-description="form.summary || form.body"
              hide-h1
              :disable="!canWrite"
              :run-save="runSave"
            />
          </q-tab-panel>

          <!-- ============ CATEGORIES (PHP Category Association: several per entry) ============ -->
          <q-tab-panel v-if="has('category')" name="categories">
            <div class="text-subtitle2 q-mb-sm">{{ lbl('category') }}</div>
            <div v-if="!categoryOptions.length" class="text-grey-6">This component has no categories yet. Add them from the entries list (Categories button).</div>
            <template v-else>
              <!-- PHP Categories search box: filters the list; ticked categories that are hidden stay ticked. -->
              <q-input v-model="categorySearch" dense outlined clearable debounce="150" label="Search categories" class="q-mb-sm" style="max-width: 360px">
                <template #prepend><q-icon name="o_search" /></template>
              </q-input>
              <div v-if="!filteredCategoryOptions.length" class="text-grey-6 q-pa-sm">No categories match the search.</div>
              <q-option-group v-else v-model="form.categoryIds" :options="filteredCategoryOptions" type="checkbox" :disable="!canWrite" />
            </template>
            <div v-if="help('category')" class="text-caption text-grey-6 q-mt-sm">{{ help('category') }}</div>
            <!-- Manage Components → Associations → Category Sort = "Sort categories by entry" (PHP "Sort Selected") -->
            <template v-if="component.sortByCategory === 2 && form.categoryIds.length > 1">
              <div class="text-subtitle2 q-mt-md q-mb-xs">Selected order</div>
              <div class="text-caption text-grey-6 q-mb-sm">The first category is this {{ singular }}'s main category.</div>
              <q-list bordered separator dense class="rounded-borders" style="max-width: 480px">
                <q-item v-for="(cid, i) in form.categoryIds" :key="cid">
                  <q-item-section avatar class="text-grey-6">{{ i + 1 }}</q-item-section>
                  <q-item-section>{{ categoryName(cid) }}</q-item-section>
                  <q-item-section v-if="canWrite" side>
                    <div class="row no-wrap">
                      <q-btn flat round dense size="sm" icon="o_arrow_upward" :disable="i === 0" @click="form.categoryIds = moveInArray(form.categoryIds, i, -1)" />
                      <q-btn flat round dense size="sm" icon="o_arrow_downward" :disable="i === form.categoryIds.length - 1" @click="form.categoryIds = moveInArray(form.categoryIds, i, 1)" />
                    </div>
                  </q-item-section>
                </q-item>
              </q-list>
            </template>
          </q-tab-panel>

          <!-- ============ CATALOG ASSN. (PHP Product Category Association + Related Products) ============ -->
          <q-tab-panel v-if="has('products') || has('productCategories')" name="catalog">
            <!-- PHP shows Categories / Products sub-tabs when the component has both. -->
            <q-tabs
              v-if="has('productCategories') && has('products')"
              v-model="catalogTab"
              dense no-caps inline-label align="left"
              active-color="primary" indicator-color="primary" class="q-mb-md"
            >
              <q-tab name="categories" icon="o_account_tree" :label="`Categories (${form.productCategoryIds.length})`" />
              <q-tab name="products" icon="o_inventory_2" :label="`Products (${form.products.length})`" />
            </q-tabs>
            <template v-if="has('productCategories') && (!has('products') || catalogTab === 'categories')">
              <div class="text-subtitle2 q-mb-sm">{{ lbl('productCategories') === 'Product categories' ? 'Product category association' : lbl('productCategories') }}</div>
              <CategoryTreeChecklist v-model="form.productCategoryIds" :hint="help('productCategories')" :disable="!canWrite" />
            </template>
            <template v-if="has('products') && (!has('productCategories') || catalogTab === 'products')">
              <div class="text-subtitle2 q-mb-xs">{{ lbl('products') === 'Products' ? 'Related products' : lbl('products') }}</div>
              <div class="text-caption text-grey-6 q-mb-sm">{{ help('products') || 'Products shown with this entry, in order.' }}</div>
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
            </template>
          </q-tab-panel>

          <!-- ============ PAGE ASSN. ============ -->
          <q-tab-panel v-if="has('pages')" name="pages">
            <PageSelect v-model="form.pageIds" multiple :label="lbl('pages')" :hint="help('pages')" :disable="!canWrite" />
          </q-tab-panel>

          <!-- ============ COMMENTS (PHP has_comments) ============ -->
          <q-tab-panel v-if="has('comments') && entity" name="comments">
            <CommentsPanel :component-id="component.id" :entry-id="entity.id" :can-write="canWrite" @changed="(n) => { if (entity) entity.pendingCommentCount = n }" />
          </q-tab-panel>
        </q-tab-panels>
      </q-card>

      <div v-if="isCreate" class="row justify-end q-mt-md">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" :label="`Create ${singular}`" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Layout → component entry create/manage (PHP components add_entry). Tabs as in PHP: Content, SEO (has_seo),
 * Categories (several per entry), Catalog Assn., Page Assn. and Comments. Which inputs appear, and their
 * labels/help, come from the component's field settings. Auto-saves like the other detail pages.
 */
import { ref, reactive, computed, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  componentApi, componentEntryApi, componentCategoryApi, urlTargetOptions, dayOnly, parseSelectOptions, weekDays,
  hoursTimezoneOptions, pageItems
} from 'modules/layout/api'
import PageSelect from 'modules/layout/components/PageSelect.vue'
import CategoryTreeChecklist from 'modules/layout/components/CategoryTreeChecklist.vue'
import CommentsPanel from 'modules/layout/components/CommentsPanel.vue'
import ProductPicker from 'modules/cms-dynamic/components/ProductPicker.vue'
import { moveInArray } from 'modules/cms-dynamic/reorder'
import { slugify } from 'src/utils/slug'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength, minValue, maxValue } from 'validators'

const route = useRoute()
const router = useRouter()
const perms = usePermissions()
const canWrite = computed(() => perms.has('Cms.Write'))

const alias = computed(() => route.params.alias)
const component = ref(null)
const categories = ref([])
let componentPromise = null

// Related components (Associations → Related Components) with their entries, for the Component Relations tab.
const relatedComponents = ref([])
const relSearch = reactive({})

// The component is resolved from the route alias; every API call waits for it (it carries the id).
function ensureComponent () {
  if (!componentPromise || component.value?.alias !== alias.value) {
    componentPromise = componentApi.getByAlias(alias.value).then(async (c) => {
      component.value = c
      const catOn = c.fields.some((f) => f.key === 'category' && f.enabled)
      categories.value = catOn ? await componentCategoryApi.list(c.id) : []
      loadRelatedComponents(c)
      if (c.parentId) loadParentEntry(c)
      return c
    })
  }
  return componentPromise
}

async function loadRelatedComponents (c) {
  relatedComponents.value = []
  if (!c.relatedComponents?.length) return
  const all = await componentApi.list()
  relatedComponents.value = await Promise.all(c.relatedComponents.map(async (r) => {
    const def = all.find((x) => x.id === r.componentId)
    const { items } = pageItems(await componentEntryApi.list(r.componentId, { page: 1, pageSize: 0 }))
    return { ...r, name: def?.name || 'entries', entries: items.map((e) => ({ id: e.id, name: e.name })) }
  }))
}

// ---- sub-components: entries belong to an entry of the parent component (PHP parent_id) ----
const parentEntryId = computed(() => entity.value?.parentEntryId || route.query.parent || null)
const parentEntry = ref(null)
async function loadParentEntry (c) {
  const pid = entity.value?.parentEntryId || route.query.parent
  if (!pid || !c.parentId) return
  try { parentEntry.value = await componentEntryApi.get(c.parentId, pid) } catch { parentEntry.value = null }
}
const listRoute = computed(() => ({
  name: 'layout-entries',
  params: { alias: alias.value },
  query: parentEntryId.value ? { parent: parentEntryId.value } : {}
}))
const breadcrumbs = computed(() => {
  const c = component.value
  const crumbs = [{ label: 'Home', icon: 'o_home', to: '/dashboard' }]
  if (c?.parentId) {
    crumbs.push({ label: c.parentName || 'Parent', to: { name: 'layout-entries', params: { alias: c.parentAlias } } })
    if (parentEntry.value) crumbs.push({ label: parentEntry.value.name, to: { name: 'layout-entry-detail', params: { alias: c.parentAlias, id: parentEntry.value.id } } })
  }
  crumbs.push({ label: c?.name || alias.value, to: listRoute.value })
  crumbs.push({ label: isCreate.value ? `New ${singular.value}` : (entity.value?.name || singular.value) })
  return crumbs
})
watch(alias, () => { componentPromise = null; ensureComponent() }, { immediate: true })

const fieldMap = computed(() => Object.fromEntries((component.value?.fields || []).map((f) => [f.key, f])))
function has (key) { return !!fieldMap.value[key]?.enabled }
function lbl (key) { return fieldMap.value[key]?.label || key }
function help (key) { return fieldMap.value[key]?.help || '' }
const singular = computed(() => (component.value?.nameLabel || 'entry').toLowerCase())
const categoryOptions = computed(() => categories.value.map((c) => ({ label: c.name, value: c.id })))
function categoryName (id) { return categories.value.find((c) => c.id === id)?.name || 'Category' }
const categorySearch = ref('')
const filteredCategoryOptions = computed(() => {
  const needle = (categorySearch.value || '').trim().toLowerCase()
  return needle ? categoryOptions.value.filter((o) => (o.label || '').toLowerCase().includes(needle)) : categoryOptions.value
})
const extrasOn = computed(() => (component.value?.extraFields || []).filter((x) => x.enabled))
const timezoneLabel = computed(() => hoursTimezoneOptions.find((o) => o.value === component.value?.hoursTimezone)?.label || component.value?.hoursTimezone || 'Eastern Time')
function splitValues (v) { return String(v || '').split(',').map((s) => s.trim()).filter(Boolean) }

function relOptions (rc) {
  const term = (relSearch[rc.componentId] || '').toLowerCase()
  return rc.entries.filter((e) => e.id !== entity.value?.id && (!term || e.name.toLowerCase().includes(term)))
}
function selectedOf (rc) {
  return form.relatedIds.map((id) => rc.entries.find((e) => e.id === id)).filter(Boolean)
}
function toggleRelation (id, on) {
  form.relatedIds = on ? [...form.relatedIds, id] : form.relatedIds.filter((x) => x !== id)
}
// Moves an entry within its component's selection; the other components' picks keep their places.
function moveRelation (rc, index, direction) {
  const mine = selectedOf(rc).map((e) => e.id)
  const next = moveInArray(mine, index, direction)
  let i = 0
  form.relatedIds = form.relatedIds.map((id) => (mine.includes(id) ? next[i++] : id))
}
const hasMedia = computed(() => has('image') || has('image2') || has('document'))
const tab = ref('content')
const catalogTab = ref('categories') // Catalog Assn. sub-tab (PHP: Categories first)
const h1Placeholder = computed(() => `Defaults to the ${(component.value?.nameLabel || 'name').toLowerCase()}`)
// Only Media entries have a storefront page.
const slugHint = computed(() => alias.value === 'media' ? 'Shown at /shop/media/{page URL}' : '')
const commentsLabel = computed(() => {
  const n = entity.value?.pendingCommentCount || 0
  return n ? `Comments (${n} pending)` : 'Comments'
})

// PHP alias rule: lower-case, spaces become dashes, other punctuation is dropped (matches the API).
function aliasOf (value) {
  return (value || '').trim().toLowerCase().replace(/\s/g, '-').replace(/[^\p{L}\p{N}_-]/gu, '')
}

const entryApi = {
  get: async (id) => componentEntryApi.get((await ensureComponent()).id, id),
  create: async (payload) => componentEntryApi.create((await ensureComponent()).id, payload),
  update: async (id, payload) => componentEntryApi.update((await ensureComponent()).id, id, payload)
}

function addProduct (p) {
  if (!form.products.some((x) => x.id === p.id)) form.products = [...form.products, { id: p.id, name: p.name, sku: p.sku }]
}

const { form, v$, entity, loading, creating, isCreate, saveStatus, create, runSave } = useDetailForm({
  createRouteName: 'layout-entry-new',
  detailRouteName: 'layout-entry-detail',
  entityLabel: 'entry',
  api: entryApi,
  buildPayload: (f) => ({
    name: f.name,
    alias: f.alias || aliasOf(f.name) || null,
    h1Tag: f.h1Tag || null,
    summaryHeading: f.summaryHeading || null,
    bodyHeading: f.bodyHeading || null,
    categoryIds: f.categoryIds || [],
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
    pageIds: f.pageIds || [],
    parentEntryId: parentEntryId.value || null,
    address1: f.address1 || null,
    address2: f.address2 || null,
    city: f.city || null,
    state: f.state || null,
    zip: f.zip || null,
    latitude: f.latitude === '' || f.latitude == null ? null : Number(f.latitude),
    longitude: f.longitude === '' || f.longitude == null ? null : Number(f.longitude),
    hours: has('hours') ? (f.hours || []).map((d) => ({ day: d.day, start: d.start || null, end: d.end || null, lunchStart: d.lunchStart || null, lunchEnd: d.lunchEnd || null })) : null,
    extra: { ...(f.extra || {}) },
    relatedEntryIds: relatedComponents.value.length || (entity.value?.relations || []).length ? (f.relatedIds || []) : null
  }),
  empty: {
    name: '', alias: '', h1Tag: '', summaryHeading: '', bodyHeading: '', categoryIds: [], slug: '', subtitle: '', date: '', date2: '', videoUrl: '',
    imageMediaId: null, imageUrl: '', imageAlt: '', image2MediaId: null, image2Url: '', image2Alt: '',
    url: '', urlLabel: '', urlTarget: '', documentMediaId: null, documentUrl: '',
    summary: '', body: '', email: '', phone: '', altYn: false, alt1: '', alt2: '', alt3: '', alt4: '',
    tags: '', isFeatured: false, activeAtUtc: '', expireAtUtc: '', isActive: true,
    products: [], productCategoryIds: [], pageIds: [],
    address1: '', address2: '', city: '', state: '', zip: '', latitude: '', longitude: '',
    hours: weekDays.map((day) => ({ day, start: '', end: '', lunchStart: '', lunchEnd: '' })),
    extra: {}, extraPreview: {}, relatedIds: []
  },
  hydrateForm: (f, e) => {
    f.date = dayOnly(e.date)
    f.date2 = dayOnly(e.date2)
    f.activeAtUtc = dayOnly(e.activeAtUtc)
    f.expireAtUtc = dayOnly(e.expireAtUtc)
    f.products = (e.products || []).map((p) => ({ id: p.id, name: p.name, sku: p.sku }))
    f.productCategoryIds = (e.productCategories || []).map((c) => c.id)
    f.pageIds = (e.pages || []).map((p) => p.id)
    f.categoryIds = (e.categories || []).map((c) => c.id)
    f.latitude = e.latitude ?? ''
    f.longitude = e.longitude ?? ''
    f.hours = weekDays.map((day) => {
      const d = (e.hours || []).find((x) => x.day === day) || {}
      return { day, start: d.start || '', end: d.end || '', lunchStart: d.lunchStart || '', lunchEnd: d.lunchEnd || '' }
    })
    f.extra = { ...(e.extra || {}) }
    f.extraPreview = Object.fromEntries(Object.entries(e.extraUploads || {}).map(([k, m]) => [k, m.url]))
    f.relatedIds = (e.relations || []).map((r) => r.id)
  },
  rules: {
    name: { required, maxLength: maxLength(300) },
    alias: { required, maxLength: maxLength(300) },
    activeAtUtc:{ required },
    latitude: { minValue: minValue(-90), maxValue: maxValue(90) },
    longitude: { minValue: minValue(-180), maxValue: maxValue(180) }
  }
})

// Edit page opened without ?parent: the parent entry is known once the entry has loaded.
watch(() => entity.value?.parentEntryId, () => { if (component.value) loadParentEntry(component.value) })
</script>

<style scoped>
.hours-table td { vertical-align: middle; }
.rel-list { max-height: 300px; overflow-y: auto; }
</style>
