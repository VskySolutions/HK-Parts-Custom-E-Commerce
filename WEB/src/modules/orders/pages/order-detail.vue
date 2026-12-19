<template>
  <q-page class="app-page order-detail-page">
    <AppDetailHeader
      :breadcrumbs="[
        { label: 'Home', icon: 'o_home', to: '/dashboard' },
        { label: 'Orders', to: '/orders' },
        { label: order ? order.orderNumber : 'Order' }
      ]"
      :status="order ? order.status : ''"
      :status-color="order ? statusColor(order.status) : 'grey'"
      @back="$router.push({ name: 'admin-orders' })"
    >
      <template #actions>
        <q-btn outline color="grey-8" no-caps icon="o_receipt_long" label="Invoice" class="q-mr-xs" :to="{ name: 'admin-order-invoice', params: { id: route.params.id } }" target="_blank" />
        <q-btn outline color="grey-8" no-caps icon="o_download" label="Invoice Download" class="q-mr-xs" @click="downloadInvoice" />
        <q-btn outline color="grey-8" no-caps icon="o_description" label="Packing slip" @click="downloadPackingSlip" />
      </template>
    </AppDetailHeader>

    <q-inner-loading :showing="loading" />

    <div v-if="order" class="row q-col-gutter-md">
      <!-- Left: summary + lines + timeline + shipments -->
      <div class="col-12 col-md-8">
        <AppSection title="Summary">
          <q-banner v-if="isRefunded" dense class="bg-deep-orange-1 text-deep-orange-10 rounded-borders q-mb-md">
            <template #avatar><q-icon name="o_currency_exchange" color="deep-orange-10" /></template>
            This order has been refunded. It can no longer be processed, shipped or delivered.
          </q-banner>
          <!-- Guest checkout U-63: the buyer asked to cancel. Staff cancel it with the status actions (payment voided / refunded there). -->
          <q-banner v-if="order.cancelRequestedOnUtc && !['Cancelled', 'Refunded'].includes(order.status)" dense class="bg-orange-1 text-orange-10 rounded-borders q-mb-md">
            <template #avatar><q-icon name="o_report" color="orange-10" /></template>
            <span class="text-weight-medium">Cancellation requested</span> by the customer on {{ formatDate(order.cancelRequestedOnUtc) }}.
            <span v-if="order.cancelRequestReason"> Reason: {{ order.cancelRequestReason }}.</span>
            Cancel the order to void or refund the payment, or contact the customer.
          </q-banner>
          <q-banner v-if="order.ebayOrderId" dense class="bg-indigo-1 text-indigo-10 rounded-borders q-mb-md">
            <template #avatar><q-badge color="indigo-7" label="eBay" /></template>
            <div><span class="text-weight-medium">eBay Order Number:</span> {{ order.ebayOrderId }}</div>
            <div v-if="order.ebayBuyerMessage" class="text-caption q-mt-xs"><span class="text-weight-medium">Buyer message:</span> {{ order.ebayBuyerMessage }}</div>
          </q-banner>
          <div class="row q-col-gutter-md text-body2">
            <div class="col-12 col-sm-6">
              <div class="text-caption text-grey-7">Customer</div>
              <div class="text-weight-medium row items-center no-wrap">
                <a
                  v-if="order.customerId"
                  class="text-primary cursor-pointer"
                  @click="router.push({ name: 'admin-customer-detail', params: { id: order.customerId } })"
                >{{ order.contactName || 'View customer' }}</a>
                <span v-else>{{ order.contactName || '—' }}</span>
                <!-- Guest checkout A-21: no account behind this order. -->
                <q-badge v-if="order.isGuest" color="grey-7" outline label="Guest checkout" class="q-ml-sm" />
                <!-- PHP order view "Customer Group": the buyer's group when the order was placed. -->
                <q-badge v-if="order.customerGroupName" color="blue-grey-6" outline :label="order.customerGroupName" class="q-ml-sm">
                  <q-tooltip>Customer group when the order was placed</q-tooltip>
                </q-badge>
              </div>
              <div class="text-grey-8 row items-center no-wrap">
                {{ order.contactEmail || '' }}
                <q-btn
                  v-if="order.isGuest && !order.customerId"
                  flat
                  dense
                  round
                  size="sm"
                  icon="o_edit"
                  color="primary"
                  class="q-ml-xs"
                  @click="guestEmailOpen = true"
                >
                  <q-tooltip>Change email / resend confirmation</q-tooltip>
                </q-btn>
              </div>
              <div v-if="order.contactPhone" class="text-grey-8">{{ order.contactPhone }}</div>
              <a
                v-if="order.isGuest && order.guestId && !order.customerId"
                class="text-primary cursor-pointer text-caption"
                @click="router.push({ name: 'admin-guest-customers' })"
              >This guest's other orders</a>
              <GuestOrderEmailDialog
                v-model="guestEmailOpen"
                :order-id="order.id"
                :current-email="order.contactEmail || ''"
                @saved="load"
              />
            </div>
            <div class="col-12 col-sm-6">
              <div class="text-caption text-grey-7">Placed</div>
              <div>{{ formatDate(order.placedOnUtc) }}</div>
              <div class="text-caption text-grey-7 q-mt-sm">Payment</div>
              <q-badge :color="paymentStatusColor(order.paymentStatus)" :label="humanizeEnum(order.paymentStatus) || '—'" />
            </div>
            <div class="col-12 col-sm-6">
              <div class="text-caption text-grey-7">Fulfilment</div>
              <div>
                {{ order.isPickup ? 'Pickup in store' : 'Delivery' }}
                <span v-if="order.assignedStoreName && (multiStore || order.isPickup)" class="text-grey-8">· {{ order.assignedStoreName }}</span>
              </div>
            </div>
            <div v-if="order.shippingMethodName || order.shippingCarrier || order.trackingNumber" class="col-12 col-sm-6">
              <div class="text-caption text-grey-7">Shipping</div>
              <div>
                <span v-if="order.shippingMethodName">{{ order.shippingMethodName }}</span>
                <span v-if="order.shippingCarrier" class="text-grey-8"> · {{ order.shippingCarrier }}</span>
                <span v-if="!order.shippingMethodName && !order.shippingCarrier">—</span>
              </div>
              <div v-if="order.trackingNumber" class="text-grey-8">Tracking: {{ order.trackingNumber }}</div>
            </div>
            <!-- Shipping settings frozen at placement (one row per shipment). -->
            <div v-for="(s, i) in order.shippings || []" :key="i" class="col-12">
              <div class="text-caption text-grey-7">
                Shipping as placed<span v-if="(order.shippings || []).length > 1"> · {{ humanizeEnum(s.shipmentType) }}</span>
              </div>
              <q-markup-table flat dense bordered class="q-mt-xs">
                <tbody>
                  <tr>
                    <td class="text-grey-8">Method</td>
                    <td>
                      {{ s.displayName || '—' }}
                      <span v-if="s.carrier" class="text-grey-7"> · {{ s.carrier }}</span>
                      <span v-if="s.methodName && s.methodName !== s.methodId" class="text-grey-6 text-caption"> ({{ s.methodName }})</span>
                    </td>
                    <td class="text-right">{{ formatMoney(s.methodPrice) }}</td>
                  </tr>
                  <!-- Address verification at checkout (AV-15): flag unverified or customer-overridden addresses. -->
                  <tr v-if="s.addressVerifyStatus && s.addressVerifyStatus !== 'NotChecked'">
                    <td class="text-grey-8">Address check</td>
                    <td colspan="2">
                      <q-badge v-if="s.addressVerifyStatus === 'Unavailable'" color="warning" text-color="dark" label="Not verified (service unavailable)" />
                      <q-badge v-else-if="s.addressOverridden" color="orange-2" text-color="orange-10" label="Customer kept their own address over the suggestion" />
                      <q-badge v-else color="green-1" text-color="positive" label="Verified" />
                    </td>
                  </tr>
                  <tr v-if="s.signatureRequired">
                    <td class="text-grey-8">Signature required</td>
                    <td>Yes</td>
                    <td class="text-right">{{ formatMoney(s.signatureFee) }}</td>
                  </tr>
                  <tr v-if="s.insuranceSelected">
                    <td class="text-grey-8">Insurance</td>
                    <td>Declared value {{ formatMoney(s.declaredValue) }}</td>
                    <td class="text-right">{{ formatMoney(s.insuranceFee) }}</td>
                  </tr>
                  <tr v-if="s.shipToType === 'FflDealer' || s.containsFflItems">
                    <td class="text-grey-8 vertical-top">Ship to FFL dealer</td>
                    <td colspan="2">
                      <!-- FFL-91: FFL Required Shipment, number and the ATF eZ Check link. -->
                      <div class="text-negative text-weight-medium">FFL Required Shipment</div>
                      <div class="text-weight-medium">
                        FFL {{ s.fflDealerName || '—' }}
                        <q-btn
                          v-if="s.fflDealerKey"
                          flat dense no-caps size="sm" color="primary" icon="o_edit_note" label="Update Dealer Data"
                          @click="openFflDealerData(s)"
                        />
                      </div>
                      <div v-if="s.fflDealerStreet">{{ s.fflDealerStreet }}</div>
                      <div v-if="s.fflDealerCity">{{ s.fflDealerCity }}, {{ s.fflDealerState }} {{ s.fflDealerZip }}</div>
                      <div v-if="s.fflDealerPhone">{{ s.fflDealerPhone }}</div>
                      <div v-if="s.fflNumber">
                        FFL Number: {{ s.fflNumber }}
                        <a :href="FFL_EZ_CHECK_URL" target="_blank" rel="noopener noreferrer" class="text-primary q-ml-sm">Validate FFL</a>
                      </div>
                      <div v-if="s.fflSource === 'Admin'" class="text-caption text-grey-7">Dealer changed by an administrator.</div>
                      <q-btn
                        v-if="canChangeFflDealer"
                        outline dense no-caps size="sm" color="primary" icon="o_swap_horiz" class="q-mt-xs"
                        label="Select New Shipping Dealer"
                        @click="openFflChangeDealer(s)"
                      />
                    </td>
                  </tr>
                  <tr class="text-weight-medium">
                    <td>Shipping total</td>
                    <td class="text-grey-7 text-caption">
                      {{ s.itemCount }} item{{ s.itemCount === 1 ? '' : 's' }}<span v-if="s.weightLb"> · {{ s.weightLb }} lb</span>
                      <span v-if="!s.signatureRequired && !s.insuranceSelected"> · no add-ons</span>
                    </td>
                    <td class="text-right">{{ formatMoney(s.shippingTotal) }}</td>
                  </tr>
                </tbody>
              </q-markup-table>
            </div>
            <div class="col-12">
              <div class="text-caption text-grey-7">{{ order.hasFflItems ? 'Customer address' : 'Ship to' }}</div>
              <div>{{ shipAddress }}</div>
              <div v-if="order.hasFflItems" class="text-caption text-grey-7">
                FFL items ship to the dealer above<span v-if="(order.shippings || []).some((x) => x.shipmentType === 'NonFfl')">; the other items ship here</span>.
              </div>
            </div>
            <div v-if="order.billingAddress" class="col-12">
              <div class="text-caption text-grey-7">Bill to</div>
              <div>{{ billName }}</div>
              <div>{{ billAddress }}</div>
              <div v-if="order.billingAddress.phoneNumber" class="text-caption text-grey-7">{{ order.billingAddress.phoneNumber }}</div>
            </div>
          </div>
        </AppSection>

        <AppSection title="Line items" class="q-mt-md">
          <q-markup-table flat dense>
            <thead>
              <tr>
                <th class="text-left">Product</th>
                <th class="text-left">SKU</th>
                <th class="text-right">Qty</th>
                <th class="text-right">Shipped</th>
                <th class="text-right">Unit</th>
                <th class="text-right">Total</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="l in order.lines" :key="l.id">
                <td>
                  {{ l.productName }}
                  <q-badge v-if="l.isFfl" color="deep-orange" label="FFL" class="q-ml-xs"><q-tooltip>Ships to the FFL dealer</q-tooltip></q-badge>
                  <q-badge v-if="l.isRefunded" color="grey-7" label="Refunded" class="q-ml-xs" />
                  <AppLineCustomAttributes :attributes="l.customAttributes" />
                </td>
                <td>{{ l.sku || '—' }}</td>
                <td class="text-right">{{ l.quantity }}</td>
                <td class="text-right">{{ shippedFor(l.id) }}</td>
                <td class="text-right">
                  <span
                    v-if="l.discountAmount > 0"
                    class="text-grey-6 q-mr-xs"
                    style="text-decoration: line-through"
                  >{{ formatMoney(l.originalUnitPrice) }}</span>
                  {{ formatMoney(l.unitPrice) }}
                </td>
                <td class="text-right">{{ formatMoney(l.lineTotal) }}</td>
              </tr>
            </tbody>
          </q-markup-table>
        </AppSection>

        <!-- Order Attributes answered at checkout (PHP parity). -->
        <AppSection v-if="(order.attributeValues || []).length" title="Order Attributes" class="q-mt-md">
          <div v-for="a in order.attributeValues" :key="a.orderAttributeId" class="q-mb-xs">
            <span class="text-weight-medium">{{ a.name }}:</span>
            <span v-if="a.type !== 'TextArea'"> {{ a.value }}</span>
            <div v-else class="q-ml-md" style="white-space: pre-wrap">{{ a.value }}</div>
          </div>
        </AppSection>

        <AppSection title="Payment" class="q-mt-md">
          <div v-if="!payments.length" class="text-grey-9">No payment records for this order.</div>
          <q-list v-else separator>
            <q-item v-for="p in payments" :key="p.id">
              <q-item-section>
                <q-item-label class="text-weight-medium">
                  {{ paymentMethodLabel(p.method) }}
                  <q-badge class="q-ml-sm" :color="paymentStatusColor(p.status)" :label="humanizeEnum(p.status)" />
                </q-item-label>
                <q-item-label v-if="p.transactionId || p.authorizationId || p.gatewayReference" caption class="text-grey-9">
                  <span v-if="p.transactionId" class="q-mb-xs">Txn :- {{ p.transactionId }}</span>
                  <span v-else-if="p.authorizationId" class="q-mb-xs">Auth :- {{ p.authorizationId }}</span><br />
                  <span v-if="p.gatewayReference" class="q-mb-xs">Ref :- {{ p.gatewayReference }}</span>
                </q-item-label>
                <q-item-label v-if="p.authorizedOnUtc || p.capturedOnUtc || p.refundedOnUtc" caption class="text-grey-9">
                  <span v-if="p.authorizedOnUtc" class="q-mb-xs">Authorized :- {{ formatDate(p.authorizedOnUtc) }}</span><br />
                  <span v-if="p.capturedOnUtc" class="q-mb-xs">Captured :- {{ formatDate(p.capturedOnUtc) }}</span><br />
                  <span v-if="p.refundedOnUtc" class="q-mb-xs">Refunded :- {{ formatDate(p.refundedOnUtc) }}</span>
                </q-item-label>
                <!-- Card + verification detail (Authorize.Net AN-18) -->
                <q-item-label v-if="p.cardType || p.cardLastFour || p.authCode" caption class="text-grey-9">
                  <span v-if="p.cardType || p.cardLastFour">{{ p.cardType || 'Card' }}<span v-if="p.cardLastFour"> •••• {{ p.cardLastFour }}</span></span>
                  <span v-if="p.authCode"> · Auth code {{ p.authCode }}</span>
                  <span v-if="p.avsResultCode"> · AVS {{ p.avsResultCode }}</span>
                  <span v-if="p.cvvResultCode"> · CVV {{ p.cvvResultCode }}</span>
                </q-item-label>
                <q-item-label v-if="p.customerProfileId" caption class="text-grey-8">
                  Customer profile {{ p.customerProfileId }}<span v-if="p.customerPaymentProfileId"> · payment profile {{ p.customerPaymentProfileId }}</span>
                </q-item-label>
                <!-- AN-23: authorization age, warning from day 25 (Authorize.Net auths lapse after 30 days) -->
                <q-item-label v-if="p.status === 'Authorized' && p.authorizedOnUtc" caption :class="authAgeDays(p) >= 25 ? 'text-negative text-weight-medium' : 'text-orange-9'" class="q-mb-xs">
                  Authorized {{ authAgeDays(p) }} day{{ authAgeDays(p) === 1 ? '' : 's' }} ago<span v-if="p.authorizationExpiresUtc"> · expires {{ formatDate(p.authorizationExpiresUtc) }}</span>
                  <span v-if="authAgeDays(p) >= 25"> · capture soon or it will lapse</span>
                </q-item-label>
                <q-item-label v-if="p.status === 'HeldForReview'" caption class="text-amber-10 q-mb-xs">
                  Held for review by the gateway's fraud filters. Approve or decline it in the gateway, then check the status here.
                </q-item-label>
                <q-item-label v-if="p.poNumber" caption class="text-grey-8">PO number {{ p.poNumber }}</q-item-label>
                <q-item-label v-if="p.errorMessage" caption class="text-negative q-mb-xs">{{ p.errorMessage }}</q-item-label>
                <q-item-label v-if="p.gatewayResponseText && p.status === 'Failed'" caption class="text-grey-8 q-mb-xs">
                  Gateway: {{ p.gatewayResponseText }}<span v-if="p.gatewayReasonCode"> (code {{ p.gatewayReasonCode }})</span>
                </q-item-label>

                <!-- Gateway operations on this payment (sale, capture, void, refund) -->
                <q-expansion-item v-if="p.transactions && p.transactions.length" dense dense-toggle switch-toggle-side
                  :label="`History (${p.transactions.length})`" header-class="q-px-none text-caption text-grey-8">
                  <q-markup-table flat dense class="q-mt-xs">
                    <tbody>
                      <tr v-for="t in p.transactions" :key="t.id">
                        <td class="text-caption">{{ formatDate(t.createdOnUtc) }}</td>
                        <td class="text-caption">{{ humanizeEnum(t.type) }}</td>
                        <td class="text-caption text-right">{{ formatMoney(t.amount) }}</td>
                        <td class="text-caption">
                          <q-badge :color="t.success ? 'positive' : 'negative'" :label="t.success ? 'OK' : 'Failed'" />
                        </td>
                        <td class="text-caption">{{ t.transactionId || '' }}</td>
                        <td class="text-caption text-grey-8" style="white-space: normal">
                          {{ t.message || '' }}<span v-if="t.reasonCode"> ({{ t.reasonCode }})</span>
                        </td>
                      </tr>
                    </tbody>
                  </q-markup-table>
                </q-expansion-item>
              </q-item-section>
              <q-item-section side top>
                <div class="text-weight-medium">{{ p.currencyCode }} {{ formatMoney(p.amount) }}</div>
                <div v-if="p.authorizedAmount && p.authorizedAmount !== p.amount" class="text-caption text-grey-7">
                  authorized {{ formatMoney(p.authorizedAmount) }}
                </div>
                <div v-if="p.refundedAmount > 0" class="text-caption text-deep-orange">
                  −{{ formatMoney(p.refundedAmount) }} refunded
                </div>
                <q-btn v-if="p.status === 'AwaitingPayment' && p.method === 'PurchaseOrder'"
                  class="q-mt-xs" color="primary" unelevated dense no-caps size="sm" icon="o_payments" label="Mark paid"
                  @click="openChargeDialog(p)" />
                <q-btn v-if="p.status === 'Authorized' && p.method !== 'CashOnDelivery' && p.method !== 'BankTransfer'"
                  class="q-mt-xs" color="primary" unelevated dense no-caps size="sm" icon="o_payments" label="Charge"
                  @click="openChargeDialog(p)" />
                <q-btn v-if="p.method === 'AuthorizeNet' && ['HeldForReview', 'Authorized'].includes(p.status)"
                  class="q-mt-xs" flat dense no-caps size="sm" icon="o_sync" label="Check gateway status"
                  :loading="syncBusy[p.id]" @click="syncPayment(p)" />
              </q-item-section>
            </q-item>
          </q-list>
        </AppSection>

        <AppSection title="Shipments" class="q-mt-md">
          <template #actions>
            <q-btn v-if="canShipMore" color="primary" unelevated no-caps size="sm" icon="o_local_shipping" label="Create shipment" @click="openShipmentDialog" />
          </template>
          <div v-if="!shipments.length" class="text-grey-6">No shipments yet.</div>
          <q-list v-else separator>
            <q-item v-for="s in shipments" :key="s.id">
              <q-item-section>
                <q-item-label class="text-weight-medium">{{ s.shipmentNumber }} <q-badge class="q-ml-sm" :color="statusColor(s.status)" :label="s.status" /></q-item-label>
                <q-item-label caption>
                  {{ s.carrier }}<span v-if="s.serviceName"> · {{ s.serviceName }}</span>
                  <span v-if="s.trackingNumber"> · {{ s.trackingNumber }}</span>
                  · {{ s.lines.reduce((n, x) => n + x.quantity, 0) }} items
                </q-item-label>
              </q-item-section>
              <q-item-section side>
                <q-btn v-if="s.labelPdfUrl" flat dense no-caps size="sm" icon="o_download" label="Label" type="a" :href="s.labelPdfUrl" target="_blank" />
                <!-- Generate label hidden until a working carrier adapter (e.g. Stamps.com) exists -->
                <!-- <q-btn v-else flat dense no-caps size="sm" icon="o_label" label="Generate label" :loading="labelBusy[s.id]" @click="generateLabel(s)" /> -->
              </q-item-section>
            </q-item>
          </q-list>
        </AppSection>

        <AppSection title="Returns" class="q-mt-md">
          <template #actions>
            <q-btn flat color="grey-8" no-caps icon="o_pending_actions" :disable="isRefunded" label="Return request (review workflow)" @click="openReturnDialog" />
            <q-btn :disable="isRefunded" unelevated color="primary" no-caps icon="o_account_balance_wallet" label="Apply credit" :to="{ name: 'admin-order-quick-return', params: { id: route.params.id } }" />
          </template>
          <div v-if="!returns.length" class="text-grey-6">No returns for this order.</div>
          <q-list v-else separator dense>
            <q-item v-for="r in returns" :key="r.id" clickable @click="router.push({ name: 'admin-rma-detail', params: { id: r.id } })">
              <q-item-section>
                <q-item-label class="text-weight-medium">{{ r.rmaNumber }}</q-item-label>
                <q-item-label caption>{{ formatDate(r.requestedOnUtc) }} · {{ r.unitCount }} unit(s)</q-item-label>
              </q-item-section>
              <q-item-section side>
                <q-badge :color="rmaStatusColor(r.status)" :label="humanizeEnum(r.status)" />
                <div class="text-caption q-mt-xs">{{ formatMoney(r.totalRefund) }}</div>
              </q-item-section>
            </q-item>
          </q-list>
        </AppSection>

        <AppSection title="Timeline" class="q-mt-md">
          <div v-if="!history.length" class="text-grey-6">No status changes yet.</div>
          <q-timeline v-else color="primary">
            <q-timeline-entry
              v-for="h in history"
              :key="h.id"
              :title="`${h.fromStatus} → ${h.toStatus}`"
              :subtitle="formatDate(h.changedOnUtc, true)"
            >
              <div v-if="h.note" class="text-body2">{{ h.note }}</div>
            </q-timeline-entry>
          </q-timeline>
        </AppSection>
      </div>

      <!-- Right: totals + action panel -->
      <div class="col-12 col-md-4">
        <AppSection title="Order totals">
          <div class="text-body2">
            <div class="row justify-between q-py-xs">
              <span class="text-grey-7">Subtotal</span><span>{{ money(listSubtotal) }}</span>
            </div>
            <div v-if="order.groupDiscountTotal > 0" class="row justify-between q-py-xs">
              <span class="text-grey-7">Customer group discount</span>
              <span class="text-negative">−{{ money(order.groupDiscountTotal) }}</span>
            </div>
            <div v-if="order.discountTotal > 0" class="row justify-between q-py-xs">
              <span class="text-grey-7">Discount<span v-if="order.appliedCouponCode"> ({{ order.appliedCouponCode }})</span></span>
              <span class="text-negative">−{{ money(order.discountTotal) }}</span>
            </div>
            <div class="row justify-between q-py-xs">
              <span class="text-grey-7">Shipping</span><span>{{ money(order.shippingTotal) }}</span>
            </div>
            <div class="row justify-between q-py-xs">
              <span class="text-grey-7">Tax <q-badge v-if="order.taxFlaggedForReview" color="orange" label="review" class="q-ml-xs" /></span>
              <span>{{ money(order.taxTotal) }}</span>
            </div>
            <div v-if="order.taxRefundedTotal > 0" class="row justify-between q-py-xs">
              <span class="text-grey-7">Tax refunded</span><span class="text-deep-orange">−{{ money(order.taxRefundedTotal) }}</span>
            </div>
            <div v-if="order.paymentFeeTotal > 0" class="row justify-between q-py-xs">
              <span class="text-grey-7">Payment fee<span v-if="order.paymentFeePercent"> ({{ order.paymentFeePercent }}%)</span></span>
              <span>{{ money(order.paymentFeeTotal) }}</span>
            </div>
            <q-separator class="q-my-sm" />
            <div class="row justify-between items-center">
              <span class="text-weight-medium">Total</span>
              <span class="text-h6">{{ money(order.totalAmount) }}</span>
            </div>
            <!-- Paid (partly or fully) with a gift certificate -->
            <template v-if="order.giftCertificateAppliedAmount > 0">
              <div class="row justify-between q-py-xs">
                <span class="text-grey-7">
                  Gift Certificate
                  (<router-link v-if="order.giftCertificateId" :to="{ name: 'gift-certificate-detail', params: { id: order.giftCertificateId } }" class="text-primary">{{ order.giftCertificateCode }}</router-link><span v-else>{{ order.giftCertificateCode }}</span>)
                </span>
                <span class="text-negative">−{{ money(order.giftCertificateAppliedAmount) }}</span>
              </div>
              <div class="row justify-between q-py-xs">
                <span class="text-grey-7">Charged to the payment method</span>
                <span>{{ money(Math.max(0, order.totalAmount - order.giftCertificateAppliedAmount)) }}</span>
              </div>
            </template>
          </div>
        </AppSection>

        <!-- Gift certificates this order purchased (staff mail physical cards with these codes) -->
        <AppSection v-if="order.issuedGiftCertificates && order.issuedGiftCertificates.length" title="Gift certificates issued" class="q-mt-md">
          <div v-for="g in order.issuedGiftCertificates" :key="g.id" class="row items-center justify-between q-py-xs">
            <div>
              <router-link :to="{ name: 'gift-certificate-detail', params: { id: g.id } }" class="text-primary text-weight-medium" style="font-family: monospace">{{ g.code }}</router-link>
              <div class="text-caption text-grey-7">
                {{ g.isOnline ? (g.emailSentAtUtc ? `Emailed to ${g.recipientEmail}` : `Email to ${g.recipientEmail || '—'} pending`) : 'Physical card: mail it to the customer' }}
              </div>
            </div>
            <div class="text-right">
              <div>{{ money(g.amount) }}</div>
              <div class="text-caption text-grey-7">Balance {{ money(g.balance) }}</div>
            </div>
          </div>
        </AppSection>

        <AppSection title="Actions" class="q-mt-md">
          <div class="column q-gutter-sm">
            <q-btn
              v-for="t in transitions"
              :key="t"
              :color="t === 'Cancelled' ? 'negative' : 'primary'"
              :outline="t === 'Cancelled'"
              unelevated
              no-caps
              :icon="transitionIcon(t)"
              :label="`Mark as ${t}`"
              @click="onTransition(t)"
            />
            <div v-if="!transitions.length" class="text-grey-6 text-caption">No further status changes available.</div>
            <q-separator class="q-my-sm" />
            <q-btn outline color="deep-orange" no-caps icon="o_currency_exchange" label="Refund" :disable="!canRefund" @click="openRefundDialog">
              <q-tooltip v-if="!canRefund">{{ isRefunded ? 'This order has already been refunded.' : 'There is no captured payment to refund.' }}</q-tooltip>
            </q-btn>
          </div>
        </AppSection>
      </div>
    </div>

    <!-- Tracking dialog (Ship transition) -->
    <q-dialog v-model="trackingDialog.open">
      <q-card style="min-width: 380px">
        <q-card-section class="text-subtitle1 text-weight-medium">Mark as shipped</q-card-section>
        <q-card-section class="q-gutter-sm">
          <q-select v-model="trackingDialog.carrier" :options="carrierOptions" emit-value map-options dense outlined label="Carrier" :rules="[(v) => !!v || 'Required']"><template #no-option><q-item><q-item-section class="text-grey-7">No active carrier. Switch one on in Shipping → Configuration and give it an active credential in Integrations.</q-item-section></q-item></template></q-select>
          <q-input v-model="trackingDialog.trackingNumber" dense outlined label="Tracking number" :rules="[(v) => !!v || 'Required']" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated no-caps label="Ship" :loading="busy" @click="confirmShip" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Create shipment dialog -->
    <q-dialog v-model="shipmentDialog.open">
      <q-card style="min-width: 460px; max-width: 95vw">
        <q-card-section class="text-subtitle1 text-weight-medium">{{ shipmentDialog.markShipped ? 'Mark as shipped' : 'Create shipment' }}</q-card-section>
        <q-card-section v-if="shipmentDialog.markShipped" class="text-caption text-grey-7 q-pt-none">Ships every remaining item as one shipment. To ship only some items, lower the quantities; the order becomes Shipped once everything has gone out.</q-card-section>
        <q-card-section class="q-gutter-sm scroll" style="max-height: 60vh">
          <div v-for="row in shipmentDialog.lines" :key="row.orderLineItemId" class="row items-center q-col-gutter-sm">
            <div class="col">
              <div class="text-body2">{{ row.productName }}</div>
              <div class="text-caption text-grey-6">Remaining: {{ row.remaining }}</div>
            </div>
            <div class="col-4">
              <q-input v-model.number="row.quantity" type="number" dense outlined min="0" :max="row.remaining" />
            </div>
          </div>
          <q-separator class="q-my-sm" />
          <q-select v-model="shipmentDialog.carrier" :options="carrierOptions" emit-value map-options dense outlined label="Carrier" :rules="[(v) => !!v || 'Required']"><template #no-option><q-item><q-item-section class="text-grey-7">No active carrier. Switch one on in Shipping → Configuration and give it an active credential in Integrations.</q-item-section></q-item></template></q-select>
          <q-input v-model="shipmentDialog.trackingNumber" dense outlined label="Tracking number (optional)" />
          <q-input v-model="shipmentDialog.serviceName" dense outlined label="Service (optional)" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated no-caps :label="shipmentDialog.markShipped ? 'Ship' : 'Create shipment'" :loading="busy" @click="confirmShipment" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Charge (capture) an authorize-only payment: never more than the authorized amount (AN-20/21) -->
    <q-dialog v-model="chargeDialog.open">
      <q-card style="min-width: 380px">
        <q-card-section class="text-subtitle1 text-weight-medium">Charge payment</q-card-section>
        <q-card-section class="q-gutter-sm">
          <div class="text-caption text-grey-7">
            Authorized: {{ chargeDialog.currency }} {{ formatMoney(chargeDialog.max) }}. Capture that amount, or less if the order total was reduced.
          </div>
          <q-input v-model.number="chargeDialog.amount" type="number" dense outlined label="Amount to capture" min="0.01" :max="chargeDialog.max" step="0.01"
            :rules="[(v) => (v > 0 && v <= chargeDialog.max) || `Between 0.01 and ${formatMoney(chargeDialog.max)}`]" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated no-caps label="Charge" :loading="busy"
            :disable="!(chargeDialog.amount > 0 && chargeDialog.amount <= chargeDialog.max)" @click="confirmCharge" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Refund dialog -->
    <q-dialog v-model="refundDialog.open">
      <q-card style="min-width: 420px">
        <q-card-section class="text-subtitle1 text-weight-medium">Refund order</q-card-section>
        <q-card-section class="q-gutter-sm">
          <q-banner v-if="refundDialog.error" dense class="bg-red-1 text-negative rounded-borders" role="alert">{{ refundDialog.error }}</q-banner>
          <q-option-group v-model="refundDialog.mode" inline :options="[{ label: 'Full refund', value: 'full' }, { label: 'Partial refund', value: 'partial' }]" />
          <div v-if="refundDialog.mode === 'full'" class="text-caption text-grey-7">
            Refunds the full remaining balance and restocks every line item not refunded yet. The order becomes Refunded.
          </div>
          <template v-if="refundDialog.mode === 'partial'">
            <div class="text-caption text-grey-7">Choose the line items to refund — their value and the tax charged on them are refunded, and their stock restocked.</div>
            <q-option-group
              v-model="refundDialog.lineIds"
              type="checkbox"
              :options="order.lines.map((l) => ({ label: `${l.productName} — ${formatMoney(l.lineTotal)}${l.isRefunded ? ' (already refunded)' : ''}`, value: l.id, disable: l.isRefunded }))"
            />
            <div v-if="partialRefundTax > 0" class="text-caption text-grey-8">
              Items {{ formatMoney(partialRefundLines) }} + tax {{ formatMoney(partialRefundTax) }}
            </div>
            <div class="text-body2 text-weight-medium">Refund total: {{ formatMoney(partialRefundTotal) }}</div>
          </template>
          <q-checkbox v-model="refundDialog.manual" dense label="Already refunded manually at the gateway: only record it" />
          <q-input v-model="refundDialog.reason" dense outlined :label="refundDialog.manual ? 'Manual refund reference *' : 'Reason (optional)'" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn color="deep-orange" unelevated no-caps label="Process refund" :loading="busy" :disable="(refundDialog.mode === 'partial' && !refundDialog.lineIds.length) || (refundDialog.manual && !refundDialog.reason.trim())" @click="confirmRefund" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <!-- Create return (staff: phone / counter returns, policy override with a reason) -->
    <q-dialog v-model="returnDialog.open" persistent class="order-detail-page__return-dialog-container">
      <q-card class="return-dialog">
        <q-card-section class="text-subtitle1 text-weight-medium">Return request (review workflow)</q-card-section>
        <q-card-section v-if="returnDialog.loading"><q-spinner /></q-card-section>
        <q-card-section v-else-if="returnDialog.data" class="q-gutter-sm">
          <q-banner v-if="returnDialog.data.reason" dense rounded class="bg-orange-1 text-deep-orange">{{ returnDialog.data.reason }}</q-banner>
          <q-markup-table flat dense class="q-mb-md">
            <thead><tr><th class="text-left">Item</th><th>Returnable</th><th style="width: 90px">Qty</th><th style="width: 220px">Reason</th></tr></thead>
            <tbody>
              <tr v-for="l in returnDialog.lines" :key="l.orderLineItemId">
                <td>
                  {{ l.productName }}
                  <q-badge v-if="l.requiresFfl" color="deep-orange" label="FFL" class="q-ml-xs" />
                  <div v-if="l.ineligibleReason" class="text-caption text-negative">{{ l.ineligibleReason }}</div>
                </td>
                <td class="text-center">{{ l.quantityReturnable }}</td>
                <td><q-input v-model.number="l.quantity" type="number" min="0" :max="l.quantityReturnable" :disable="!l.eligible" dense outlined /></td>
                <td><q-select v-model="l.reasonId" :options="returnDialog.reasons" emit-value map-options dense outlined :disable="!l.eligible" /></td>
              </tr>
            </tbody>
          </q-markup-table>
          <div class="row" :class="$q.screen.width > 600 ? '' : 'q-col-gutter-sm'">
            <div class="col-md-6 col-sm-6 col-xs-12" :class="$q.screen.width > 600 ? 'q-pr-xs' : 'q-pl-md'"><q-select v-model="returnDialog.resolution" :options="rmaResolutionOptions" emit-value map-options dense outlined label="Customer wants" /></div>
            <div class="col-md-6 col-sm-6 col-xs-12" :class="$q.screen.width > 600 ? 'q-pl-xs' : 'q-pl-md'"><q-select v-model="returnDialog.method" :options="rmaReturnMethodOptions" emit-value map-options dense outlined label="Return method" /></div>
          </div>
          <q-input v-model="returnDialog.comment" type="textarea" autogrow dense outlined label="Comment" />
          <q-input v-model="returnDialog.overrideReason" dense outlined label="Policy override reason (needed outside the return policy)" />
          <q-toggle v-model="returnDialog.approve" label="Approve now (skip review)" />
        </q-card-section>
        <q-card-actions align="right">
          <q-btn flat no-caps label="Cancel" v-close-popup />
          <q-btn color="primary" unelevated no-caps label="Create return" :loading="busy" :disable="!returnDialog.lines.some((l) => l.quantity > 0)" @click="createReturn" />
        </q-card-actions>
      </q-card>
    </q-dialog>

    <AppRecordMeta entity-type="order" :record-id="order?.id" />

    <!-- FFL dealer actions (FFL-92/94). -->
    <FflChangeDealerDialog
      v-model="fflChangeDialog.open"
      :order-id="order?.id || null"
      :order-number="order?.orderNumber || ''"
      :default-zip="order?.postalCode || ''"
      :current="fflChangeDialog.shipping"
      @saved="load"
    />
    <FflDealerDataDialog v-model="fflDataDialog.open" :dealer="fflDataDialog.dealer" />
  </q-page>
</template>

<script setup>
/*
 * Admin order detail (WO-114): summary, line items (with shipped counts), status
 * timeline, context-aware status actions, invoice/packing-slip download, partial
 * shipments (create + label), and refunds — all against the existing admin APIs.
 */
import { ref, reactive, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useQuasar } from 'quasar'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { useStoreMode } from 'composables/useStoreMode'
import {
  orderApi, orderStatusColor as statusColor, allowedTransitions, formatMoney, formatDate,
  paymentStatusColor, paymentMethodLabel, humanizeEnum, defaultShipmentCarrier,
  rmaApi, rmaStatusColor, rmaResolutionOptions, rmaReturnMethodOptions
} from 'modules/orders/api'
import { fflAdminApi, FFL_EZ_CHECK_URL } from 'modules/shipping/ffl-api'
import FflChangeDealerDialog from 'modules/shipping/components/FflChangeDealerDialog.vue'
import FflDealerDataDialog from 'modules/shipping/components/FflDealerDataDialog.vue'
import GuestOrderEmailDialog from 'modules/orders/components/GuestOrderEmailDialog.vue'

const route = useRoute()
const { multiStore } = useStoreMode() // single store: the assigned store is shown for pickup orders only
const router = useRouter()
const $q = useQuasar()
const notify = useNotify()

const order = ref(null)
const guestEmailOpen = ref(false)
const history = ref([])
const shipments = ref([])
const payments = ref([])
const loading = ref(false)
const busy = ref(false)
const labelBusy = reactive({})

const trackingDialog = reactive({ open: false, carrier: '', trackingNumber: '' })
const shipmentDialog = reactive({ open: false, markShipped: false, lines: [], carrier: '', trackingNumber: '', serviceName: '' })

// Carrier dropdown (Create shipment / Mark as Shipped): only the active carriers, from the Orders API.
const carrierOptions = ref([])
async function loadCarrierOptions () {
  try {
    carrierOptions.value = (await orderApi.shipmentCarriers()) || []
  } catch (err) {
    carrierOptions.value = []
    notify.error(getApiErrorMessage(err))
  }
}
const refundDialog = reactive({ open: false, mode: 'full', lineIds: [], reason: '', manual: false, error: '' })
const chargeDialog = reactive({ open: false, paymentId: null, amount: 0, max: 0, currency: '' })
const syncBusy = reactive({})

// ---- FFL dealer (FFL-92..95) ----
const fflChangeDialog = reactive({ open: false, shipping: null })
const fflDataDialog = reactive({ open: false, dealer: null })
// Mirrors the server's OrderRefundState.IsRefunded: nothing is left to fulfil.
const isRefunded = computed(() => {
  const o = order.value
  return !!o && (o.status === 'Refunded' || o.paymentStatus === 'Refunded' || (o.lines?.length > 0 && o.lines.every((l) => l.isRefunded)))
})
const canRefund = computed(() => payments.value.some((p) =>
  ['Captured', 'PartiallyRefunded'].includes(p.status) && p.amount > p.refundedAmount))
// The dealer can be changed until the order ships (the server enforces the same rule).
const canChangeFflDealer = computed(() =>
  !!order.value && !['Shipped', 'Delivered', 'Cancelled'].includes(order.value.status) && !isRefunded.value)
function openFflChangeDealer (s) {
  fflChangeDialog.shipping = s
  fflChangeDialog.open = true
}
async function openFflDealerData (s) {
  try {
    fflDataDialog.dealer = await fflAdminApi.dealer(s.fflDealerKey)
    fflDataDialog.open = true
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  }
}

// Whole days since the payment was authorized (AN-23 warns from day 25 of Authorize.Net's 30).
function authAgeDays (p) {
  if (!p.authorizedOnUtc) return 0
  return Math.max(0, Math.floor((Date.now() - new Date(p.authorizedOnUtc).getTime()) / 86400000))
}

function openChargeDialog (p) {
  const max = Number(p.authorizedAmount || p.amount || 0)
  chargeDialog.paymentId = p.id
  chargeDialog.max = max
  chargeDialog.amount = Number(p.amount || max)
  chargeDialog.currency = p.currencyCode
  chargeDialog.open = true
}

async function confirmCharge () {
  busy.value = true
  try {
    await orderApi.capturePayment(chargeDialog.paymentId, Number(chargeDialog.amount))
    notify.success('Payment captured')
    chargeDialog.open = false
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    await load()
  } finally {
    busy.value = false
  }
}

async function syncPayment (p) {
  syncBusy[p.id] = true
  try {
    const updated = await orderApi.syncPayment(p.id)
    notify.success(updated && updated.status !== p.status ? `Payment is now ${humanizeEnum(updated.status)}` : 'No change at the gateway')
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    syncBusy[p.id] = false
  }
}

// A partial refund gives back the chosen lines' totals plus their share of the order's tax (PHP Apply credit):
// order tax × chosen lines ÷ all lines, capped at the tax not yet refunded. Mirrors OrderRefundTax.ForLines.
const partialRefundLines = computed(() => {
  const o = order.value
  if (!o) return 0
  const ids = new Set(refundDialog.lineIds)
  return o.lines.filter((l) => ids.has(l.id)).reduce((sum, l) => sum + (l.lineTotal || 0), 0)
})
const partialRefundTax = computed(() => {
  const o = order.value
  if (!o || !partialRefundLines.value) return 0
  const all = o.lines.reduce((sum, l) => sum + (l.lineTotal || 0), 0)
  if (all <= 0) return 0
  const share = Math.round((o.taxTotal || 0) * Math.min(1, partialRefundLines.value / all) * 100) / 100
  return Math.min(Math.max(0, (o.taxTotal || 0) - (o.taxRefundedTotal || 0)), share)
})
const partialRefundTotal = computed(() => partialRefundLines.value + partialRefundTax.value)

const transitions = computed(() => (order.value ? allowedTransitions(order.value.status, isRefunded.value) : []))
const shipAddress = computed(() => {
  const o = order.value
  if (!o) return '—'
  return [o.addressLine1, o.addressLine2, o.city, o.stateProvince || o.region, o.postalCode, o.countryCode].filter(Boolean).join(', ') || '—'
})
const billName = computed(() => {
  const b = order.value?.billingAddress
  return b ? [b.firstName, b.lastName].filter(Boolean).join(' ') : ''
})
const billAddress = computed(() => {
  const b = order.value?.billingAddress
  if (!b) return '—'
  return [b.addressLine1, b.addressLine2, b.city, b.stateProvince, b.postalCode, b.countryCode].filter(Boolean).join(', ') || '—'
})
const canShipMore = computed(() => !isRefunded.value && (order.value?.lines || []).some((l) => remainingFor(l.id) > 0))
// The list-price subtotal = charged subtotal + the group saving that was folded into the unit prices.
const listSubtotal = computed(() => {
  const o = order.value
  return o ? (o.subtotal || 0) + (o.groupDiscountTotal || 0) : 0
})

// Money with the order's currency code, e.g. "USD 42.00".
function money (value) {
  return `${order.value?.currencyCode || ''} ${formatMoney(value)}`.trim()
}

function shippedFor (lineId) {
  return shipments.value.reduce((sum, s) => sum + s.lines.filter((x) => x.orderLineItemId === lineId).reduce((n, x) => n + x.quantity, 0), 0)
}
function remainingFor (lineId) {
  const line = (order.value?.lines || []).find((l) => l.id === lineId)
  return line && !line.isRefunded ? line.quantity - shippedFor(lineId) : 0
}

function transitionIcon (t) {
  return { Processing: 'o_settings', Shipped: 'o_local_shipping', Delivered: 'o_check_circle', Cancelled: 'o_cancel' }[t] || 'o_arrow_forward'
}

async function load () {
  loading.value = true
  try {
    const [o, h, s, p] = await Promise.all([
      orderApi.get(route.params.id),
      orderApi.history(route.params.id).catch(() => []),
      orderApi.shipments(route.params.id).catch(() => []),
      orderApi.payments(route.params.id).catch(() => [])
    ])
    order.value = o
    history.value = Array.isArray(h) ? h : []
    shipments.value = Array.isArray(s) ? s : []
    payments.value = Array.isArray(p) ? p : []
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    order.value = null
  } finally {
    loading.value = false
  }
  loadReturns()
}

/* ---- Returns (RMA) for this order ---- */
const returns = ref([])
const returnDialog = reactive({
  open: false, loading: false, data: null, lines: [], reasons: [],
  resolution: 'Refund', method: 'SelfShip', comment: '', overrideReason: '', approve: false
})

async function loadReturns () {
  try {
    const page = await rmaApi.list({ orderId: route.params.id, pageSize: 50 })
    returns.value = page?.items || []
  } catch { returns.value = [] }
}

async function openReturnDialog () {
  Object.assign(returnDialog, { open: true, loading: true, data: null, lines: [], resolution: 'Refund', method: 'SelfShip', comment: '', overrideReason: '', approve: false })
  try {
    const [data, reasons] = await Promise.all([rmaApi.returnable(route.params.id), rmaApi.reasons()])
    returnDialog.data = data
    returnDialog.reasons = reasons.filter((r) => r.isActive).map((r) => ({ label: r.name, value: r.id }))
    returnDialog.lines = data.lines.map((l) => ({ ...l, quantity: 0, reasonId: returnDialog.reasons[0]?.value || null }))
  } catch (err) {
    notify.error(getApiErrorMessage(err))
    returnDialog.open = false
  } finally {
    returnDialog.loading = false
  }
}

async function createReturn () {
  busy.value = true
  try {
    const rma = await rmaApi.create({
      orderId: route.params.id,
      lines: returnDialog.lines.filter((l) => l.quantity > 0).map((l) => ({ orderLineItemId: l.orderLineItemId, quantity: l.quantity, reasonId: l.reasonId })),
      requestedResolution: returnDialog.resolution,
      returnMethod: returnDialog.method,
      comment: returnDialog.comment || null,
      approve: returnDialog.approve,
      overrideReason: returnDialog.overrideReason || null
    })
    returnDialog.open = false
    notify.success(`Return ${rma.rmaNumber} created`)
    router.push({ name: 'admin-rma-detail', params: { id: rma.id } })
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy.value = false
  }
}

function onTransition (t) {
  if (t === 'Shipped') {
    // Same flow as "Create shipment" (a shipment record of the remaining items, payment capture, shipping email);
    // the bare carrier + tracking dialog is only left for an order with nothing left to ship.
    if (canShipMore.value) { openShipmentDialog(true); return }
    trackingDialog.carrier = defaultShipmentCarrier(order.value, carrierOptions.value)
    trackingDialog.trackingNumber = ''
    trackingDialog.open = true
    return
  }
  if (t === 'Cancelled') {
    $q.dialog({ title: 'Cancel order', message: 'Cancel this order? An Authorize.Net payment is voided if it has not settled yet, or refunded in full if it has.', cancel: true, ok: { label: 'Cancel order', color: 'negative' } })
      .onOk(() => advance(t))
    return
  }
  advance(t)
}

async function advance (toStatus, extra = {}) {
  busy.value = true
  try {
    await orderApi.advance(route.params.id, { toStatus, ...extra })
    notify.success(`Order marked ${toStatus}`)
    trackingDialog.open = false
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy.value = false
  }
}

function confirmShip () {
  if (!trackingDialog.carrier || !trackingDialog.trackingNumber) { notify.warning('Carrier and tracking number are required'); return }
  advance('Shipped', { carrier: trackingDialog.carrier, trackingNumber: trackingDialog.trackingNumber })
}

function openShipmentDialog (markShipped = false) {
  shipmentDialog.markShipped = markShipped === true
  shipmentDialog.lines = (order.value.lines || [])
    .map((l) => ({ orderLineItemId: l.id, productName: l.productName, remaining: remainingFor(l.id), quantity: remainingFor(l.id) }))
    .filter((r) => r.remaining > 0)
  shipmentDialog.carrier = defaultShipmentCarrier(order.value, carrierOptions.value)
  shipmentDialog.trackingNumber = ''
  shipmentDialog.serviceName = ''
  shipmentDialog.open = true
}

async function confirmShipment () {
  const lines = shipmentDialog.lines.filter((r) => r.quantity > 0).map((r) => ({ orderLineItemId: r.orderLineItemId, quantity: r.quantity }))
  if (!lines.length) { notify.warning('Select at least one item to ship'); return }
  if (!shipmentDialog.carrier) { notify.warning('Carrier is required'); return }
  busy.value = true
  try {
    await orderApi.createShipment(route.params.id, {
      lines, carrier: shipmentDialog.carrier, trackingNumber: shipmentDialog.trackingNumber || null, serviceName: shipmentDialog.serviceName || null
    })
    notify.success('Shipment created')
    shipmentDialog.open = false
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    busy.value = false
  }
}

async function generateLabel (s) {
  labelBusy[s.id] = true
  try {
    await orderApi.generateLabel(s.id)
    notify.success('Label generated')
    await load()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    labelBusy[s.id] = false
  }
}

function openRefundDialog () {
  refundDialog.mode = 'full'
  refundDialog.lineIds = []
  refundDialog.reason = ''
  refundDialog.manual = false
  refundDialog.error = ''
  refundDialog.open = true
}

async function confirmRefund () {
  const payload = { reason: refundDialog.reason || null, manual: refundDialog.manual }
  refundDialog.error = ''
  // 'partial' → send the chosen line ids; the backend refunds their value and restocks those lines.
  // 'full' → send neither → the backend refunds the full remaining balance and restocks every line.
  if (refundDialog.mode === 'partial') payload.orderLineItemIds = refundDialog.lineIds
  busy.value = true
  try {
    const payment = await orderApi.refund(route.params.id, payload)
    // Offline methods have no gateway: the money itself is handed back by staff.
    const offline = ['CashOnDelivery', 'BankTransfer', 'PurchaseOrder'].includes(payment?.method)
    if (payload.manual) notify.success('Manual refund recorded')
    else if (offline) notify.success(`Refund recorded. You must return the money to the customer manually (${paymentMethodLabel(payment.method)}).`)
    else notify.success('Refund processed')
    refundDialog.open = false
    await load()
  } catch (err) {
    // Stays in the dialog: the message tells staff how much to refund by hand at the gateway.
    refundDialog.error = getApiErrorMessage(err)
    notify.error(refundDialog.error)
    // A failed gateway refund is recorded on the payment's history: reload so it shows.
    await load()
  } finally {
    busy.value = false
  }
}

function downloadInvoice () { orderApi.invoice(route.params.id, order.value?.orderNumber).catch((e) => notify.error(getApiErrorMessage(e))) }
function downloadPackingSlip () { orderApi.packingSlip(route.params.id).catch((e) => notify.error(getApiErrorMessage(e))) }

onMounted(() => { load(); loadCarrierOptions() })
</script>