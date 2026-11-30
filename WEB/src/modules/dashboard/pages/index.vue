<template>
  <q-page class="app-page">
    <AppListHeader title="Dashboard" :subtitle="`Welcome${auth.user?.fullName ? ', ' + auth.user.fullName : ''}.`">
      <template v-if="canView" #actions>
        <q-btn flat round dense color="primary" icon="o_refresh" aria-label="Refresh" :loading="loading" @click="load" />
      </template>
    </AppListHeader>

    <q-banner v-if="!canView" rounded class="bg-grey-2 text-grey-8">
      Your role does not include Dashboard &amp; Reports. Use the menu to open your pages.
    </q-banner>

    <template v-else>
      <div class="dash-tiles">
        <component
          :is="t.to ? RouterLink : 'div'"
          v-for="t in tiles"
          :key="t.label"
          :to="t.to || undefined"
          class="dash-tile"
          :style="{ '--tile': t.color, '--tile-light': t.light }"
        >
          <div class="dash-tile__body">
            <span class="dash-tile__value">{{ data ? t.value : '—' }}</span>
            <q-icon :name="t.icon" class="dash-tile__icon" />
          </div>
          <div class="dash-tile__label">{{ t.label }}</div>
        </component>
      </div>

      <div class="row q-col-gutter-md q-mt-xs">
        <div class="col-12 col-lg-6">
          <AppSection title="Most Recent Orders">
            <q-inner-loading :showing="loading && !data" />
            <q-markup-table flat dense wrap-cells>
              <thead>
                <tr>
                  <th class="text-left">Order #</th>
                  <th class="text-left">Date</th>
                  <th class="text-left">Customer</th>
                  <th class="text-center">Status</th>
                  <th class="text-right">Total</th>
                  <th v-if="canOrders" class="text-center">View</th>
                </tr>
              </thead>
              <tbody>
                <tr v-if="data && !data.recentOrders.length">
                  <td :colspan="canOrders ? 6 : 5" class="text-center text-grey-6 q-pa-lg">No orders yet.</td>
                </tr>
                <tr v-for="o in data?.recentOrders || []" :key="o.id">
                  <td class="text-weight-bold">{{ o.orderNumber }}</td>
                  <td>{{ $datetime(o.placedOnUtc) }}</td>
                  <td>{{ o.customerName || '—' }}</td>
                  <td class="text-center"><q-badge :color="orderStatusColor(o.status)" :label="o.status" /></td>
                  <td class="text-right">{{ money(o.totalAmount, o.currencyCode) }}</td>
                  <td v-if="canOrders" class="text-center">
                    <q-btn flat round dense icon="o_visibility" :aria-label="`View order ${o.orderNumber}`" :to="{ name: 'admin-order-detail', params: { id: o.id } }" />
                  </td>
                </tr>
              </tbody>
            </q-markup-table>
          </AppSection>
        </div>
        <div class="col-12 col-lg-6">
          <AppSection title="Sales Last 7 Days">
            <SalesLineChart v-if="data" :data="data.dailySales" :money="money" />
            <q-skeleton v-else-if="loading" height="260px" square />
          </AppSection>
        </div>
      </div>
    </template>
  </q-page>
</template>

<script setup>
/*
 * Admin home dashboard, as PHP /echo/dashboard: five coloured tiles (today's sales, lifetime sales, lifetime order
 * average, customers, products), the ten newest orders and the last seven days' sales. Cancelled orders are not sales.
 */
import { computed, onMounted, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { useAuthStore } from 'stores/auth'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { usePermissions, Permissions } from 'composables/usePermissions'
import { dashboardApi } from 'modules/dashboard/api'
import { orderStatusColor } from 'modules/orders/api'
import AppListHeader from 'components/common/AppListHeader.vue'
import AppSection from 'components/common/AppSection.vue'
import SalesLineChart from 'modules/dashboard/components/SalesLineChart.vue'

const auth = useAuthStore()
const notify = useNotify()
const { has } = usePermissions()
const canView = computed(() => has(Permissions.DashboardRead))
const canOrders = computed(() => has('Orders.Read'))

const data = ref(null)
const loading = ref(false)

function money (value, currency = 'USD') {
  return Number(value || 0).toLocaleString('en-US', { style: 'currency', currency: currency || 'USD' })
}
const count = (v) => Number(v || 0).toLocaleString('en-US')

// Colours and links follow the PHP tiles.
const tiles = computed(() => {
  const d = data.value || {}
  return [
    { label: "Today's Sales", value: money(d.todaySales), icon: 'o_payments', color: '#71007e', light: '#af55b9', to: '/operational-reports?tab=best-sellers' },
    { label: 'Lifetime Sales', value: money(d.lifetimeSales), icon: 'o_bar_chart', color: '#75b554', light: '#82c560', to: '/operational-reports?tab=best-sellers' },
    { label: 'Lifetime Order Average', value: money(d.lifetimeOrderAverage), icon: 'o_shopping_basket', color: '#ff6600', light: '#ff8838', to: '/operational-reports?tab=customers' },
    { label: 'Total Customers', value: count(d.totalCustomers), icon: 'o_groups', color: '#e31b0c', light: '#e34f44', to: has('Users.Read') ? '/customers' : null },
    { label: 'Total Products', value: count(d.totalProducts), icon: 'o_inventory_2', color: '#37a0d0', light: '#66b2d4', to: has('Catalog.Read') ? '/catalog/products' : null }
  ]
})

async function load () {
  loading.value = true
  try {
    data.value = await dashboardApi.get()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    loading.value = false
  }
}

onMounted(() => { if (canView.value) load() })
</script>

<style scoped>
.dash-tiles {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
  gap: 16px;
}
.dash-tile {
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border-radius: 8px;
  color: #fff;
  text-decoration: none;
}
.dash-tile__body {
  position: relative;
  flex: 1;
  min-height: 96px;
  padding: 16px;
  display: flex;
  align-items: center;
  background: var(--tile-light);
}
.dash-tile__value {
  position: relative;
  z-index: 1;
  font-size: 24px;
  font-weight: 700;
  overflow-wrap: anywhere;
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.45);
}
.dash-tile__icon {
  position: absolute;
  right: 12px;
  bottom: 8px;
  font-size: 52px;
  color: var(--tile);
}
.dash-tile__label {
  padding: 8px 16px;
  font-weight: 600;
  background: var(--tile);
  text-shadow: 0 1px 2px rgba(0, 0, 0, 0.45);
}
</style>
