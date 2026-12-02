<template>
  <q-page class="app-page">
    <AppListHeader
      title="System Information"
      subtitle="Versions and environment of this installation."
      :breadcrumbs="[{ label: 'Home', icon: 'o_home', to: '/dashboard' }, { label: 'Tools' }, { label: 'System Information' }]"
    >
      <template #actions>
        <q-btn outline color="primary" no-caps icon="o_refresh" label="Refresh" :loading="loading" @click="load" />
      </template>
    </AppListHeader>

    <q-inner-loading :showing="loading && !groups.length" color="primary" />

    <div class="row q-col-gutter-md">
      <div v-for="g in groups" :key="g.name" class="col-12 col-md-6">
        <AppSection :title="g.name">
          <q-markup-table flat dense separator="horizontal">
            <tbody>
              <tr v-for="item in g.items" :key="item.name">
                <td class="text-grey-7" style="width: 40%">{{ item.name }}</td>
                <td class="text-weight-medium" style="white-space: normal; word-break: break-word">{{ item.value ?? '—' }}</td>
              </tr>
            </tbody>
          </q-markup-table>
        </AppSection>
      </div>
    </div>
  </q-page>
</template>

<script setup>
/* Tools → System Information (PHP /echo/system). */
import { ref, computed, onMounted } from 'vue'
import { systemToolsApi } from 'modules/tools/api'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'

const notify = useNotify()
const items = ref([])
const loading = ref(false)

const groups = computed(() => {
  const out = []
  for (const item of items.value) {
    let g = out.find((x) => x.name === item.group)
    if (!g) out.push(g = { name: item.group, items: [] })
    g.items.push(item)
  }
  return out
})

async function load () {
  loading.value = true
  try {
    items.value = (await systemToolsApi.systemInfo()).items || []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>
