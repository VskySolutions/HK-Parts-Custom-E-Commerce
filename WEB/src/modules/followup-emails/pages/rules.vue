<template>
  <q-page class="app-page">
    <AppListHeader
      title="Followup Emails"
      subtitle="Automatic emails sent a set time after a cart is abandoned or an order is placed or shipped."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Communication' }, { label: 'Followup Emails' }]"
      :show-add="canWrite"
      add-label="Add Followup Email"
      @add="onAdd"
    >
      <template #actions>
        <q-btn flat no-caps color="primary" icon="o_history" label="Sent Log" class="q-mr-sm" :to="{ name: 'followup-email-log' }" />
        <q-btn v-if="canWrite" flat no-caps color="primary" icon="o_send" label="Run Now" :loading="running" @click="onRun">
          <q-tooltip>Send what is due now instead of waiting for the next five-minute pass</q-tooltip>
        </q-btn>
      </template>
    </AppListHeader>

    <AppDataTable
      page-key="followup-rules"
      row-key="id"
      title="Followup Emails"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="{ page: 1, rowsPerPage: 0, rowsNumber: rows.length }"
      show-actions
      @request="load"
      @refresh="load"
      no-data-label="No followup emails yet."
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="onEdit(cell.row)">{{ cell.row.name }}</a>
          <div class="text-caption text-grey-7">{{ cell.row.subject || '(template subject)' }}</div>
        </q-td>
      </template>
      <template #body-cell-type="cell">
        <q-td :props="cell"><q-badge color="indigo" outline :label="ruleTypeLabel(cell.row.type)" /></q-td>
      </template>
      <template #body-cell-delay="cell">
        <q-td :props="cell">{{ delayLabel(cell.row) }}</q-td>
      </template>
      <template #body-cell-template="cell">
        <q-td :props="cell">
          <router-link class="text-primary" :to="{ name: 'email-template-editor', query: { key: cell.row.templateKey } }">
            {{ cell.row.templateName || cell.row.templateKey }}
          </router-link>
          <div v-if="cell.row.discountName" class="text-caption text-grey-7">Coupon: {{ cell.row.discountName }}</div>
        </q-td>
      </template>
      <template #body-cell-sentCount="cell">
        <q-td :props="cell">
          <router-link class="text-primary" :to="{ name: 'followup-email-log', query: { ruleId: cell.row.id } }">{{ cell.row.sentCount }}</router-link>
          <div v-if="cell.row.lastSentUtc" class="text-caption text-grey-6">last {{ formatDate(cell.row.lastSentUtc) }}</div>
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
        <q-btn v-if="canWrite" flat round dense icon="o_forward_to_inbox" @click="openTest(row)"><q-tooltip>Send a test</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>

    <AppFormDrawer
      v-model="drawerOpen"
      :title="editing ? 'Edit Followup Email' : 'New Followup Email'"
      submit-label="Save Followup Email"
      :saving="saving"
      width-key="followup-rule-drawer-width"
      :default-width="720"
      :max-width="960"
      @submit="onSubmit"
      @cancel="drawerOpen = false"
    >
      <div class="q-gutter-y-sm">
        <div class="text-subtitle2 text-primary">Rule</div>
        <AppTextField v-model="form.name" label="Name" required :v="v$.name" maxlength="200" :disable="!canWrite" />
        <AppSelect v-model="form.type" label="Type" required :options="ruleTypeOptions" :disable="!canWrite" :hint="typeHint" />
        <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
        <div class="row q-col-gutter-sm">
          <div class="col-6"><AppDateField v-model="form.startDate" label="Start Date" :disable="!canWrite" clearable /></div>
          <div class="col-6"><AppDateField v-model="form.endDate" label="End Date" :v="v$.endDate" :disable="!canWrite" clearable /></div>
        </div>

        <div class="text-subtitle2 text-primary q-mt-md">Send After</div>
        <div class="row q-col-gutter-sm">
          <div class="col-4"><AppSelect v-model="form.sendDays" label="Days" :options="dayOptions" :disable="!canWrite" /></div>
          <div class="col-4"><AppSelect v-model="form.sendHours" label="Hours" :options="hourOptions" :disable="!canWrite" /></div>
          <div class="col-4"><AppSelect v-model="form.sendMinutes" label="Minutes" :options="minuteOptions" :disable="!canWrite" /></div>
        </div>
        <div v-if="v$.delay.$error" class="text-negative text-caption">{{ v$.delay.$errors[0].$message }}</div>
        <div class="text-caption text-grey-7">{{ delayHint }}</div>

        <div class="text-subtitle2 text-primary q-mt-md">Email</div>
        <AppSelect
          v-model="form.templateKey"
          label="Email Template"
          required
          :v="v$.templateKey"
          :options="templateOptions"
          :disable="!canWrite"
          hint="Edit the wording in Communication → Email Templates."
        />
        <AppTextField v-model="form.subject" label="Subject" maxlength="500" :disable="!canWrite" hint="Blank = the template's subject." />
        <div class="row q-col-gutter-sm">
          <div class="col-6">
            <AppTextField v-model="form.senderName" label="Sender Name" maxlength="200" :disable="!canWrite" hint="Blank = the template's." />
          </div>
          <div class="col-6">
            <AppTextField v-model="form.senderEmail" label="Sender Email (reply-to)" :v="v$.senderEmail" maxlength="255" :disable="!canWrite" />
          </div>
        </div>
        <AppTextField
          v-model="form.copyEmail"
          label="Copy Email"
          :v="v$.copyEmail"
          maxlength="255"
          :disable="!canWrite"
          hint="A blind copy of every email goes here. Separate several with commas."
        />
        <q-toggle
          v-if="form.type !== 'AbandonedCart'"
          v-model="form.cancelOnNewerOrder"
          label="Order cancels: skip when the buyer has placed a newer order"
          color="primary"
          :disable="!canWrite"
        />

        <div class="text-subtitle2 text-primary q-mt-md">Coupon</div>
        <AppSelect
          v-model="form.discountId"
          label="Coupon Promotion"
          :options="discountOptions"
          clearable
          :disable="!canWrite"
          hint="Each email gets its own single-use code of this promotion ({{couponCode}} / {{couponBlock}} in the template)."
        />
        <AppTextField
          v-if="form.discountId"
          v-model="form.couponPrefix"
          label="Coupon Prefix"
          :v="v$.couponPrefix"
          maxlength="20"
          :disable="!canWrite"
          hint="Start of every generated code, e.g. COMEBACK-"
        />
      </div>
    </AppFormDrawer>

    <q-dialog v-model="testOpen">
      <q-card style="min-width: 380px">
        <q-card-section class="text-h6">Send a test</q-card-section>
        <q-card-section class="q-pt-none">
          <div class="text-caption text-grey-7 q-mb-sm">
            "{{ testRule?.name }}" with sample content{{ testRule?.discountId ? ' and the code FAKECOUPONCODE' : '' }}. Nothing is logged.
          </div>
          <AppTextField v-model="testEmail" label="Send to" type="email" autofocus @keyup.enter="sendTest" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn unelevated no-caps color="primary" label="Send" :loading="testing" :disable="!validTestEmail" @click="sendTest" />
        </q-card-actions>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup>
/*
 * Followup Emails (PHP Marketing → Followup Emails, /echo/followup): rules with sent count and conversions, add & edit
 * in a drawer (PHP fields: type, dates, send after, template, subject, sender, copy email, coupon + prefix, order
 * cancels), a test send and the sent log. The wording lives in the Email Templates the rules use.
 */
import { ref, reactive, computed, watch, nextTick, onMounted } from 'vue'
import useVuelidate from '@vuelidate/core'
import { followupApi, ruleTypeOptions, ruleTypeLabel, delayLabel } from 'modules/followup-emails/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { required, maxLength, email, helpers } from 'validators'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has(Permissions.EmailTemplatesWrite))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left' },
  { name: 'type', label: 'Type', field: 'type', align: 'center' },
  { name: 'delay', label: 'Send After', field: 'sendDays', align: 'center' },
  { name: 'template', label: 'Template', field: 'templateKey', align: 'left' },
  { name: 'sentCount', label: 'Sent', field: 'sentCount', align: 'center' },
  { name: 'conversions', label: 'Conversions', field: 'conversions', align: 'center' },
  { name: 'isActive', label: 'Status', field: 'isActive', align: 'center' }
]

const rows = ref([])
const loading = ref(false)

async function load () {
  loading.value = true
  try {
    rows.value = (await followupApi.list()) || []
  } catch (err) {
    rows.value = []
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

function formatDate (iso) {
  return iso ? new Date(iso).toLocaleString() : ''
}

// ---- Options ----
const templates = ref([])
const discounts = ref([])
const templateOptions = computed(() => templates.value.map((t) => ({
  label: `${t.name} (${t.key})${t.enabled ? '' : ' — switched off'}`,
  value: t.key
})))
const discountOptions = computed(() => discounts.value.map((d) => ({
  label: `${d.name}${d.isActive ? '' : ' — inactive'}`,
  value: d.id
})))
const range = (n) => Array.from({ length: n }, (_, i) => ({ label: String(i), value: i }))
const dayOptions = range(31)
const hourOptions = range(24)
const minuteOptions = range(60)

async function loadOptions () {
  try {
    const opts = await followupApi.options()
    templates.value = opts?.templates || []
    discounts.value = opts?.discounts || []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- Drawer ----
const DEFAULT_TEMPLATE = { AbandonedCart: 'followup.abandoned-cart', OrderFollowup: 'followup.order', Review: 'followup.review' }
const drawerOpen = ref(false)
const editing = ref(null)
const saving = ref(false)
const EMPTY = {
  name: '',
  type: 'AbandonedCart',
  isActive: true,
  startDate: '',
  endDate: '',
  sendDays: 1,
  sendHours: 0,
  sendMinutes: 0,
  templateKey: DEFAULT_TEMPLATE.AbandonedCart,
  subject: '',
  senderName: '',
  senderEmail: '',
  copyEmail: '',
  discountId: null,
  couponPrefix: '',
  cancelOnNewerOrder: true
}
const form = reactive({ ...EMPTY, delay: 0 })

const typeHint = computed(() => ({
  AbandonedCart: 'A cart with items and an email, idle for the delay and not ordered. Guests need their marketing opt-in.',
  OrderFollowup: 'An order placed the delay ago (within the following 14 days).',
  Review: 'A shipped or delivered order placed the delay ago; the email links to a page to review its items.'
}[form.type]))
const delayHint = computed(() => form.type === 'AbandonedCart'
  ? 'After the cart\'s last change. Carts idle more than 36 hours past the delay are skipped.'
  : 'After the order was placed.')

const splitEmails = (v) => (v || '').split(/[,;]/).map((s) => s.trim()).filter(Boolean)
const rules = computed(() => ({
  name: { required: helpers.withMessage('Name is required', required), maxLength: maxLength(200) },
  templateKey: { required: helpers.withMessage('Choose an email template', required) },
  senderEmail: { email },
  copyEmail: {
    emails: helpers.withMessage('Enter email addresses separated by commas',
      (v) => splitEmails(v).every((e) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(e)))
  },
  couponPrefix: {
    maxLength: maxLength(20),
    format: helpers.withMessage('Letters, digits, - and _ only', (v) => !v || /^[A-Za-z0-9_-]*$/.test(v))
  },
  endDate: {
    afterStart: helpers.withMessage('The end date must be after the start date',
      (v) => !v || !form.startDate || v >= form.startDate)
  },
  delay: {
    positive: helpers.withMessage('Set a delay of at least one minute',
      () => (form.sendDays || 0) + (form.sendHours || 0) + (form.sendMinutes || 0) > 0)
  }
}))
const v$ = useVuelidate(rules, form)

function onAdd () {
  editing.value = null
  filling = true
  Object.assign(form, EMPTY)
  nextTick(() => { filling = false })
  v$.value.$reset()
  drawerOpen.value = true
}

function onEdit (row) {
  editing.value = row
  filling = true
  Object.assign(form, {
    name: row.name || '',
    type: row.type,
    isActive: !!row.isActive,
    startDate: row.startDateUtc ? row.startDateUtc.slice(0, 10) : '',
    endDate: row.endDateUtc ? row.endDateUtc.slice(0, 10) : '',
    sendDays: row.sendDays || 0,
    sendHours: row.sendHours || 0,
    sendMinutes: row.sendMinutes || 0,
    templateKey: row.templateKey,
    subject: row.subject || '',
    senderName: row.senderName || '',
    senderEmail: row.senderEmail || '',
    copyEmail: row.copyEmail || '',
    discountId: row.discountId || null,
    couponPrefix: row.couponPrefix || '',
    cancelOnNewerOrder: !!row.cancelOnNewerOrder
  })
  nextTick(() => { filling = false }) // after the flush that runs the type watcher
  v$.value.$reset()
  drawerOpen.value = true
}

// Switching the type moves the template along, unless another template was picked by hand.
let filling = false // onAdd / onEdit set the whole form: no template sync then
watch(() => form.type, (type, previous) => {
  if (!filling && previous && form.templateKey === DEFAULT_TEMPLATE[previous]) form.templateKey = DEFAULT_TEMPLATE[type]
})

async function onSubmit () {
  const ok = await v$.value.$validate()
  if (!ok) { notify.warning('Please correct the highlighted fields'); return }
  saving.value = true
  try {
    const payload = {
      name: form.name.trim(),
      isActive: form.isActive,
      type: form.type,
      startDateUtc: form.startDate ? `${form.startDate}T00:00:00Z` : null,
      endDateUtc: form.endDate ? `${form.endDate}T23:59:59Z` : null,
      sendDays: form.sendDays || 0,
      sendHours: form.sendHours || 0,
      sendMinutes: form.sendMinutes || 0,
      templateKey: form.templateKey,
      copyEmail: splitEmails(form.copyEmail).join(',') || null,
      senderName: form.senderName.trim() || null,
      senderEmail: form.senderEmail.trim() || null,
      subject: form.subject.trim() || null,
      discountId: form.discountId || null,
      couponPrefix: form.discountId ? (form.couponPrefix.trim() || null) : null,
      cancelOnNewerOrder: form.type !== 'AbandonedCart' && form.cancelOnNewerOrder
    }
    if (editing.value) await followupApi.update(editing.value.id, payload)
    else await followupApi.create(payload)
    notify.success(editing.value ? 'Followup email updated' : 'Followup email created')
    drawerOpen.value = false
    load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function onDelete (row) {
  if (!(await deleteConfirmation(`the followup email "${row.name}"`, {
    message: `Delete "${row.name}" and its sent log? Orders it brought back are no longer counted as its conversions.`
  }))) return
  try {
    await followupApi.remove(row.id)
    notify.success('Followup email deleted')
    load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- Test send ----
const testOpen = ref(false)
const testRule = ref(null)
const testEmail = ref('')
const testing = ref(false)
const validTestEmail = computed(() => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(testEmail.value.trim()))

function openTest (row) {
  testRule.value = row
  testOpen.value = true
}

async function sendTest () {
  if (!validTestEmail.value || !testRule.value) return
  testing.value = true
  try {
    await followupApi.test(testRule.value.id, testEmail.value.trim())
    notify.success(`Test email queued for ${testEmail.value.trim()}`)
    testOpen.value = false
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    testing.value = false
  }
}

// ---- Run now ----
const running = ref(false)
async function onRun () {
  running.value = true
  try {
    const result = await followupApi.run()
    notify.success(`${result?.sent ?? 0} email(s) sent by ${result?.rules ?? 0} active rule(s)`)
    load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    running.value = false
  }
}

onMounted(() => {
  load()
  loadOptions()
})
</script>
