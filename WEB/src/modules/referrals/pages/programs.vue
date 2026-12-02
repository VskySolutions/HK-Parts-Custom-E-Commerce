<template>
  <q-page class="app-page">
    <AppListHeader
      title="Referral Programs"
      subtitle="Short site URLs that count visits, tag the visitor's cart for conversions and can apply a coupon."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Referral' }, { label: 'Programs' }]"
      :show-add="canWrite"
      add-label="Add New Referral Program"
      @add="onAdd"
    >
      <template #actions>
        <q-input v-model="search" dense outlined debounce="300" placeholder="Search programs" style="min-width: 240px" class="q-mr-sm" @update:model-value="reload">
          <template #prepend><q-icon name="o_search" /></template>
          <template v-if="search" #append><q-icon name="o_close" class="cursor-pointer" @click="search = ''; reload()" /></template>
        </q-input>
        <AppSelect v-model="typeFilter" label="Type" :options="typeFilterOptions" style="min-width: 160px" @update:model-value="reload" />
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="referral-programs"
      row-key="id"
      title="Referral Programs"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="onRequest"
      @refresh="reload"
      no-data-label="No referral programs yet."
    >
      <template #body-cell-programName="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="onEdit(cell.row)">{{ cell.row.programName }}</a>
          <div v-if="cell.row.couponName" class="text-caption text-grey-7">Coupon: {{ cell.row.couponName }}</div>
        </q-td>
      </template>
      <template #body-cell-linkType="cell">
        <q-td :props="cell"><q-badge color="indigo" outline :label="linkTypeLabel(cell.row.linkType)" /></q-td>
      </template>
      <template #body-cell-slug="cell">
        <q-td :props="cell">
          <code class="text-grey-8">/{{ cell.row.slug }}</code>
          <q-btn flat round dense size="sm" icon="o_content_copy" class="q-ml-xs" @click="copyLink(cell.row)"><q-tooltip>Copy link</q-tooltip></q-btn>
          <div class="text-caption text-grey-6 ellipsis" style="max-width: 280px">→ {{ cell.row.redirectTo }}</div>
        </q-td>
      </template>
      <template #body-cell-conversions="cell">
        <q-td :props="cell">
          {{ cell.row.conversions }}
          <a class="text-primary cursor-pointer q-ml-xs" @click="openConversions(cell.row)">[View]</a>
        </q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell" class="text-center">
          <q-chip dense square :color="cell.row.isActive ? 'green-1' : 'grey-3'" :text-color="cell.row.isActive ? 'positive' : 'grey-8'">
            {{ cell.row.isActive ? 'Active' : 'Inactive' }}
          </q-chip>
        </q-td>
      </template>

      <template #actions="{ row }">
        <q-btn flat round dense icon="o_tune" @click="onEdit(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn flat round dense icon="o_query_stats" @click="openConversions(row)"><q-tooltip>Conversions</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_restart_alt" @click="onResetStats(row)"><q-tooltip>Reset stats</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>

    <AppFormDrawer
      v-model="drawerOpen"
      :title="editing ? 'Edit Referral Program' : 'New Referral Program'"
      submit-label="Save Referral Program"
      :saving="saving"
      @submit="onSubmit"
      @cancel="drawerOpen = false"
    >
      <div class="q-gutter-y-sm">
        <div class="text-subtitle2 text-primary">Program Information</div>
        <AppTextField v-model="form.programName" label="Program Name" required :v="v$.programName" maxlength="50" :disable="!canWrite" />
        <AppTextField
          v-model="form.slug"
          label="URL"
          :v="v$.slug"
          maxlength="255"
          :disable="!canWrite || !!editing"
          :prefix="origin + '/'"
          :hint="editing ? 'The URL cannot be changed once the program is created.' : 'Letters, numbers, hyphens and underscores. Filled from the name until you edit it.'"
        />
        <AppSelect v-model="form.linkType" label="Program Type" required :v="v$.linkType" :options="linkTypeOptions" :disable="!canWrite" />
        <AppTextField
          v-model="form.redirectTo"
          label="Redirect URL"
          required
          :v="v$.redirectTo"
          maxlength="255"
          placeholder="/shop/category/rifles or https://…"
          hint="Where the visitor lands after the visit is counted."
          :disable="!canWrite"
        />
        <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />

        <div class="text-subtitle2 text-primary q-mt-md">Coupon Assignment</div>
        <AppSelect
          v-model="form.discountId"
          label="Coupon Code"
          :required="form.linkType === 'coupon'"
          :v="v$.discountId"
          :options="couponOptions"
          clearable
          :disable="!canWrite"
          :hint="form.linkType === 'coupon' ? 'Applied to the visitor\'s cart when they open the link.' : 'Only used by Coupon Code programs.'"
        />
      </div>
    </AppFormDrawer>
  </q-page>
</template>

<script setup>
/*
 * Referral → Programs (PHP /echo/referral-link): list with visits / unique visits / conversions, add & edit in a
 * drawer (Program Information + Coupon Assignment, as in the PHP form), delete, and a per-program Conversions report.
 */
import { ref, reactive, computed, watch, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { copyToClipboard } from 'quasar'
import useVuelidate from '@vuelidate/core'
import { referralApi, linkTypeOptions, linkTypeLabel, referralUrl } from 'modules/referrals/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { confirmation } from 'dialogs/confirmation'
import { required, maxLength, helpers } from 'validators'
import { slugify } from 'src/utils/slug'

const router = useRouter()
const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has('Referrals.Write'))
const origin = window.location.origin

const typeFilter = ref(null)
const typeFilterOptions = [{ label: 'All types', value: null }, ...linkTypeOptions]

const columns = [
  { name: 'programName', label: 'Name', field: 'programName', align: 'left', sortable: true },
  { name: 'linkType', label: 'Type', field: 'linkType', align: 'center', sortable: true },
  { name: 'slug', label: 'Link', field: 'slug', align: 'left', sortable: true },
  { name: 'clicks', label: 'Visits', field: 'clicks', align: 'center', sortable: true },
  { name: 'uniqueClicks', label: 'Unique Visits', field: 'uniqueClicks', align: 'center', sortable: true },
  { name: 'conversions', label: 'Conversions', field: 'conversions', align: 'center', sortable: true },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center', sortable: true }
]

const rows = ref([])
const loading = ref(false)
const search = ref('')
const pagination = ref({ page: 1, rowsPerPage: 25, rowsNumber: 0 })

async function fetch (props) {
  const p = props?.pagination || pagination.value
  loading.value = true
  try {
    const result = await referralApi.list({
      page: p.page,
      pageSize: p.rowsPerPage,
      search: search.value || undefined,
      linkType: typeFilter.value || undefined,
      sortBy: p.sortBy || undefined,
      sortDescending: !!p.descending
    })
    const items = Array.isArray(result) ? result : result?.items || []
    const total = Array.isArray(result) ? result.length : result?.totalCount ?? items.length
    rows.value = items
    pagination.value = { ...p, rowsNumber: total }
  } catch (err) {
    rows.value = []
    pagination.value = { ...p, rowsNumber: 0 }
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function onRequest (props) { fetch(props) }
function reload () { fetch({ pagination: { ...pagination.value, page: 1 } }) }

// ---- Coupons for the Coupon Assignment select ----
const coupons = ref([])
const couponOptions = computed(() => coupons.value.map((c) => ({
  label: `${c.name}${c.code ? ` (${c.code})` : ''}${c.isActive ? '' : ' — inactive'}`,
  value: c.id
})))
async function loadOptions () {
  try {
    const opts = await referralApi.options()
    coupons.value = opts?.coupons || []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- Create / edit drawer ----
const drawerOpen = ref(false)
const editing = ref(null)
const saving = ref(false)
const EMPTY = { programName: '', slug: '', linkType: 'tracker', redirectTo: '', discountId: null, isActive: true }
const form = reactive({ ...EMPTY })

const rules = computed(() => ({
  programName: { required: helpers.withMessage('Program Name is required', required), maxLength: maxLength(50) },
  linkType: { required: helpers.withMessage('Program Type is required', required) },
  redirectTo: {
    required: helpers.withMessage('Redirect URL is required', required),
    maxLength: maxLength(255),
    format: helpers.withMessage('Use a site path starting with / or a full http(s):// URL',
      (v) => !v || (/^\/(?![/\\])/.test(v.trim()) || /^https?:\/\/\S+$/i.test(v.trim())))
  },
  slug: {
    maxLength: maxLength(255),
    format: helpers.withMessage('Letters, numbers, hyphens and underscores only',
      (v) => !v || !!editing.value || /^[A-Za-z0-9][A-Za-z0-9_-]*$/.test(v.trim()))
  },
  discountId: form.linkType === 'coupon'
    ? { required: helpers.withMessage('Choose the coupon this program applies', required) }
    : {}
}))
const v$ = useVuelidate(rules, form)

let lastAutoSlug = ''
watch(() => form.programName, (name) => {
  if (editing.value) return
  if (!form.slug || form.slug === lastAutoSlug) {
    lastAutoSlug = slugify(name)
    form.slug = lastAutoSlug
  }
})

function onAdd () {
  editing.value = null
  Object.assign(form, EMPTY)
  lastAutoSlug = ''
  v$.value.$reset()
  drawerOpen.value = true
}

function onEdit (row) {
  editing.value = row
  Object.assign(form, {
    programName: row.programName || '',
    slug: row.slug || '',
    linkType: row.linkType || 'tracker',
    redirectTo: row.redirectTo || '',
    discountId: row.discountId || null,
    isActive: !!row.isActive
  })
  v$.value.$reset()
  drawerOpen.value = true
}

async function onSubmit () {
  const ok = await v$.value.$validate()
  if (!ok) { notify.warning('Please correct the highlighted fields'); return }
  saving.value = true
  try {
    const payload = {
      programName: form.programName.trim(),
      linkType: form.linkType,
      redirectTo: form.redirectTo.trim(),
      slug: editing.value ? null : (form.slug || '').trim() || null,
      discountId: form.discountId || null,
      isActive: form.isActive
    }
    if (editing.value) await referralApi.update(editing.value.id, payload)
    else await referralApi.create(payload)
    notify.success(editing.value ? 'Referral Program updated successfully' : 'Referral Program created successfully')
    drawerOpen.value = false
    fetch()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function onDelete (row) {
  if (!(await deleteConfirmation(`the referral program "${row.programName}"`, {
    message: `Delete "${row.programName}" and its visit log? Its URL will stop working. Orders keep their history.`
  }))) return
  try {
    await referralApi.remove(row.id)
    notify.success('Referral Program deleted successfully')
    fetch()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

async function onResetStats (row) {
  if (!(await confirmation({
    title: 'Reset stats',
    message: `Set visits, unique visits and conversions of "${row.programName}" back to 0 and clear its visit log?`,
    okLabel: 'Reset'
  }))) return
  try {
    await referralApi.resetStats(row.id)
    notify.success('Stats reset')
    fetch()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

function openConversions (row) {
  router.push({ name: 'referral-conversions', params: { id: row.id } })
}

async function copyLink (row) {
  try {
    await copyToClipboard(referralUrl(row.slug))
    notify.success('Link copied')
  } catch {
    notify.error('Could not copy the link')
  }
}

onMounted(() => {
  fetch()
  loadOptions()
})
</script>
