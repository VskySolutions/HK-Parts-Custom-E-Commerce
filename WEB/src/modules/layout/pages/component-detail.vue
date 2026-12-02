<template>
  <q-page class="app-page">
    <AppDetailHeader
      :title="isCreate ? 'New component' : (entity?.name || 'Component')"
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Manage Components', to: { name: 'layout-components' } },
        { label: isCreate ? 'New component' : (entity?.name || 'Component') }
      ]"
      :status="!isCreate && entity ? (form.isActive ? 'Active' : 'Inactive') : ''"
      :status-color="form.isActive ? 'positive' : 'grey'"
      show-back
      @back="router.push({ name: 'layout-components' })"
    >
      <template #actions>
        <q-btn v-if="!isCreate && entity" flat color="primary" no-caps icon="o_list" label="Entries" class="q-mr-sm" @click="router.push({ name: 'layout-entries', params: { alias: entity.alias } })" />
        <q-chip v-if="saveStatus" :icon="saveStatus.icon" :color="saveStatus.chip" :text-color="saveStatus.text" square dense class="q-mr-sm text-caption">
          <q-spinner v-if="saveStatus.spin" size="14px" class="q-mr-xs" />{{ saveStatus.label }}
        </q-chip>
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" color="primary" />
    <q-banner v-if="!loading && !isCreate && !entity" class="bg-grey-2 rounded-borders">Component not found.</q-banner>

    <template v-if="isCreate || entity">
      <div class="row q-col-gutter-md">
        <div class="col-12 col-md-4">
          <AppSection title="Settings">
            <AppTextField v-model="form.name" label="Name" required :v="v$.name" hint="Shown in the Layout menu" :disable="!canWrite" />
            <AppTextField v-model="form.alias" label="Alias" required :v="v$.alias" :placeholder="slugify(form.name)" hint="URL key, e.g. testimonials. Lower-case letters, numbers and '-'" :disable="!canWrite" />
            <AppTextField v-model="form.nameLabel" label="Label for the name field" placeholder="Name" hint="e.g. Author, Title, Feature" :disable="!canWrite" />
            <AppTextField v-model="form.menuIcon" label="Menu icon" placeholder="o_widgets" hint="Material icon name" :disable="!canWrite">
              <template #append><q-icon :name="form.menuIcon || 'o_widgets'" /></template>
            </AppTextField>
            <div class="row q-col-gutter-sm">
              <div class="col-7"><AppSelect v-model="form.orderBy" label="Storefront order" :options="entryOrderOptions" :disable="!canWrite" /></div>
              <div class="col-5 q-pt-md"><q-toggle v-model="form.orderDescending" label="Descending" :disable="!canWrite" /></div>
            </div>
            <q-toggle v-model="form.isActive" label="Active (shown in the menu)" color="primary" :disable="!canWrite" />
          </AppSection>
        </div>

        <div class="col-12 col-md-8">
          <AppSection title="Entry fields" subtitle="Name, status, schedule and order are always available. Switch on the extra fields this component needs and relabel them.">
            <q-markup-table flat dense bordered separator="horizontal" class="layout-fields">
              <thead>
                <tr><th class="text-left" style="width: 70px">Use</th><th class="text-left" style="width: 160px">Field</th><th class="text-left">Label</th><th class="text-left">Help text</th></tr>
              </thead>
              <tbody>
                <tr v-for="f in form.fields" :key="f.key" :class="{ 'text-grey-5': !f.enabled }">
                  <td><q-checkbox v-model="f.enabled" dense :disable="!canWrite" /></td>
                  <td class="text-caption">{{ defaultLabel(f.key) }}</td>
                  <td><q-input v-model="f.label" dense borderless :placeholder="defaultLabel(f.key)" :disable="!canWrite || !f.enabled" /></td>
                  <td><q-input v-model="f.help" dense borderless placeholder="Optional" :disable="!canWrite || !f.enabled" /></td>
                </tr>
              </tbody>
            </q-markup-table>
          </AppSection>
        </div>
      </div>
      <div v-if="isCreate" class="row justify-end">
        <q-btn v-if="canWrite" unelevated color="primary" no-caps icon="o_check" label="Create component" :loading="creating" @click="create" />
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Layout → component definition (PHP components add/edit). The field catalog comes from the API;
 * saving refreshes the Layout menu so a renamed/added component shows up immediately.
 */
import { ref, computed, onMounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { componentApi, entryOrderOptions } from 'modules/layout/api'
import { useLayoutMenuStore } from 'modules/layout/menu'
import { slugify } from 'src/utils/slug'
import { usePermissions } from 'composables/usePermissions'
import { useDetailForm } from 'composables/useDetailForm'
import { required, maxLength } from 'validators'

const router = useRouter()
const perms = usePermissions()
const menu = useLayoutMenuStore()
const canWrite = computed(() => perms.has('Cms.Write'))

const catalog = ref([])
function defaultLabel (key) { return catalog.value.find((c) => c.key === key)?.label || key }

function catalogFields (stored = []) {
  return catalog.value.map((c) => {
    const s = stored.find((f) => f.key === c.key)
    return { key: c.key, enabled: !!s?.enabled, label: s?.label || c.label, help: s?.help || '' }
  })
}

const componentApiWithMenu = {
  get: componentApi.get,
  create: async (p) => { const r = await componentApi.create(p); menu.refresh(); return r },
  update: async (id, p) => { const r = await componentApi.update(id, p); menu.refresh(); return r }
}

const { form, v$, entity, loading, creating, isCreate, saveStatus, create } = useDetailForm({
  createRouteName: 'layout-component-new',
  detailRouteName: 'layout-component-detail',
  entityLabel: 'component',
  api: componentApiWithMenu,
  buildPayload: (f) => ({
    name: f.name,
    alias: slugify(f.alias || f.name),
    nameLabel: f.nameLabel || null,
    menuIcon: f.menuIcon || null,
    fields: (f.fields || []).map((x) => ({ key: x.key, enabled: !!x.enabled, label: x.label || null, help: x.help || null })),
    orderBy: f.orderBy || 'sort',
    orderDescending: !!f.orderDescending,
    isActive: f.isActive
  }),
  empty: { name: '', alias: '', nameLabel: '', menuIcon: '', fields: [], orderBy: 'sort', orderDescending: false, isActive: true },
  hydrateForm: (f, e) => { f.fields = (e.fields || []).map((x) => ({ ...x, help: x.help || '' })) },
  rules: { name: { required, maxLength: maxLength(200) }, alias: { maxLength: maxLength(150) } }
})

onMounted(async () => {
  catalog.value = await componentApi.fieldCatalog()
  if (isCreate.value && !form.fields.length) form.fields = catalogFields()
})
watch(isCreate, (c) => { if (c && catalog.value.length) form.fields = catalogFields() })
</script>

<style scoped>
.layout-fields td { vertical-align: middle; }
</style>
