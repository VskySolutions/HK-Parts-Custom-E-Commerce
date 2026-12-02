<template>
  <div v-if="loading" class="q-py-sm"><q-spinner size="20px" color="primary" /></div>
  <div v-else-if="rows.length" class="q-gutter-y-sm">
    <q-separator class="q-my-sm" />
    <div class="text-caption text-grey-7">Customer attributes</div>
    <template v-for="a in rows" :key="a.customerAttributeId">
      <AppSelect
        v-if="a.type === 'Dropdown'"
        v-model="values[a.customerAttributeId]"
        :label="a.name"
        :required="a.isRequired"
        :options="[{ label: '—', value: '' }, ...a.choices.map((c) => ({ label: c, value: c }))]"
        :error="!!errors[a.code]"
        :error-message="errors[a.code]"
        :disable="!canWrite || saving"
      />
      <AppRichText
        v-else-if="a.type === 'Wysiwyg'"
        v-model="values[a.customerAttributeId]"
        :label="a.name + (a.isRequired ? ' *' : '')"
        :hint="errors[a.code] || ''"
        min-height="6rem"
      />
      <AppTextField
        v-else
        v-model="values[a.customerAttributeId]"
        :label="a.name"
        :required="a.isRequired"
        :type="a.type === 'TextArea' ? 'textarea' : 'text'"
        :autogrow="a.type === 'TextArea'"
        :maxlength="a.type === 'TextField' ? 255 : undefined"
        :error="!!errors[a.code]"
        :error-message="errors[a.code]"
        :disable="!canWrite || saving"
      />
      <div v-if="!a.isActive" class="text-caption text-orange-8">This attribute is inactive; the stored value is kept.</div>
    </template>
    <div v-if="canWrite" class="row justify-end">
      <q-btn unelevated color="primary" no-caps icon="o_save" label="Save attributes" :loading="saving" :disable="!dirty" @click="save" />
    </div>
  </div>
</template>

<script setup>
/*
 * Customer attribute values (PHP parity: the custom fields on the PHP customer edit form). Lists the active
 * attributes from Settings → Customers → Attributes with this customer's answers and saves them on its own
 * button, independent of the profile form.
 */
import { ref, reactive, computed, watch } from 'vue'
import { customerAttributesApi } from 'modules/customers/attributes-api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const props = defineProps({
  customerId: { type: String, required: true },
  canWrite: { type: Boolean, default: false }
})

const notify = useNotify()
const rows = ref([])
const values = reactive({})
const errors = reactive({})
const original = ref('{}')
const loading = ref(false)
const saving = ref(false)

const dirty = computed(() => JSON.stringify(values) !== original.value)

function hydrate (list) {
  rows.value = list
  for (const k of Object.keys(values)) delete values[k]
  for (const a of list) values[a.customerAttributeId] = a.value || ''
  original.value = JSON.stringify(values)
}

async function load () {
  if (!props.customerId) return
  loading.value = true
  try {
    hydrate(await customerAttributesApi.values(props.customerId))
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

async function save () {
  for (const k of Object.keys(errors)) delete errors[k]
  saving.value = true
  try {
    const answers = rows.value.map((a) => ({ customerAttributeId: a.customerAttributeId, value: values[a.customerAttributeId] || '' }))
    hydrate(await customerAttributesApi.saveValues(props.customerId, answers))
    notify.success('Customer attributes saved')
  } catch (err) {
    // Field errors come back keyed "attributes.<code>".
    const fieldErrors = err?.response?.data?.errors || {}
    for (const [key, msgs] of Object.entries(fieldErrors)) {
      const code = key.startsWith('attributes.') ? key.slice('attributes.'.length) : key
      errors[code] = Array.isArray(msgs) ? msgs[0] : String(msgs)
    }
    notify.error(getApiErrorMessage(err))
  } finally {
    saving.value = false
  }
}

watch(() => props.customerId, load, { immediate: true })
</script>
