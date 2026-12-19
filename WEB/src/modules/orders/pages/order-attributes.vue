<template>
  <q-page class="app-page">
    <AppListHeader
      title="Order Attributes"
      subtitle="Extra questions the buyer answers at checkout. Answers show on the order, the invoice and the emails."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Orders', to: '/orders' }, { label: 'Order Attributes' }]"
      :show-add="canWrite"
      add-label="Add New Attribute"
      @add="onAdd"
    />

    <AppDataTable
      page-key="order-attributes"
      row-key="id"
      title="All attributes"
      :rows="rows"
      :columns="columns"
      :loading="loading"
      :pagination="pagination"
      show-actions
      @request="load"
      @refresh="load"
      no-data-label="No order attributes yet."
    >
      <template #body-cell-name="cell">
        <q-td :props="cell">
          <a class="text-primary cursor-pointer text-weight-medium" @click="onEdit(cell.row)">{{ cell.row.name }}</a>
        </q-td>
      </template>
      <template #body-cell-code="cell">
        <q-td :props="cell"><code class="text-grey-8">{{ cell.row.code }}</code></q-td>
      </template>
      <template #body-cell-isRequired="cell">
        <q-td :props="cell" class="text-center">{{ cell.row.isRequired ? 'Yes' : 'No' }}</q-td>
      </template>
      <template #body-cell-isActive="cell">
        <q-td :props="cell" class="text-center">
          <q-chip dense square :color="cell.row.isActive ? 'green-1' : 'grey-3'" :text-color="cell.row.isActive ? 'positive' : 'grey-8'">
            {{ cell.row.isActive ? 'Active' : 'Inactive' }}
          </q-chip>
        </q-td>
      </template>
      <template #body-cell-choices="cell">
        <q-td :props="cell" class="text-center">
          <q-btn v-if="cell.row.type === 'Dropdown'" flat dense no-caps color="primary" icon="o_list" :label="String(cell.row.choiceCount)" @click="openChoices(cell.row)">
            <q-tooltip>Manage choices</q-tooltip>
          </q-btn>
          <span v-else class="text-grey-5">—</span>
        </q-td>
      </template>

      <template #actions="{ row }">
        <q-btn flat round dense icon="o_tune" @click="onEdit(row)"><q-tooltip>Edit</q-tooltip></q-btn>
        <q-btn v-if="canWrite" flat round dense icon="o_delete" color="negative" @click="onDelete(row)"><q-tooltip>Delete</q-tooltip></q-btn>
      </template>
    </AppDataTable>

    <!-- Attribute configuration -->
    <AppFormDrawer
      v-model="drawerOpen"
      :title="editing ? 'Edit attribute' : 'New attribute'"
      :saving="saving"
      @submit="onSubmit"
      @cancel="drawerOpen = false"
    >
      <div class="q-gutter-y-sm">
        <AppTextField v-model="form.name" label="Name" required :v="v$.name" placeholder="e.g. Gift message" maxlength="100" :disable="!canWrite" />
        <AppTextField v-model="form.code" label="Code" required :v="v$.code" placeholder="e.g. gift_message" maxlength="100"
          :hint="`Email placeholder: {{orderAttribute_${emailKey}}}`" :disable="!canWrite" />
        <AppSelect v-model="form.type" label="Type" :options="orderAttributeTypeOptions" :disable="!canWrite || !!editing"
          :hint="editing ? 'The type cannot be changed after the attribute is created.' : ''" />
        <div class="row q-gutter-md">
          <q-toggle v-model="form.isRequired" label="Required" color="primary" :disable="!canWrite" />
          <q-toggle v-model="form.isActive" label="Active" color="primary" :disable="!canWrite" />
        </div>
        <div v-if="!editing && form.type === 'Dropdown'" class="text-caption bg-orange-1 q-pa-sm text-orange" style="border: 1px solid orange; border-radius: 5px;">
          Add the dropdown's choices after saving, from the Choices column.
        </div>
      </div>
    </AppFormDrawer>

    <!-- Choices of a dropdown attribute -->
    <q-dialog v-model="choices.open">
      <q-card style="min-width: 460px; max-width: 95vw">
        <q-card-section class="row items-center">
          <div class="text-subtitle1 text-weight-medium col">{{ choices.attribute?.name }} - Choices</div>
          <q-btn flat round dense icon="o_close" v-close-popup />
        </q-card-section>
        <q-separator />
        <q-card-section class="scroll" style="max-height: 60vh">
          <div v-if="!choices.items.length" class="text-grey-6">No choices yet.</div>
          <q-list v-else separator dense>
            <q-item v-for="(c, i) in choices.items" :key="c.id">
              <q-item-section v-if="choices.editId === c.id">
                <q-input v-model="choices.editValue" dense outlined autofocus maxlength="255" @keyup.enter="saveChoice(c)" />
              </q-item-section>
              <q-item-section v-else>{{ c.value }}</q-item-section>
              <q-item-section side>
                <div v-if="canWrite" class="row no-wrap items-center">
                  <template v-if="choices.editId === c.id">
                    <q-btn flat round dense icon="o_check" color="positive" :loading="choices.busy" @click="saveChoice(c)" />
                    <q-btn flat round dense icon="o_close" @click="choices.editId = null" />
                  </template>
                  <template v-else>
                    <q-btn flat round dense icon="o_arrow_upward" :disable="i === 0 || choices.busy" @click="move(i, -1)"><q-tooltip>Move up</q-tooltip></q-btn>
                    <q-btn flat round dense icon="o_arrow_downward" :disable="i === choices.items.length - 1 || choices.busy" @click="move(i, 1)"><q-tooltip>Move down</q-tooltip></q-btn>
                    <q-btn flat round dense icon="o_edit" @click="choices.editId = c.id; choices.editValue = c.value"><q-tooltip>Edit</q-tooltip></q-btn>
                    <q-btn flat round dense icon="o_delete" color="negative" :disable="choices.busy" @click="deleteChoice(c)"><q-tooltip>Delete</q-tooltip></q-btn>
                  </template>
                </div>
              </q-item-section>
            </q-item>
          </q-list>
        </q-card-section>
        <q-separator v-if="canWrite" />
        <q-card-section v-if="canWrite" class="row q-col-gutter-sm items-center">
          <div class="col">
            <q-input v-model="choices.newValue" dense outlined label="New choice value" maxlength="255" @keyup.enter="addChoice" />
          </div>
          <div class="col-auto">
            <q-btn unelevated color="primary" no-caps icon="o_add" label="Add New Choice" :loading="choices.busy" :disable="!choices.newValue.trim()" @click="addChoice" />
          </div>
        </q-card-section>
      </q-card>
    </q-dialog>
  </q-page>
</template>

<script setup>
/*
 * Order Attributes (PHP parity: Orders → Order Attributes). Name, Code, Required, Active and, on create, the
 * Type (Dropdown / Text Field / Text Area). Dropdowns get choices (add, edit, delete, reorder). Deleting an
 * attribute removes its choices and every order's answer to it, as the PHP admin did.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import useVuelidate from '@vuelidate/core'
import { orderAttributesApi, orderAttributeTypeOptions, orderAttributeTypeLabel } from 'modules/orders/settings-api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { deleteConfirmation } from 'dialogs/delete_confirmation'
import { required, maxLength, helpers } from 'validators'

const notify = useNotify()
const { has } = usePermissions()
const canWrite = computed(() => has(Permissions.OrdersWrite))

const columns = [
  { name: 'name', label: 'Name', field: 'name', align: 'left', sortable: true },
  { name: 'code', label: 'Code', field: 'code', align: 'left', sortable: true },
  { name: 'type', label: 'Type', field: (r) => orderAttributeTypeLabel(r.type), align: 'center' },
  { name: 'isRequired', label: 'Required', field: 'isRequired', align: 'center' },
  { name: 'isActive', label: 'Active', field: 'isActive', align: 'center' },
  { name: 'choices', label: 'Choices', field: 'choiceCount', align: 'center' }
]

const rows = ref([])
const loading = ref(false)
const pagination = ref({ page: 1, rowsPerPage: 0, rowsNumber: 0 })

async function load () {
  loading.value = true
  try {
    rows.value = await orderAttributesApi.list()
    pagination.value = { ...pagination.value, rowsNumber: rows.value.length }
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

// ---- Create / edit ----
const drawerOpen = ref(false)
const editing = ref(null)
const saving = ref(false)
const EMPTY = { name: '', code: '', type: 'Dropdown', isRequired: false, isActive: true }
const form = reactive({ ...EMPTY })
const rules = {
  name: { required, maxLength: maxLength(100) },
  code: {
    required,
    maxLength: maxLength(100),
    format: helpers.withMessage('Letters, digits, - and _ only', (v) => !v || /^[A-Za-z0-9_-]+$/.test(v))
  }
}
const v$ = useVuelidate(rules, form)
const emailKey = computed(() => (form.code || 'code').replace(/[^A-Za-z0-9_]/g, '_'))

function onAdd () {
  editing.value = null
  Object.assign(form, EMPTY)
  v$.value.$reset()
  drawerOpen.value = true
}

function onEdit (row) {
  editing.value = row
  Object.assign(form, { name: row.name, code: row.code, type: row.type, isRequired: row.isRequired, isActive: row.isActive })
  v$.value.$reset()
  drawerOpen.value = true
}

async function onSubmit () {
  if (!(await v$.value.$validate())) { notify.warning('Fill in the required fields'); return }
  saving.value = true
  try {
    const payload = { ...form, name: form.name.trim(), code: form.code.trim() }
    const saved = editing.value
      ? await orderAttributesApi.update(editing.value.id, payload)
      : await orderAttributesApi.create(payload)
    notify.success(editing.value ? 'Attribute updated successfully' : 'Attribute created successfully')
    drawerOpen.value = false
    await load()
    if (!editing.value && saved.type === 'Dropdown') openChoices(saved)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

async function onDelete (row) {
  const answers = row.answerCount ? ` Its answer on ${row.answerCount} order${row.answerCount === 1 ? '' : 's'} is removed too.` : ''
  if (!(await deleteConfirmation(`the attribute "${row.name}"`, { message: `Delete "${row.name}" and its choices?${answers}` }))) return
  try {
    await orderAttributesApi.remove(row.id)
    notify.success('Attribute deleted successfully')
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// ---- Choices ----
const choices = reactive({ open: false, attribute: null, items: [], newValue: '', editId: null, editValue: '', busy: false })

function openChoices (row) {
  Object.assign(choices, { open: true, attribute: row, items: [...(row.choices || [])], newValue: '', editId: null, editValue: '' })
}

async function runChoice (fn, message) {
  choices.busy = true
  try {
    const dto = await fn()
    choices.items = dto.choices || []
    choices.attribute = dto
    if (message) notify.success(message)
    load()
    return true
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    return false
  } finally {
    choices.busy = false
  }
}

async function addChoice () {
  const value = choices.newValue.trim()
  if (!value) return
  if (await runChoice(() => orderAttributesApi.addChoice(choices.attribute.id, value), 'Attribute Choice created successfully')) choices.newValue = ''
}

async function saveChoice (c) {
  const value = choices.editValue.trim()
  if (!value) return
  if (await runChoice(() => orderAttributesApi.updateChoice(choices.attribute.id, c.id, value), 'Attribute Choice updated successfully')) choices.editId = null
}

async function deleteChoice (c) {
  if (!(await deleteConfirmation(`the choice "${c.value}"`))) return
  await runChoice(() => orderAttributesApi.removeChoice(choices.attribute.id, c.id), 'Attribute Choice deleted successfully')
}

function move (i, delta) {
  const ids = choices.items.map((c) => c.id)
  const [id] = ids.splice(i, 1)
  ids.splice(i + delta, 0, id)
  runChoice(() => orderAttributesApi.reorderChoices(choices.attribute.id, ids))
}

onMounted(load)
</script>
