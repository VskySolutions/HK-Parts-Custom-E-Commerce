<template>
  <q-page class="q-pa-md storefront-container">
    <q-inner-loading :showing="working" color="primary" />
    <q-card v-if="!working && failed" flat bordered class="q-mx-auto" style="max-width: 520px">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_remove_shopping_cart" color="grey-6" size="56px" />
        <div class="text-h6 text-weight-bold q-mt-md">This cart is no longer available</div>
        <div class="text-body2 text-grey-8 q-mt-sm">
          The link has expired, or the order was already placed. Your current cart is still here.
        </div>
        <div class="row justify-center q-gutter-sm q-mt-lg">
          <q-btn unelevated color="primary" no-caps label="View cart" :to="{ name: 'shop-cart' }" />
          <q-btn flat color="primary" no-caps label="Keep shopping" :to="{ name: 'shop-home' }" />
        </div>
      </q-card-section>
    </q-card>
  </q-page>
</template>

<script setup>
/*
 * The abandoned-cart email's cart link (PHP /abandoned-cart/{token}/{rule}): the API marks the cart as brought back
 * by the email's rule (its conversion when ordered) and returns the guest cart's session, which this browser adopts.
 * A customer's cart opens after sign-in.
 */
import { ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { followupLinkApi } from 'modules/storefront/api'
import { useCart } from 'modules/storefront/composables/useCart'
import { useCustomerAuthStore } from 'stores/customerAuth'

const route = useRoute()
const router = useRouter()
const { adoptSession } = useCart()
const auth = useCustomerAuthStore()
const working = ref(true)
const failed = ref(false)

onMounted(async () => {
  try {
    const result = await followupLinkApi.restoreCart(String(route.query.token || ''))
    if (!result?.restored) {
      failed.value = true
      return
    }
    if (result.requiresLogin) {
      if (auth.isAuthenticated) router.replace({ name: 'shop-cart' })
      else router.replace({ path: '/auth/login', query: { redirect: '/shop/cart' } })
      return
    }
    await adoptSession(result.sessionId)
    router.replace({ name: 'shop-cart' })
  } catch (e) {
    failed.value = true
  } finally {
    working.value = false
  }
})
</script>
