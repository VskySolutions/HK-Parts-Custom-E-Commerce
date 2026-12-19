<template>
  <q-page class="q-pa-md storefront-container">
    <div class="text-h5 text-weight-bold q-mb-md">Checkout</div>

    <q-inner-loading :showing="loading && !cart" color="primary" />

    <!-- Inquiry submitted (REQ-INQ-001) — no payment was taken, so no totals/transaction block -->
    <q-card v-if="inquiryResult" flat bordered class="q-mx-auto confirm-card">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_mark_email_read" color="positive" size="72px" />
        <div class="text-h5 text-weight-bold q-mt-md">Thanks — we've got your request!</div>
        <div class="text-body1 text-grey-8 q-mt-sm">
          Your reference is
          <span class="text-weight-bold text-dark">{{ inquiryResult.referenceNumber }}</span>.
        </div>
        <div class="text-body2 text-grey-8 q-mt-md">
          No payment has been taken. Our team will review your request and get back to you
          <template v-if="preferredContact === 'Phone'">by phone</template>
          <template v-else-if="preferredContact === 'WhatsApp'">on WhatsApp</template>
          <template v-else>by email</template>.
        </div>
        <div class="text-caption text-grey-6 q-mt-lg">
          A confirmation of your request is on its way to {{ email }}.
        </div>
        <div class="row justify-center q-gutter-sm q-mt-lg">
          <q-btn unelevated color="primary" no-caps label="Continue browsing" :to="{ name: 'shop-home' }" />
        </div>
      </q-card-section>
    </q-card>

    <!-- Order confirmation (AC-CHK-003.8) -->
    <q-card v-else-if="orderResult && orderResult.success" flat bordered class="q-mx-auto confirm-card">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_check_circle" color="positive" size="72px" />
        <div class="text-h5 text-weight-bold q-mt-md">Thank you for your order!</div>
        <div class="text-body1 text-grey-8 q-mt-sm">
          Your order <span class="text-weight-bold text-dark">{{ orderResult.orderNumber }}</span> has been placed.
        </div>
        <div class="row justify-center q-gutter-xl q-mt-lg">
          <div>
            <div class="text-caption text-grey-6">Order total</div>
            <div class="text-subtitle1 text-weight-bold">{{ format(orderResult.total) }}</div>
          </div>
          <div>
            <div class="text-caption text-grey-6">Payment</div>
            <div class="text-subtitle1 text-weight-bold">{{ orderResult.paymentStatus === 'HeldForReview' ? 'Under review' : orderResult.paymentStatus }}</div>
          </div>
        </div>
        <div v-if="orderResult.paymentStatus === 'HeldForReview'" class="text-body2 text-grey-8 q-mt-md">
          Your payment is being reviewed. We will email you once it is confirmed. No further action is needed.
        </div>
        <div v-if="orderResult.transactionId" class="q-mt-lg">
          <div class="text-caption text-grey-6">Transaction ID</div>
          <div class="text-body2 text-weight-medium sf-txn-id">{{ orderResult.transactionId }}</div>
        </div>
        <div class="text-caption text-grey-6 q-mt-lg">
          A confirmation email with your order details is on its way<template v-if="email"> to <strong>{{ email }}</strong></template>.
        </div>

        <!-- Guest checkout U-53 / U-60: a guest can open the order without signing in, and save an account. -->
        <template v-if="orderResult.guestOrderToken">
          <div class="row justify-center q-mt-md">
            <q-btn
              flat
              no-caps
              color="primary"
              icon="o_receipt_long"
              label="View your order"
              :to="{ name: 'shop-guest-order', query: { token: orderResult.guestOrderToken } }"
            />
          </div>
          <div class="q-mx-auto q-mt-md text-left" style="max-width: 420px">
            <GuestCreateAccountCard
              :token="orderResult.guestOrderToken"
              :email="email"
              :account-exists="emailHasAccount"
            />
          </div>
        </template>

        <!-- Backordered items ship separately (WO-86 confirmation notice) -->
        <q-banner
          v-if="orderHadBackorder"
          dense
          class="sf-backorder-banner rounded-borders q-mt-lg text-left"
        >
          <template #avatar><q-icon name="o_schedule" color="orange-9" /></template>
          Some items in your order are backordered and will ship separately as soon as they're back in stock.
        </q-banner>

        <div class="row justify-center q-gutter-sm q-mt-lg">
          <q-btn
            unelevated
            color="primary"
            no-caps
            label="Continue shopping"
            :to="{ name: 'shop-home' }"
          />
          <q-btn
            v-if="isAuthed"
            outline
            color="primary"
            no-caps
            icon="o_receipt_long"
            label="My orders"
            :to="{ name: 'shop-account-orders' }"
          />
        </div>
      </q-card-section>
    </q-card>

    <!-- Verifying a redirect payment on return from the gateway -->
    <q-card v-else-if="confirming" flat bordered class="q-mx-auto confirm-card">
      <q-card-section class="text-center q-pa-xl">
        <q-spinner color="primary" size="48px" />
        <div class="text-subtitle1 text-weight-medium q-mt-md">Confirming your payment…</div>
        <div class="text-caption text-grey-6 q-mt-sm">Please wait, this only takes a moment.</div>
      </q-card-section>
    </q-card>

    <!-- Payment cancelled / not completed — offer a retry (AC-PAY-001.3) -->
    <q-card v-else-if="retryState" flat bordered class="q-mx-auto confirm-card">
      <q-card-section class="text-center q-pa-xl">
        <q-icon name="o_error_outline" color="warning" size="64px" />
        <div class="text-h6 text-weight-bold q-mt-md">Payment not completed</div>
        <div class="text-body2 text-grey-8 q-mt-sm">{{ retryState.message }}</div>
        <div class="text-caption text-grey-6 q-mt-sm">Your cart is saved — you can try again.</div>
        <div class="row justify-center q-gutter-sm q-mt-lg">
          <q-btn
            unelevated
            color="primary"
            no-caps
            icon="o_refresh"
            label="Retry payment"
            :loading="retrying"
            @click="retryPayment"
          />
          <q-btn flat color="primary" no-caps label="Change payment method" @click="retryState = null" />
        </div>
      </q-card-section>
    </q-card>

    <!-- Empty cart -->
    <q-banner
      v-else-if="cart && !items.length"
      class="bg-grey-2 rounded-borders q-my-md"
    >
      Your cart is empty — there is nothing to check out.
      <template #action>
        <q-btn flat no-caps color="primary" label="Continue shopping" :to="{ name: 'shop-home' }" />
      </template>
    </q-banner>

    <!-- Checkout method (guest checkout U-01): signed-out shoppers sign in, check out as a guest, or create an
         account before the checkout steps. Inquiries skip it: a quote request is always open to guests. -->
    <CheckoutMethodPanel
      v-else-if="items.length && showMethodStep"
      :guest-allowed="guestAllowedNow"
      :guest-blocked-reason="guestBlockedReasonNow"
      :register-to="registerTo"
      @guest="chooseGuestCheckout"
      @signed-in="onSignedInAtCheckout"
    />

    <!-- Checkout form -->
    <div v-else-if="items.length" class="row q-col-gutter-lg">
      <!-- Left: address, shipping, payment -->
      <div class="col-12 col-md-7">
        <!-- Step-by-step progress: one panel at a time; finished steps can be reopened. -->
        <div v-if="!isInquiry" class="sf-wizard row items-center no-wrap q-mb-md">
          <template v-for="(s, i) in wizardSteps" :key="s.key">
            <q-icon v-if="i > 0" name="o_chevron_right" size="18px" color="grey-5" class="q-mx-xs" />
            <q-btn
              flat
              dense
              no-caps
              :disable="!canReachStep(i) || placing"
              :color="s.key === wizardStep ? 'primary' : 'grey-8'"
              :class="{ 'text-weight-bold': s.key === wizardStep }"
              class="sf-wizard__step"
              @click="goToStep(s.key)"
            >
              <span class="sf-step q-mr-xs" :class="{ 'sf-step--done': i < wizardIndex }">
                <q-icon v-if="i < wizardIndex" name="o_check" size="14px" />
                <template v-else>{{ i + 1 }}</template>
              </span>
              {{ s.label }}
            </q-btn>
          </template>
        </div>

        <q-form v-show="isInquiry || wizardStep === 'contact'" ref="formRef" greedy>
          <!-- Contact + delivery address -->
          <q-card ref="contactCardRef" flat bordered class="q-mb-lg">
            <q-card-section>
              <div class="text-subtitle1 text-weight-bold q-mb-md row items-center no-wrap">
                <span v-if="steps.contact" class="sf-step" :class="{ 'sf-step--done': stepDone.contact }">
                  <q-icon v-if="stepDone.contact" name="o_check" size="14px" />
                  <template v-else>{{ steps.contact }}</template>
                </span>
                {{ contactSectionTitle }}
              </div>

              <!-- Guest checkout U-01 / U-05 / U-07: how a signed-out shopper checks out. Signing in or joining keeps
                   the cart and the details typed so far (they are saved in the browser and restored on return). -->
              <div v-if="!isAuthed && !isInquiry" class="sf-guest-method rounded-borders q-pa-sm q-mb-md" role="region" aria-label="Checkout method">
                <div v-if="guestAllowedNow" class="row items-center q-gutter-sm">
                  <q-icon name="o_person_outline" size="22px" color="primary" />
                  <div class="col text-body2">
                    <span class="text-weight-medium">Checking out as a guest.</span>
                    No account needed. Have one? Sign in to use your saved details.
                  </div>
                  <q-btn flat dense no-caps color="primary" label="Sign in" @click="changeCheckoutMethod" />
                  <q-btn flat dense no-caps color="primary" label="Create an account" :to="registerTo" />
                </div>
                <div v-else class="row items-center q-gutter-sm">
                  <q-icon name="o_lock" size="22px" color="amber-9" />
                  <div class="col text-body2" role="status">{{ guestBlockedReasonNow }}</div>
                  <q-btn unelevated dense no-caps color="primary" label="Sign in" @click="changeCheckoutMethod" />
                  <q-btn flat dense no-caps color="primary" label="Create an account" :to="registerTo" />
                </div>
              </div>

              <!-- Deliver vs collect — only offered when a store actually opts in to pickup -->
              <q-btn-toggle
                v-if="pickupOffered"
                v-model="fulfilment"
                class="q-mb-md sf-fulfilment-toggle"
                no-caps
                unelevated
                spread
                toggle-color="primary"
                color="grey-2"
                text-color="grey-8"
                :options="fulfilmentOptions"
              />

              <!-- Pickup: choose the store to collect from; the info icon carries its address -->
              <div v-if="isPickup" class="column q-gutter-sm q-mb-md">
                <q-item
                  v-for="s in pickupStores"
                  :key="s.id"
                  tag="label"
                  clickable
                  class="sf-address-option rounded-borders"
                  :class="{ 'sf-address-option--active': pickupStoreId === s.id }"
                >
                  <q-item-section avatar>
                    <q-radio v-model="pickupStoreId" :val="s.id" color="primary" />
                  </q-item-section>
                  <q-item-section>
                    <q-item-label class="text-weight-medium row items-center no-wrap">
                      {{ s.name }}
                      <q-icon name="o_info" size="18px" color="primary" class="q-ml-xs cursor-pointer">
                        <q-tooltip anchor="top middle" self="bottom middle" class="sf-store-tooltip text-body2">
                          <div class="text-weight-medium">{{ s.name }}</div>
                          <div>{{ formatAddr(s) || 'Address not available' }}</div>
                          <div v-if="s.hours">Hours: {{ s.hours }}</div>
                        </q-tooltip>
                      </q-icon>
                    </q-item-label>
                    <q-item-label caption>{{ formatAddr(s) }}</q-item-label>
                    <q-item-label v-if="s.hours" caption>Hours: {{ s.hours }}</q-item-label>
                  </q-item-section>
                </q-item>
              </div>

              <!-- Mixed FFL + non-FFL cart: the firearms go to the dealer chosen later, everything else ships to
                   the buyer, so a personal shipping address is still required here. -->
              <q-banner v-if="fflMixed" dense class="bg-blue-1 text-blue-9 rounded-borders q-mb-md">
                <template #avatar><q-icon name="o_home" color="blue-9" /></template>
                <!-- Layout → Blocks "non-ffl-shipping-text" (PHP checkout); built-in text when the block is absent. -->
                <CmsBlock alias="non-ffl-shipping-text">
                  Non-FFL items from your order may be shipped directly to your home. Please provide your personal
                  shipping address to directly receive any items that do not require transfer through a licensed dealer.
                </CmsBlock>
              </q-banner>
              <div
                v-if="fflMixed && isAuthed && savedAddresses.length"
                class="text-body2 text-weight-medium q-mb-sm"
              >
                Select a shipping address from your address book or enter a new address:
              </div>

              <!-- Signed-in: pick a saved address or add a new one (delivery only) -->
              <div v-if="!isPickup && !fflOnly && isAuthed && savedAddresses.length" class="column q-gutter-sm q-mb-md">
                <q-item
                  v-for="a in savedAddresses"
                  :key="a.id"
                  tag="label"
                  clickable
                  class="sf-address-option rounded-borders"
                  :class="{ 'sf-address-option--active': selectedAddressId === a.id }"
                >
                  <q-item-section avatar top>
                    <q-radio :model-value="selectedAddressId" :val="a.id" @update:model-value="selectSaved(a)" />
                  </q-item-section>
                  <q-item-section>
                    <q-item-label class="text-weight-medium">
                      {{ a.firstName }} {{ a.lastName }}
                      <q-badge v-if="a.isDefault" color="primary" label="Default" class="q-ml-xs" />
                    </q-item-label>
                    <q-item-label caption>{{ formatAddr(a) }}</q-item-label>
                    <q-item-label v-if="a.phoneNumber" caption>{{ a.phoneNumber }}</q-item-label>
                  </q-item-section>
                  <q-item-section side top>
                    <q-btn
                      v-if="!a.isDefault"
                      flat
                      dense
                      no-caps
                      size="sm"
                      color="primary"
                      icon="o_push_pin"
                      label="Set as default"
                      :loading="settingDefaultId === a.id"
                      @click.stop.prevent="setSavedAddressDefault(a)"
                    />
                  </q-item-section>
                </q-item>

                <q-item
                  tag="label"
                  clickable
                  class="sf-address-option rounded-borders"
                  :class="{ 'sf-address-option--active': selectedAddressId === 'new' }"
                >
                  <q-item-section avatar>
                    <q-radio :model-value="selectedAddressId" val="new" @update:model-value="selectNew()" />
                  </q-item-section>
                  <q-item-section>
                    <q-item-label class="text-primary text-weight-medium">
                      <q-icon name="o_add" size="18px" class="q-mr-xs" />Use a new address
                    </q-item-label>
                  </q-item-section>
                </q-item>
              </div>

              <!-- A saved address that lacks a required detail (e.g. no phone): the form is hidden, so offer to
                   complete it here rather than leaving "calculate shipping" mysteriously unavailable. -->
              <q-banner
                v-if="!isPickup && isAuthed && !showContactForm && missingFields.length"
                dense
                class="bg-orange-1 text-orange-10 rounded-borders q-mb-sm"
              >
                <template #avatar><q-icon name="o_warning" color="orange-10" /></template>
                This address is missing {{ joinList(missingFields) }}.
                <template #action>
                  <q-btn flat dense no-caps color="primary" label="Complete address" @click="editSelectedAddress" />
                </template>
              </q-banner>

              <!-- Contact recap when a saved address is in use -->
              <div v-if="!isPickup && isAuthed && !showContactForm" class="text-caption text-grey-7 q-mb-sm">
                Order updates go to <strong>{{ profileEmail }}</strong>
              </div>

              <!-- FFL-only cart: everything ships to the FFL dealer chosen below, so no delivery address is asked
                   for here — the dealer's premise address becomes the ship-to. -->
              <q-banner v-if="fflOnly" dense class="bg-blue-1 text-blue-9 rounded-borders q-mb-md">
                <template #avatar><q-icon name="o_storefront" color="blue-9" /></template>
                Your order ships to the FFL dealer you choose below, so no delivery address is needed.
              </q-banner>

              <!-- Manual entry: guest, no saved addresses, "new address" chosen — or any pickup / FFL-only order -->
              <template v-if="showContactForm">
                <div class="row q-col-gutter-x-md q-mb-sm">
                  <div class="col-12 col-sm-6">
                    <AppTextField
                      label="Email"
                      type="email"
                      required
                      :model-value="email"
                      :v="emailV"
                      placeholder="you@example.com"
                      @update:model-value="email = $event"
                      @blur="checkGuestEmail"
                    />
                  </div>
                  <div class="col-12 col-sm-6">
                    <AppPhoneInput
                      label="Phone"
                      required
                      :model-value="addr.phoneNumber"
                      :default-country="addr.countryCode || 'US'"
                      @update:model-value="addr.phoneNumber = $event"
                    />
                  </div>
                </div>
                <!-- Guest checkout U-11: the domain can't receive mail (no MX / address); placement is refused until fixed. -->
                <div v-if="!isAuthed && emailUndeliverable" class="text-negative text-body2 q-mb-sm" role="alert">
                  <q-icon name="o_error_outline" size="18px" class="q-mr-xs" />
                  This email address can't receive mail. Please check it so we can send your receipt.
                </div>
                <!-- Guest checkout U-13 (PHP parity): an email that already has an account can't order as a guest;
                     the buyer signs in or uses another email. Inquiries are still accepted from it. -->
                <div v-if="!isAuthed && emailHasAccount && !isInquiry" class="text-negative text-body2 q-mb-sm" role="alert">
                  <q-icon name="o_error_outline" size="18px" class="q-mr-xs" />
                  An account with this email address already exists. Please <router-link :to="loginTo">log in</router-link> to continue, or use a different email address.
                </div>
                <div v-else-if="!isAuthed && emailHasAccount" class="text-body2 text-grey-8 q-mb-sm" role="status" aria-live="polite">
                  <q-icon name="o_info" color="primary" size="18px" class="q-mr-xs" />
                  You have an account. <router-link :to="loginTo">Sign in</router-link> to use your saved details.
                </div>
                <!-- Guest checkout U-14: unchecked by default. -->
                <q-checkbox
                  v-if="!isAuthed && !isInquiry"
                  v-model="marketingOptIn"
                  dense
                  class="q-mb-sm"
                  label="Email me news and offers"
                />
                <!-- Pickup and contact-only inquiries need just who is asking; delivery takes the names
                     from the address form. -->
                <div v-if="isPickup || contactOnly || fflOnly" class="row q-col-gutter-x-md">
                  <div class="col-12 col-sm-6">
                    <AppTextField
                      label="First name"
                      required
                      lazy-rules
                      :rules="[(v) => !!(v || '').trim() || 'First name is required']"
                      :model-value="addr.firstName"
                      @update:model-value="addr.firstName = $event"
                    />
                  </div>
                  <div class="col-12 col-sm-6">
                    <AppTextField
                      label="Last name"
                      required
                      lazy-rules
                      :rules="[(v) => !!(v || '').trim() || 'Last name is required']"
                      :model-value="addr.lastName"
                      @update:model-value="addr.lastName = $event"
                    />
                  </div>
                </div>
                <AppAddressForm
                  v-else
                  v-model="addr"
                  :required="!isInquiry"
                  :show-company="false"
                  :show-phone="false"
                  :disallowed-countries="shippingDisallowed"
                />
                <q-toggle
                  v-if="!isPickup && !contactOnly && !fflOnly && isAuthed"
                  v-model="saveNewAddress"
                  label="Save this address to my account"
                  dense
                  class="q-mt-sm"
                />
              </template>

              <div v-if="!isInquiry" class="q-mt-md">
                <q-btn
                  unelevated
                  color="primary"
                  no-caps
                  :label="contactContinueLabel"
                  :icon="isPickup ? 'o_storefront' : 'o_local_shipping'"
                  :icon-right="'o_arrow_forward'"
                  :loading="quoting || verifyingAddress"
                  :disable="quoting || verifyingAddress || !items.length"
                  @click="onContactContinue"
                />
                <!-- Shown after a click with incomplete details: the fields are also flagged inline. -->
                <div v-if="quoteAttempted && quoteMissingText" class="text-caption text-negative q-mt-sm row items-start no-wrap">
                  <q-icon name="o_error_outline" size="16px" class="q-mr-xs" style="margin-top: 1px" />
                  <span>{{ quoteMissingText }}</span>
                </div>
                <!-- Address verification refused the delivery address (invalid / P.O. box / provider down + block). -->
                <q-banner v-if="addressError" dense class="bg-red-1 text-red-9 rounded-borders q-mt-md">
                  <template #avatar><q-icon name="o_wrong_location" color="red-9" /></template>
                  <div>{{ addressError.message }}</div>
                  <ul v-if="addressError.messages?.length" class="q-my-xs q-pl-md text-caption">
                    <li v-for="(m, i) in addressError.messages" :key="i">{{ m }}</li>
                  </ul>
                </q-banner>
              </div>
            </q-card-section>
          </q-card>
        </q-form>

        <!-- Billing address: shown for every order (delivery, pickup, FFL, gift certificate, zero total). Delivery
             orders default to "same as delivery address"; pickup and FFL-only orders have no buyer ship-to, so the
             billing address is entered here. Its own form, so "calculate shipping" doesn't flag it early. -->
        <q-form v-if="!isInquiry" v-show="wizardStep === 'billing'" ref="billingFormRef" greedy>
          <q-card ref="billingCardRef" flat bordered class="q-mb-lg">
            <q-card-section>
              <div class="text-subtitle1 text-weight-bold q-mb-md row items-center no-wrap">
                <span v-if="steps.billing" class="sf-step" :class="{ 'sf-step--done': stepDone.billing }">
                  <q-icon v-if="stepDone.billing" name="o_check" size="14px" />
                  <template v-else>{{ steps.billing }}</template>
                </span>
                Billing address
              </div>

              <q-checkbox
                v-if="billingCanMatchShipping"
                v-model="billingSameAsShipping"
                dense
                label="Same as delivery address"
                class="q-mb-sm"
              />

              <template v-if="billingUsesShipping">
                <div v-if="shippingAddressText" class="sf-billing-recap rounded-borders text-body2">
                  <div class="text-weight-medium">{{ shippingNameText }}</div>
                  <div>{{ shippingAddressText }}</div>
                  <div v-if="addr.phoneNumber" class="text-grey-7">{{ addr.phoneNumber }}</div>
                </div>
                <div v-else class="text-caption text-grey-7">
                  Your billing address will be the delivery address you enter above.
                </div>
              </template>

              <template v-else>
                <div v-if="isPickup" class="text-caption text-grey-7 q-mb-sm">
                  Enter the address your payment method is billed to.
                </div>
                <div v-else-if="fflVisible" class="text-caption text-grey-7 q-mb-sm">
                  Orders with FFL items must be billed to a United States address.
                </div>
                <q-select
                  v-if="isAuthed && savedBillingOptions.length"
                  :model-value="billingSavedId"
                  outlined
                  dense
                  emit-value
                  map-options
                  clearable
                  label="Use a saved address"
                  :options="savedBillingOptions"
                  class="q-mb-md"
                  @update:model-value="applySavedBilling"
                />
                <AppAddressForm
                  v-model="billing"
                  required
                  :show-company="false"
                  :show-phone="false"
                  :disallowed-countries="billingDisallowed"
                />
              </template>

              <div v-if="billingAttempted && billingMissing.length" class="text-caption text-negative q-mt-sm row items-start no-wrap">
                <q-icon name="o_error_outline" size="16px" class="q-mr-xs" style="margin-top: 1px" />
                <span>Please add your billing {{ joinList(billingMissing) }}.</span>
              </div>
            </q-card-section>
          </q-card>
        </q-form>

        <!-- What the buyer actually wants (REQ-INQ-001). This card is the inquiry: it replaces the
             shipping + payment steps, and it is what the sales team reads first. -->
        <q-card v-if="isInquiry" flat bordered class="q-mb-lg">
          <q-card-section>
            <div class="text-subtitle1 text-weight-bold q-mb-md">Your requirement</div>

            <div class="row q-col-gutter-x-md q-mb-sm">
              <div class="col-12 col-sm-6">
                <AppTextField
                  :model-value="companyName"
                  placeholder="Company or organisation (optional)"
                  @update:model-value="companyName = $event"
                />
              </div>
              <div class="col-12 col-sm-6">
                <q-select
                  v-model="preferredContact"
                  outlined
                  dense
                  emit-value
                  map-options
                  label="Preferred contact"
                  :options="contactPreferenceOptions"
                  class="q-mb-md"
                />
              </div>
            </div>

            <q-input
              v-model="requiredBy"
              outlined
              dense
              type="date"
              label="Needed by (optional)"
              class="q-mb-md"
            />

            <q-input
              v-model="inquiryMessage"
              outlined
              type="textarea"
              autogrow
              counter
              maxlength="4000"
              label="Tell us what you need"
              placeholder="Quantities, specifications, delivery timelines, or anything else we should know."
              :input-style="{ minHeight: '110px' }"
            />
          </q-card-section>
        </q-card>

        <!-- FFL Shipping Information: firearms ship to a licensed dealer chosen here (FFL-21). Shown whenever the
             cart holds FFL items, before or after a quote, so the dealer can be picked first. -->
        <FflDealerPanel
          v-if="!isInquiry && !isPickup"
          v-show="wizardStep === 'ffl'"
          ref="fflPanelRef"
          :session-id="sessionId"
          :billing-zip="billingZip"
          :disabled="placing"
          :required-error="fflRequiredError"
          :reload-key="fflReloadKey"
          :step="steps.ffl"
          :step-done="stepDone.ffl"
          @state="onFflState"
          @selected="onFflSelected"
        />

        <!-- Address hint before a quote is available -->
        <q-banner
          v-if="!isInquiry && !quote && !quoting && !quoteError && wizardStep === 'contact'"
          dense
          class="bg-blue-1 text-blue-9 rounded-borders q-mb-lg"
        >
          <template #avatar><q-icon name="o_info" color="blue-9" /></template>
          <template v-if="isPickup">
            Choose a store and confirm your contact details, then <strong>Calculate total</strong> to see live totals.
          </template>
          <template v-else-if="fflOnly">
            Confirm your contact details, then <strong>Save &amp; continue</strong>. You'll add your billing address and choose your FFL dealer next.
          </template>
          <template v-else>
            Complete your delivery address, then <strong>Save &amp; calculate shipping</strong> to see options and live totals.
          </template>
        </q-banner>

        <q-banner v-if="quoteError" dense class="bg-red-1 text-red-9 rounded-borders q-mb-lg">
          <template #avatar><q-icon name="o_error" color="red-9" /></template>
          {{ quoteError }}
        </q-banner>

        <!-- "We suggest: …" (address verification AV-13): the provider corrected the delivery address. -->
        <!-- FortisPay hosted pay form -->
        <q-dialog v-model="fortisOpen" persistent>
          <q-card style="width: 560px; max-width: 96vw">
            <q-card-section class="row items-center q-pb-none">
              <div class="text-h6">Card payment</div>
              <q-space />
              <q-btn flat round dense icon="o_close" aria-label="Close" :disable="confirming" @click="closeFortis" />
            </q-card-section>
            <q-card-section>
              <iframe v-if="fortisUrl" ref="fortisFrame" :src="fortisUrl" title="FortisPay" frameborder="0" style="width: 100%; height: 560px" />
            </q-card-section>
          </q-card>
        </q-dialog>

        <q-dialog v-model="suggestionOpen" persistent>
          <q-card style="width: 520px; max-width: 92vw">
            <q-card-section class="text-h6">Check your delivery address</q-card-section>
            <q-card-section class="q-pt-none">
              <div class="text-body2 q-mb-md">We found a standardised version of the address you entered.</div>
              <div class="row q-col-gutter-md">
                <div class="col-12 col-sm-6">
                  <div class="text-caption text-grey-7">You entered</div>
                  <div class="address-choice">{{ formatVerifiedAddress(enteredAddressForDialog) }}</div>
                </div>
                <div class="col-12 col-sm-6">
                  <div class="text-caption text-primary text-weight-medium">We suggest</div>
                  <div class="address-choice address-choice--suggested">{{ formatVerifiedAddress(addressSuggestion) }}</div>
                </div>
              </div>
              <ul v-if="addressSuggestionNotes.length" class="q-mt-sm q-mb-none q-pl-md text-caption text-grey-8">
                <li v-for="(m, i) in addressSuggestionNotes" :key="i">{{ m }}</li>
              </ul>
            </q-card-section>
            <q-card-actions align="right" class="q-px-md q-pb-md">
              <q-btn flat no-caps color="grey-8" label="Edit address" :disable="acceptingAddress" @click="suggestionOpen = false" />
              <q-btn outline no-caps color="primary" label="Keep mine" :loading="acceptingAddress === 'mine'" :disable="!!acceptingAddress" @click="acceptAddress(true)" />
              <q-btn unelevated no-caps color="primary" label="Use suggested" :loading="acceptingAddress === 'suggested'" :disable="!!acceptingAddress" @click="acceptAddress(false)" />
            </q-card-actions>
          </q-card>
        </q-dialog>

        <!-- Low-stock checkout lock (CK-20): an item is held for this buyer until the countdown ends. -->
        <q-banner v-if="lockSecondsLeft > 0" dense class="bg-amber-1 text-amber-10 rounded-borders q-mb-lg">
          <template #avatar><q-icon name="o_timer" color="amber-10" /></template>
          An item in your cart is low in stock and is reserved for you for <b>{{ lockCountdown }}</b>. Please complete your order before the time runs out.
        </q-banner>

        <!-- Not routable to any store -->
        <q-banner
          v-if="quote && !isRoutable && wizardStep === 'contact'"
          dense
          class="bg-orange-1 text-orange-9 rounded-borders q-mb-lg"
        >
          <template #avatar><q-icon name="o_local_shipping" color="orange-9" /></template>
          {{ quote.unroutableReason || "We're unable to deliver to this address right now. Please try a different address." }}
        </q-banner>

        <!-- Guest ordering not permitted — offer express account creation (AC-CHK-003.2 / AC-STR-001.5) -->
        <q-card
          v-if="quote && isRoutable && !guestOrderingAllowed && wizardStep === 'contact'"
          flat
          bordered
          class="q-mb-lg bg-amber-1"
        >
          <q-card-section>
            <div class="row items-center no-wrap q-mb-sm">
              <q-icon name="o_lock" color="amber-9" size="28px" class="q-mr-md" />
              <div class="col">
                <div class="text-subtitle2 text-weight-bold">One quick step to place your order</div>
                <div class="text-body2 text-grey-8">
                  {{ quote.guestBlockedReason || 'This store requires an account.' }}
                  We'll create one from the details above and email you a password —
                  sign in and your cart &amp; details will be right here to finish, no re-typing.
                </div>
              </div>
            </div>
            <div class="row items-center justify-end q-gutter-sm">
              <q-btn flat no-caps color="primary" label="I already have an account" :to="loginTo" />
              <q-btn
                unelevated
                color="primary"
                no-caps
                icon="o_person_add"
                label="Create account &amp; finish"
                :loading="registering"
                :disable="!canQuote || registering"
                @click="registerAndContinue"
              />
            </div>
          </q-card-section>
        </q-card>

        <!-- Last step: shipping method + payment (kept mounted while hidden so card fields keep their state). -->
        <div v-show="isInquiry || wizardStep === 'shipping'">
        <!-- Shipping method — never shown for an inquiry: nothing is being shipped or rated yet. -->
        <q-card v-if="canCollectDetails && !isInquiry" ref="shippingCardRef" flat bordered class="q-mb-lg">
          <q-card-section>
            <div class="text-subtitle1 text-weight-bold q-mb-sm row items-center no-wrap">
              <span v-if="steps.shipping" class="sf-step" :class="{ 'sf-step--done': stepDone.shipping }">
                <q-icon v-if="stepDone.shipping" name="o_check" size="14px" />
                <template v-else>{{ steps.shipping }}</template>
              </span>
              {{ isPickup ? 'Collection' : 'Shipping method' }}
            </div>
            <!-- Per-state notice from the checkout settings (SH-23), e.g. Washington. -->
            <q-banner v-if="quote && quote.stateNotice" dense class="bg-red-1 text-red-9 rounded-borders q-mb-sm">
              <template #avatar><q-icon name="o_warning" color="red-9" /></template>
              {{ quote.stateNotice }}
            </q-banner>
            <div v-if="shippingCarriers.length" class="row items-center q-gutter-xs q-mb-sm">
              <span class="text-caption text-grey-6">Rates from</span>
              <q-chip
                v-for="c in shippingCarriers"
                :key="c.carrier"
                dense
                square
                :icon="c.icon"
                :label="c.label"
                class="sf-partner-chip q-my-none"
              />
            </div>
            <q-inner-loading :showing="quoting" color="primary" />

            <!-- FFL shipment (FFL-70..76): the firearms ship to the selected dealer, rated to the dealer's address. -->
            <template v-if="fflQuote">
              <div class="text-body2 text-weight-bold q-mb-xs">
                <q-icon name="o_storefront" class="q-mr-xs" />FFL items: ship to your FFL dealer
              </div>
              <div v-if="fflQuote.dealer" class="text-caption text-grey-7 q-mb-xs">
                {{ fflQuote.dealer.name }}, {{ fflQuote.dealer.street }}, {{ fflQuote.dealer.city }}, {{ fflQuote.dealer.state }} {{ fflQuote.dealer.zip }}
              </div>
              <q-banner v-if="fflQuote.dealerRequired" dense class="bg-orange-1 text-orange-10 rounded-borders q-mb-sm">
                <template #avatar><q-icon name="o_info" color="orange-10" /></template>
                {{ fflQuote.dealerMessage || 'Please select an FFL dealer.' }}
                <template #action>
                  <q-btn flat dense no-caps color="primary" label="Choose a dealer" @click="scrollToFflPanel" />
                </template>
              </q-banner>
              <q-list v-else-if="fflQuote.shippingOptions.length" separator class="q-mb-sm">
                <q-item v-for="opt in fflQuote.shippingOptions" :key="'ffl-' + opt.methodId" tag="label" clickable>
                  <q-item-section avatar>
                    <q-radio
                      :model-value="selectedFflMethodId"
                      :val="opt.methodId"
                      color="primary"
                      @update:model-value="onFflShippingChange"
                    />
                  </q-item-section>
                  <q-item-section>
                    <q-item-label>
                      {{ opt.name }}
                      <q-badge v-if="opt.isRecommended" color="primary" class="q-ml-sm" label="Recommended" />
                    </q-item-label>
                    <q-item-label caption>
                      {{ opt.carrier }}
                      <span v-if="opt.estimatedDeliveryDays != null"> · {{ deliveryText(opt) }}</span>
                    </q-item-label>
                  </q-item-section>
                  <q-item-section side>
                    <span class="text-weight-medium text-dark">{{ format(opt.rate) }}</span>
                  </q-item-section>
                </q-item>
              </q-list>
              <div v-else class="text-body2 text-negative q-mb-sm">
                No delivery options are available to your selected FFL dealer. Please choose another dealer or contact us.
              </div>
              <ShippingAddOnFields
                v-if="fflQuote.addOns && fflQuote.shippingOptions.length"
                class="q-mt-sm q-mb-sm"
                :add-ons="fflQuote.addOns"
                :signature="fflRequireSignature"
                :insurance="fflInsure"
                :disable="quoting"
                @change="onFflAddOnChange"
              />
              <template v-if="fflQuote.hasNonFflItems">
                <q-separator class="q-my-sm" />
                <div class="text-body2 text-weight-bold q-mb-xs">
                  <q-icon name="o_home" class="q-mr-xs" />Non-FFL items: ship to your address
                </div>
              </template>
            </template>

            <q-list v-if="shippingOptions.length" separator>
              <q-item
                v-for="opt in primaryShippingOptions"
                :key="opt.methodId"
                tag="label"
                clickable
              >
                <q-item-section avatar>
                  <q-radio
                    :model-value="selectedShippingMethodId"
                    :val="opt.methodId"
                    color="primary"
                    @update:model-value="onShippingChange"
                  />
                </q-item-section>
                <q-item-section>
                  <q-item-label>
                    {{ opt.name }}
                    <q-badge v-if="opt.isRecommended" color="primary" class="q-ml-sm" label="Recommended" />
                  </q-item-label>
                  <q-item-label caption>
                    {{ opt.carrier }}
                    <span v-if="opt.estimatedDeliveryDays != null"> · {{ deliveryText(opt) }}</span>
                  </q-item-label>
                </q-item-section>
                <q-item-section side>
                  <span class="text-weight-medium text-dark">{{ format(opt.rate) }}</span>
                </q-item-section>
              </q-item>
            </q-list>

            <!-- Under automatic selection the recommendation is shown alone; the rest stay one click away
                 so the customer keeps the choice rather than being locked into the scored pick. -->
            <q-expansion-item
              v-if="otherShippingOptions.length"
              v-model="showOtherShipping"
              dense
              class="q-mt-sm"
              :label="`Other delivery options (${otherShippingOptions.length})`"
              header-class="text-primary text-body2"
            >
              <q-list separator>
                <q-item
                  v-for="opt in otherShippingOptions"
                  :key="opt.methodId"
                  tag="label"
                  clickable
                >
                  <q-item-section avatar>
                    <q-radio
                      :model-value="selectedShippingMethodId"
                      :val="opt.methodId"
                      color="primary"
                      @update:model-value="onShippingChange"
                    />
                  </q-item-section>
                  <q-item-section>
                    <q-item-label>{{ opt.name }}</q-item-label>
                    <q-item-label caption>
                      {{ opt.carrier }}
                      <span v-if="opt.estimatedDeliveryDays != null"> · {{ deliveryText(opt) }}</span>
                    </q-item-label>
                  </q-item-section>
                  <q-item-section side>
                    <span class="text-weight-medium text-dark">{{ format(opt.rate) }}</span>
                  </q-item-section>
                </q-item>
              </q-list>
            </q-expansion-item>

            <div v-else-if="shippingUnavailable" class="text-body2 text-negative row items-start no-wrap">
              <q-icon name="o_error_outline" size="20px" class="q-mr-sm q-mt-xs" />
              <span>
                No delivery options are available for this address. Try a different address<span v-if="pickupOffered">, pick up in store</span>,
                or contact us and we'll help.
              </span>
            </div>

            <!-- Shipping add-ons (SR-80/81): priced by the server on every quote and charged on top of the method. -->
            <div v-if="shippingAddOns && shippingOptions.length" class="q-mt-md">
              <q-separator class="q-mb-sm" />
              <ShippingAddOnFields
                class="q-mt-sm"
                :add-ons="shippingAddOns"
                :signature="requireSignature"
                :insurance="insureShipment"
                :disable="quoting"
                show-schedule
                @change="onAddOnChange"
              />
            </div>
          </q-card-section>
        </q-card>

        <!-- Pay with Gift Certificate: the certificate covers the whole order, so no payment method is needed. -->
        <q-card v-if="canCollectDetails && !isInquiry && payWithGiftCertificate" flat bordered class="q-mb-lg">
          <q-card-section class="row items-center no-wrap q-gutter-md">
            <q-icon name="o_redeem" size="40px" color="positive" />
            <div>
              <div class="text-subtitle1 text-weight-bold">Pay with Gift Certificate</div>
              <div class="text-body2">
                Your gift certificate <b style="font-family: monospace">{{ quote.giftCertificateCode }}</b> covers the full
                {{ format(giftCertificateApplied) }}. Nothing else to pay. Confirm below to place your order.
              </div>
              <div class="text-caption text-grey-7">Remaining certificate balance after this order: {{ format((quote.giftCertificateBalance || 0) - giftCertificateApplied) }}</div>
            </div>
          </q-card-section>
        </q-card>

        <!-- No payment required (PY-40): the total is 0.00, e.g. a 100 % coupon. -->
        <q-card v-if="canCollectDetails && !isInquiry && noPaymentRequired" flat bordered class="q-mb-lg">
          <q-card-section class="row items-center no-wrap q-gutter-md">
            <q-icon name="o_check_circle" size="40px" color="positive" />
            <div>
              <div class="text-subtitle1 text-weight-bold">No payment required</div>
              <div class="text-body2">Your order total is {{ format(0) }}. Confirm below to place your order.</div>
            </div>
          </q-card-section>
        </q-card>

        <!-- Payment method (AC-PAY-001.4/5) — absent for an inquiry; no money changes hands. -->
        <q-card v-if="canCollectDetails && !isInquiry && !payWithGiftCertificate && !noPaymentRequired" ref="paymentCardRef" flat bordered class="q-mb-lg">
          <q-card-section>
            <div class="text-subtitle1 text-weight-bold q-mb-sm row items-center no-wrap">
              <span v-if="steps.payment" class="sf-step" :class="{ 'sf-step--done': stepDone.payment }">
                <q-icon v-if="stepDone.payment" name="o_check" size="14px" />
                <template v-else>{{ steps.payment }}</template>
              </span>
              Payment method
            </div>

            <div v-if="paymentMethods.length" class="column q-gutter-sm">
              <q-item
                v-for="m in paymentMethods"
                :key="m.value"
                tag="label"
                clickable
                class="sf-payment-option rounded-borders"
                :class="{ 'sf-payment-option--active': paymentMethod === m.value }"
              >
                <q-item-section avatar>
                  <q-avatar square rounded size="42px" class="sf-payment-icon">
                    <q-icon :name="m.icon" size="24px" />
                  </q-avatar>
                </q-item-section>
                <q-item-section>
                  <q-item-label class="text-weight-medium">
                    {{ m.label }}
                    <q-badge
                      v-if="m.isProduction === false"
                      color="warning"
                      text-color="dark"
                      label="Sandbox"
                      class="q-ml-xs"
                    />
                    <q-badge
                      v-else-if="m.isProduction === true"
                      color="positive"
                      label="Live"
                      class="q-ml-xs"
                    />
                    <q-badge
                      v-else
                      color="grey-5"
                      text-color="dark"
                      label="Manual"
                      class="q-ml-xs"
                    />
                  </q-item-label>
                  <q-item-label caption>{{ m.hint }}</q-item-label>
                  <q-item-label v-if="m.feePercent > 0" caption class="text-orange-8">
                    +{{ m.feePercent }}% transaction fee
                  </q-item-label>
                </q-item-section>
                <q-item-section side>
                  <q-radio :model-value="paymentMethod" :val="m.value" color="primary" @update:model-value="paymentMethod = m.value" />
                </q-item-section>
              </q-item>
            </div>

            <q-banner v-else dense class="bg-red-1 text-negative rounded-borders">
              <template #avatar><q-icon name="o_error_outline" color="negative" /></template>
              No payment methods are available for this order.
            </q-banner>

            <!-- Square on-site card entry: the Web Payments SDK renders a hosted field here and tokenizes the
                 card into a nonce on Place order (the store never sees the card number). Kept in the DOM via
                 v-show so switching payment methods doesn't tear the mounted field down. -->
            <div v-show="paymentMethod === 'Square'" class="q-mt-md">
              <q-banner v-if="squareNotConfigured" dense class="bg-red-1 text-negative rounded-borders">
                <template #avatar><q-icon name="o_error_outline" color="negative" /></template>
                Square card payment isn't fully set up. Please choose another payment method.
              </q-banner>
              <template v-else>
                <div class="text-caption text-grey-7 q-mb-xs">Card details</div>
                <div id="sq-card-container" class="sf-square-card"></div>
                <div class="row items-center text-caption text-grey-6 q-mt-xs no-wrap">
                  <q-icon name="o_lock" size="14px" class="q-mr-xs" />
                  Entered securely in a Square field — the store never sees your card number.
                </div>
                <q-banner v-if="squareCardError" dense class="bg-red-1 text-negative rounded-borders q-mt-sm">
                  {{ squareCardError }}
                </q-banner>
              </template>
            </div>

            <!-- Authorize.Net on-site entry: plain fields tokenized by Accept.js into a single-use nonce on
                 Place order (the store never sees the card or bank account number). Buyers choose the
                 instrument — credit/debit card or bank account (ACH/eCheck) — both charged via the same nonce. -->
            <div v-if="paymentMethod === 'AuthorizeNet'" class="q-mt-md">
              <q-banner v-if="authNetNotConfigured" dense class="bg-red-1 text-negative rounded-borders">
                <template #avatar><q-icon name="o_error_outline" color="negative" /></template>
                Payment isn't fully set up. Please choose another payment method.
              </q-banner>
              <template v-else>
                <q-btn-toggle
                  v-model="authNetInstrument"
                  class="q-mb-md sf-instrument-toggle"
                  no-caps
                  unelevated
                  spread
                  toggle-color="primary"
                  color="grey-2"
                  text-color="grey-8"
                  :options="authNetInstrumentOptions"
                />

                <!-- Card -->
                <template v-if="authNetInstrument === 'card'">
                  <div class="text-caption text-grey-7 q-mb-xs">Card details</div>
                  <q-input
                    v-model="authNetCard.number"
                    outlined dense
                    lazy-rules
                    :rules="[(v) => !cardNumberError(v) || cardNumberError(v)]"
                    autocomplete="cc-number"
                    inputmode="numeric"
                    maxlength="23"
                    label="Card number"
                    placeholder="1234 5678 9012 3456"
                    class="q-mb-sm"
                  />
                  <div class="row q-col-gutter-sm">
                    <div class="col-6">
                      <q-input
                        v-model="authNetCard.expiry"
                        outlined dense
                        lazy-rules
                        :rules="[(v) => !expiryError(v) || expiryError(v)]"
                        autocomplete="cc-exp"
                        mask="##/##"
                        label="Expiry (MM/YY)"
                        placeholder="MM/YY"
                      />
                    </div>
                    <div class="col-6">
                      <q-input
                        v-model="authNetCard.cvc"
                        outlined dense
                        lazy-rules
                        :rules="[(v) => !cvcError(v, authNetCard.number) || cvcError(v, authNetCard.number)]"
                        autocomplete="cc-csc"
                        inputmode="numeric"
                        maxlength="4"
                        label="CVC"
                        placeholder="123"
                      />
                    </div>
                  </div>
                  <div class="row items-center text-caption text-grey-6 q-mt-xs no-wrap">
                    <q-icon name="o_lock" size="14px" class="q-mr-xs" />
                    Tokenized securely by Authorize.Net — the store never sees your card number.
                  </div>
                </template>

                <!-- Bank account (ACH / eCheck) -->
                <template v-else>
                  <div class="text-caption text-grey-7 q-mb-xs">Bank account details</div>
                  <q-input
                    v-model="authNetBank.nameOnAccount"
                    outlined dense
                    lazy-rules
                    maxlength="22"
                    :rules="[(v) => !accountNameError(v) || accountNameError(v)]"
                    label="Name on account"
                    placeholder="Full name as it appears on the account"
                    class="q-mb-sm"
                  />
                  <div class="row q-col-gutter-sm q-mb-sm">
                    <div class="col-12 col-sm-6">
                      <q-input
                        v-model="authNetBank.routingNumber"
                        outlined dense
                        lazy-rules
                        :rules="[(v) => !routingNumberError(v) || routingNumberError(v)]"
                        inputmode="numeric"
                        mask="#########"
                        unmasked-value
                        label="Routing number"
                        placeholder="9 digits"
                      />
                    </div>
                    <div class="col-12 col-sm-6">
                      <q-input
                        v-model="authNetBank.accountNumber"
                        outlined dense
                        lazy-rules
                        :rules="[(v) => !accountNumberError(v) || accountNumberError(v)]"
                        inputmode="numeric"
                        maxlength="17"
                        label="Account number"
                        placeholder="Account number"
                      />
                    </div>
                  </div>
                  <q-select
                    v-model="authNetBank.accountType"
                    outlined dense
                    emit-value
                    map-options
                    :options="authNetAccountTypes"
                    label="Account type"
                  />
                  <div class="row items-center text-caption text-grey-6 q-mt-xs no-wrap">
                    <q-icon name="o_lock" size="14px" class="q-mr-xs" />
                    Tokenized securely by Authorize.Net (eCheck) — the store never sees your account number.
                  </div>
                </template>
              </template>
            </div>

            <!-- Purchase order: the number is required, payment follows later -->
            <div v-if="paymentMethod === 'PurchaseOrder'" class="q-mt-md">
              <q-input v-model="poNumber" outlined dense maxlength="50" label="PO Number *" lazy-rules :rules="[(v) => !!(v || '').trim() || 'PO number is required']" />
            </div>

            <!-- CardPointe: card, expiry and CVV are entered in CardPointe's own frame -->
            <div v-if="paymentMethod === 'CardPointe'" class="q-mt-md">
              <q-banner v-if="cardPointeConfig && !cardPointeConfig.configured" dense class="bg-red-1 text-negative rounded-borders">
                Card payment isn't fully set up. Please choose another payment method.
              </q-banner>
              <template v-else-if="cardPointeConfig">
                <div class="sf-card-fields">
                  <div class="sf-card-fields__title">Card details</div>
                  <!-- a re-drawn frame is empty, so an earlier token must not be reused -->
                  <iframe ref="cardPointeFrame" @load="cardPointe.reset()" :src="cardPointeConfig.tokenizerUrl" title="Card details" frameborder="0" scrolling="no" class="sf-card-fields__frame" style="height: 220px" />
                  <div v-if="cardPointeError" class="text-negative text-caption">{{ cardPointeError }}</div>
                </div>
              </template>
            </div>

            <!-- Hosted PCI: card number and CVV in Hosted PCI's frame, the rest here -->
            <div v-if="paymentMethod === 'HostedPci'" class="q-mt-md">
              <q-banner v-if="hostedPciConfig && !hostedPciConfig.configured" dense class="bg-red-1 text-negative rounded-borders">
                Card payment isn't fully set up. Please choose another payment method.
              </q-banner>
              <template v-else-if="hostedPciConfig">
                <div class="sf-card-fields">
                  <div class="sf-card-fields__title">Card details</div>
                  <q-select v-model="hostedPciCard.cardType" outlined dense label="Card type *" :options="hostedPciConfig.acceptedCardTypes" class="q-mb-sm" />
                  <!-- card number and CVV: Hosted PCI's frame, restyled to match once it loads -->
                  <iframe ref="hostedPciFrame" @load="hostedPci.styleFrame()" :src="hostedPciFrameUrl" title="Card number and CVV" frameborder="0" scrolling="no" class="sf-card-fields__frame" style="height: 80px" />
                  <div class="row q-col-gutter-sm">
                    <div class="col-6">
                      <q-select v-model="hostedPciCard.expMonth" outlined dense label="Expiry month *" :options="expMonths" />
                    </div>
                    <div class="col-6">
                      <q-select v-model="hostedPciCard.expYear" outlined dense label="Expiry year *" :options="expYears" />
                    </div>
                  </div>
                </div>
              </template>
            </div>

            <div v-if="paymentMethods.length" class="row items-center text-caption text-grey-6 q-mt-sm no-wrap">
              <q-icon name="o_lock" size="16px" class="q-mr-xs" />
              Payments are processed securely — the storefront never stores your card details.
            </div>
          </q-card-section>
        </q-card>
        </div>

        <!-- Step navigation: Back to the previous panel; Continue on the Billing and FFL steps (the contact step
             has its own "Save & calculate shipping" button, the last step places the order from the summary). -->
        <div v-if="!isInquiry && !isFirstWizardStep" class="row items-center justify-between q-mb-lg">
          <q-btn flat no-caps color="primary" icon="o_arrow_back" label="Back" :disable="placing || continuing" @click="goBack" />
          <q-btn
            v-if="wizardStep === 'billing' || wizardStep === 'ffl'"
            unelevated
            no-caps
            color="primary"
            icon-right="o_arrow_forward"
            label="Continue"
            :loading="continuing || quoting"
            @click="goNext"
          />
        </div>
      </div>

      <!-- Right: order summary -->
      <div class="col-12 col-md-5">
        <q-card flat bordered class="summary-card">
          <q-card-section>
            <div class="text-subtitle1 text-weight-bold q-mb-md">Order summary</div>

            <!-- Line items -->
            <div v-for="item in items" :key="item.id" class="row items-start q-mb-sm">
              <div class="col">
                <div class="text-body2">{{ item.productName }}</div>
                <div class="text-caption text-grey-6">Qty {{ item.quantity }} · {{ format(item.unitPrice) }}</div>
                <AppLineCustomAttributes :attributes="item.customAttributes" />
                <!-- Backordered line (AC-CHK-005.1) -->
                <div v-if="isBackordered(item)" class="q-mt-xs row items-center q-gutter-x-xs">
                  <span class="sf-badge sf-badge--backorder">Backordered</span>
                  <span v-if="restockDate(item)" class="text-caption text-orange-9">Ships by {{ restockDate(item) }}</span>
                </div>
              </div>
              <div class="text-body2 text-weight-medium">{{ format(item.lineTotal) }}</div>
            </div>

            <!-- Backorder notice + split-shipment option (AC-CHK-005.2 / AC-CHK-005.4) -->
            <div v-if="hasBackorder" class="sf-backorder-note q-mt-sm q-mb-xs">
              <div class="row items-start no-wrap">
                <q-icon name="o_schedule" size="18px" class="q-mr-xs q-mt-xs" />
                <div class="text-caption">Backordered items will ship separately as soon as they're back in stock.</div>
              </div>
              <q-toggle
                v-if="hasMixedFulfilment"
                v-model="splitShipment"
                dense
                class="q-mt-xs sf-split-toggle"
                label="Ship my in-stock items now in a separate shipment"
              />
            </div>

            <q-separator class="q-my-md" />

            <!-- Totals -->
            <div class="row items-center justify-between q-mb-xs">
              <span class="text-grey-8">
                Subtotal
                <SummaryHint text="Total price of all items — unit price × quantity — before discounts, shipping and tax." />
              </span>
              <span>{{ format(displaySubtotal) }}</span>
            </div>

            <template v-if="quote">
              <!-- Customer Group pricing (e.g. a 25% member discount) is applied by lowering unit prices,
                   so itemize the saving here — otherwise it is invisible against the list-priced lines. -->
              <div
                v-if="quote.groupDiscountTotal > 0"
                class="row items-center justify-between q-mb-xs text-green-8"
              >
                <span>
                  {{ quote.groupDiscountName || 'Savings' }}
                  <SummaryHint text="A member discount for your customer group, applied by lowering item unit prices. It's already reflected in the totals below." />
                </span>
                <span>-{{ format(quote.groupDiscountTotal) }}</span>
              </div>
              <div
                v-for="d in quote.discounts"
                :key="d.discountId"
                class="row items-center justify-between q-mb-xs text-green-8"
              >
                <span>
                  {{ d.name || 'Discount' }}
                  <SummaryHint text="A promotion or coupon applied to your order. Discounts reduce the item total that sales tax is calculated on." />
                </span>
                <span>-{{ format(d.amount) }}</span>
              </div>
              <div
                v-if="quote.discountTotal > 0 && !quote.discounts.length"
                class="row items-center justify-between q-mb-xs text-green-8"
              >
                <span>
                  Discount
                  <SummaryHint text="A promotion or coupon applied to your order. Discounts reduce the item total that sales tax is calculated on." />
                </span>
                <span>-{{ format(quote.discountTotal) }}</span>
              </div>

              <div class="row items-center justify-between q-mb-xs">
                <span class="text-grey-8">
                  Shipping<span v-if="selectedShipping"> ({{ selectedShipping.name }})</span>
                  <SummaryHint>
                    The delivery charge for your selected method. Depending on your destination, shipping may itself be taxable.
                    <template v-if="shippingIntegrationName"><br>Rates are calculated by {{ shippingIntegrationName }}.</template>
                  </SummaryHint>
                </span>
                <!-- Legacy summary: Shipping reads TBD until a method is chosen. -->
                <span>{{ shippingKnown ? format(quote.shippingTotal) : 'TBD' }}</span>
              </div>
              <div
                v-if="shippingAddOnTotal > 0"
                class="row items-center justify-between q-mb-xs q-pl-sm text-caption text-grey-7"
              >
                <span>incl. {{ shippingAddOnLabel }}</span>
                <span>{{ format(shippingAddOnTotal) }}</span>
              </div>

              <div class="row items-center justify-between q-mb-xs">
                <span class="text-grey-8">
                  Tax
                  <SummaryHint>
                    Sales tax for your delivery address, calculated on your item subtotal after discounts, plus any taxable shipping.
                    <template v-if="taxProviderInfo"><br>Calculated by {{ taxProviderInfo.label }}.</template>
                  </SummaryHint>
                </span>
                <span>{{ format(quote.taxTotal) }}</span>
              </div>
              <div v-if="quote.tax && quote.tax.fallbackApplied" class="text-caption text-orange-8 q-mb-xs">
                Estimated tax — {{ taxProviderInfo ? `${taxProviderInfo.label} was unavailable, so a` : 'a' }} fallback rate was applied.
              </div>

              <!-- Payment transaction fee for the selected gateway (added to the total the buyer pays). -->
              <div v-if="paymentFee > 0" class="row items-center justify-between q-mb-xs">
                <span class="text-grey-8">
                  Payment fee<span v-if="selectedPaymentFeePercent"> ({{ selectedPaymentFeePercent }}%)</span>
                  <SummaryHint text="A processing fee charged by your selected payment method, calculated as a percentage of the order total." />
                </span>
                <span>{{ format(paymentFee) }}</span>
              </div>

              <!-- Reward points (WO-27) — signed-in buyers with a positive balance redeem points for a discount -->
              <template v-if="showLoyalty">
                <q-separator class="q-my-sm" />
                <div class="row items-center justify-between q-mb-xs">
                  <span class="text-grey-8 row items-center no-wrap">
                    <q-icon name="o_loyalty" size="16px" class="q-mr-xs text-primary" />
                    Reward points
                    <SummaryHint text="Redeem your loyalty points for money off. Points are applied to the total after tax, like a payment." />
                  </span>
                  <span class="text-caption text-grey-6">{{ pointsBalance }} available</span>
                </div>

                <template v-if="pointsApplied > 0">
                  <div class="row items-center justify-between q-mb-xs text-green-8">
                    <span>{{ pointsApplied }} points applied</span>
                    <span>-{{ format(pointsDiscount) }}</span>
                  </div>
                  <div class="q-mb-xs">
                    <q-btn flat dense no-caps size="sm" color="primary" label="Remove" :loading="pointsBusy" @click="removePoints" />
                  </div>
                </template>

                <div v-else class="q-mb-xs">
                  <q-input
                    v-model.number="pointsInput"
                    dense
                    outlined
                    type="number"
                    min="1"
                    :max="pointsBalance"
                    placeholder="Points to redeem"
                    :disable="pointsBusy"
                    @keyup.enter="applyPoints"
                  >
                    <template #append>
                      <q-btn
                        flat
                        dense
                        no-caps
                        color="primary"
                        label="Apply"
                        :loading="pointsBusy"
                        :disable="!canApplyPoints"
                        @click="applyPoints"
                      />
                    </template>
                  </q-input>
                </div>
              </template>

              <!-- Gift certificate: same formula as the cart and the order — min(balance, total) -->
              <div v-if="giftCertificateApplied > 0" class="row items-center justify-between text-positive">
                <span>Gift Certificate ({{ quote.giftCertificateCode }})</span>
                <span>−{{ format(giftCertificateApplied) }}</span>
              </div>
              <!-- Coupon code (Promotions): applied to the cart; the quote and the order price the cart's coupon. -->
              <ApplyCouponCode
                class="q-mt-sm"
                collapsible
                :applied-code="appliedCouponCode"
                @changed="runQuote"
              />
              <ApplyGiftCertificate
                class="q-mt-xs"
                collapsible
                :applied="quote.giftCertificateCode ? { code: quote.giftCertificateCode, currentBalance: quote.giftCertificateBalance, applyAmount: giftCertificateApplied } : null"
                @changed="runQuote"
              />

              <q-separator class="q-my-sm" />

              <div class="row items-center justify-between text-subtitle1 text-weight-bold">
                <span>
                  Total
                  <SummaryHint text="The final amount you pay: item subtotal, minus discounts, plus shipping, tax and any payment fee, minus reward points and gift certificate." />
                </span>
                <span>{{ format(grandTotal) }}</span>
              </div>
            </template>

            <div v-else-if="isInquiry" class="text-caption text-grey-6 q-mt-sm">
              This is a request, not an order — shipping, taxes and final pricing are confirmed in the
              quote we send you.
            </div>

            <!-- Before the first quote: the legacy summary's Tax / Shipping "TBD" rows and the running total. -->
            <template v-else>
              <div class="row items-center justify-between q-mb-xs">
                <span class="text-grey-8">Tax</span>
                <span>TBD</span>
              </div>
              <div class="row items-center justify-between q-mb-xs">
                <span class="text-grey-8">Shipping</span>
                <span>TBD</span>
              </div>
              <q-separator class="q-my-sm" />
              <div class="row items-center justify-between text-subtitle1 text-weight-bold">
                <span>Total</span>
                <span>{{ format(preQuoteTotal) }}</span>
              </div>
              <div class="text-caption text-grey-6 q-mt-sm">
                Shipping and taxes are calculated once your address is complete.
              </div>
            </template>

            <!-- Submit request (REQ-INQ-001) -->
            <template v-if="isInquiry">
              <q-banner v-if="placeError" dense class="bg-red-1 text-red-9 rounded-borders q-mt-md">
                <template #avatar><q-icon name="o_error" color="red-9" /></template>
                {{ placeError }}
              </q-banner>

              <q-btn
                unelevated
                color="primary"
                class="full-width q-mt-md"
                no-caps
                label="Submit request"
                icon-right="o_send"
                :loading="placing"
                :disable="!canSubmitInquiry"
                @click="submitInquiry"
              />
              <div class="text-caption text-grey-6 text-center q-mt-sm">
                {{ submitNote || 'No payment is taken now — we\'ll confirm your request and send payment details.' }}
              </div>

              <q-btn
                flat
                no-caps
                color="primary"
                class="full-width q-mt-sm"
                icon="o_arrow_back"
                label="Back to cart"
                :to="{ name: 'shop-cart' }"
              />
            </template>

            <template v-else>

            <!-- Order Attributes (PHP parity): the admin's extra questions; required ones are checked again by the server. -->
            <div v-if="quote && orderAttributes.length" ref="orderAttributesRef" class="q-mt-md column q-gutter-sm">
              <template v-for="a in orderAttributes" :key="a.id">
                <q-select
                  v-if="a.type === 'Dropdown'"
                  v-model="attributeAnswers[a.id]"
                  :options="a.choices.map((c) => c.value)"
                  :label="a.isRequired ? `${a.name} *` : a.name"
                  :error="attributesAttempted && a.isRequired && !answerOf(a)"
                  :error-message="`${a.name} is required`"
                  dense outlined clearable
                />
                <q-input
                  v-else
                  v-model="attributeAnswers[a.id]"
                  :type="a.type === 'TextArea' ? 'textarea' : 'text'"
                  :autogrow="a.type === 'TextArea'"
                  :maxlength="a.type === 'TextArea' ? 2000 : 255"
                  :label="a.isRequired ? `${a.name} *` : a.name"
                  :error="attributesAttempted && a.isRequired && !answerOf(a)"
                  :error-message="`${a.name} is required`"
                  dense outlined
                />
              </template>
            </div>

            <!-- Terms and conditions (SH-40): required by the checkout settings; enforced again by the server. -->
            <div v-if="quote && termsRequired" ref="termsRef" class="q-mt-md">
              <q-checkbox v-model="termsAccepted" dense>
                <span class="text-body2">
                  {{ quote.termsText }}<template v-if="quote.termsUrl">
                    (<a :href="quote.termsUrl" target="_blank" rel="noopener" @click.stop>read the terms</a>)</template>.
                </span>
              </q-checkbox>
              <div v-if="!termsAccepted" class="text-caption text-grey-7 q-mt-xs">
                To continue and complete your purchase you must accept our terms and conditions.
              </div>
            </div>

            <!-- Place order / retry -->
            <q-banner v-if="placeError" dense class="bg-red-1 text-red-9 rounded-borders q-mt-md">
              <template #avatar><q-icon name="o_error" color="red-9" /></template>
              {{ placeError }}
            </q-banner>

            <q-btn
              v-if="!(quote && isRoutable && !guestOrderingAllowed)"
              unelevated
              color="primary"
              class="full-width q-mt-md"
              no-caps
              :label="placeError ? 'Retry payment' : (payWithGiftCertificate ? 'Confirm and pay with gift certificate' : (noPaymentRequired ? 'Confirm order' : 'Place order'))"
              icon-right="o_lock"
              :loading="placing"
              :disable="!canPlace"
              @click="placeOrder"
            />
            <!-- Only when this store requires an account and the buyer is not signed in. -->
            <q-btn
              v-else
              unelevated
              color="primary"
              class="full-width q-mt-md"
              no-caps
              label="Sign in to continue"
              :to="loginTo"
            />

            <!-- What still stands between the buyer and Place order; each step jumps to its section. -->
            <div v-if="placeBlockers.length && !placing" class="sf-checklist rounded-borders q-mt-md">
              <div class="text-caption text-weight-bold text-grey-8 q-mb-xs">To place your order:</div>
              <div
                v-for="b in placeBlockers"
                :key="b.key"
                class="sf-checklist__item row items-start no-wrap"
                role="button"
                tabindex="0"
                @click="scrollToSection(b.target)"
                @keydown.enter.prevent="scrollToSection(b.target)"
              >
                <q-icon name="o_arrow_circle_right" size="16px" color="primary" class="q-mr-sm q-mt-xs" />
                <span class="text-body2 sf-checklist__text">{{ b.text }}</span>
              </div>
            </div>

            <q-btn
              flat
              no-caps
              color="primary"
              class="full-width q-mt-sm"
              icon="o_arrow_back"
              label="Back to cart"
              :to="{ name: 'shop-cart' }"
            />
            </template>
          </q-card-section>
        </q-card>
      </div>
    </div>
  </q-page>
</template>

<script setup>
/*
 * Storefront one-page checkout (WO-30, REQ-CHK-003). A single view that collects
 * the contact + delivery address and, as soon as it is complete, calls
 * checkout/quote to price the cart — routing result, shipping options, discounts,
 * tax and live totals (AC-CHK-003.7). Choosing a shipping method re-quotes so the
 * totals stay real-time. A payment-method selector plus a live order summary lead
 * to checkout/place, which shows an order-confirmation panel on success
 * (AC-CHK-003.8) or a retryable error on a declined payment (AC-PAY-001.3). When
 * the quote reports guest ordering is not allowed, the buyer is prompted to sign
 * in instead (AC-CHK-003.2 / AC-STR-001.5).
 */
import { ref, computed, watch, onMounted, onBeforeUnmount, nextTick } from 'vue'
import { LocalStorage } from 'quasar'
import { useRouter, useRoute } from 'vue-router'
import AppAddressForm from 'components/common/AppAddressForm.vue'
import AppTextField from 'components/common/AppTextField.vue'
import AppPhoneInput from 'components/common/AppPhoneInput.vue'
import SummaryHint from 'modules/storefront/components/SummaryHint.vue'
import ApplyGiftCertificate from 'modules/storefront/components/ApplyGiftCertificate.vue'
import ApplyCouponCode from 'modules/storefront/components/ApplyCouponCode.vue'
import FflDealerPanel from 'modules/storefront/components/FflDealerPanel.vue'
import CheckoutMethodPanel from 'modules/storefront/components/CheckoutMethodPanel.vue'
import GuestCreateAccountCard from 'modules/storefront/components/GuestCreateAccountCard.vue'
import ShippingAddOnFields from 'modules/storefront/components/ShippingAddOnFields.vue'
import { isPossiblePhoneNumber } from 'libphonenumber-js'
import { emptyAddress, useAddress } from 'composables/useAddress'
import { checkoutApi } from 'modules/storefront/api'
import {
  cardNumberError, expiryError, cvcError, accountNameError, routingNumberError, accountNumberError, authNetDetailsValid
} from 'modules/storefront/composables/paymentValidation'
import { pointsApi } from 'modules/storefront/checkout-extras-api'
import { customerAuthApi, accountApi } from 'modules/storefront/account-api'
import { useCountrySettings } from 'modules/storefront/composables/useCountrySettings'
import { useOrderAttributes } from 'modules/storefront/composables/useOrderAttributes'
import { useCustomerAuthStore } from 'stores/customerAuth'
import { useCart } from 'modules/storefront/composables/useCart'
import { useCurrency } from 'modules/storefront/composables/useCurrency'
import { useRecaptcha } from 'modules/storefront/composables/useRecaptcha'
import { useCommerceMode } from 'modules/storefront/composables/useCommerceMode'
import { useSquarePayment } from 'modules/storefront/composables/useSquarePayment'
import { useAuthorizeNetPayment } from 'modules/storefront/composables/useAuthorizeNetPayment'
import { useCardPointePayment, useHostedPciPayment } from 'modules/storefront/composables/useHostedCardPayment'
import { openAffirm } from 'modules/storefront/composables/useAffirm'
import { useNotify } from 'composables/useNotify'
import { getApiErrorMessage } from 'services/api'
import CmsBlock from 'modules/storefront/components/layout/CmsBlock.vue'
import { trackOrderConfirmation } from 'modules/storefront/composables/useGlobalSettings'

const { sessionId, cart, items, subtotal, appliedCouponCode, loading, refresh } = useCart()
const { format, load: loadCurrencies } = useCurrency()
const { getToken: getRecaptchaToken } = useRecaptcha()
// Country Settings: switched-off billing / shipping countries (hidden in the forms, refused at placement).
const { billingDisallowed, shippingDisallowed, billingAllowed, shippingAllowed } = useCountrySettings()
// Order Attributes: the extra questions answered on the last step (answers keyed by attribute id).
const { attributes: orderAttributes } = useOrderAttributes()
const square = useSquarePayment()
const authNet = useAuthorizeNetPayment()
const cardPointe = useCardPointePayment()
const hostedPci = useHostedPciPayment()
const notify = useNotify()
const router = useRouter()
const route = useRoute()
const customerAuth = useCustomerAuthStore()

// The checkout is a step-by-step flow, one panel at a time: 'contact' → 'billing' → 'ffl' (FFL carts only) →
// 'shipping' (shipping method + payment). Declared up here because watchers below read it at setup.
const wizardStep = ref('contact')

// ---- Address form (standard AppAddressForm; email kept separate as the order contact) ----------
const formRef = ref(null)
const email = ref('')
const addr = ref(emptyAddress())

// ---- Fulfilment: deliver, or collect from a store (AC-SHP-004.1) --------------------------------
// Pickup skips routing and carrier rates entirely: the server fulfils at the chosen store and prices a
// single pickup option (its handling fee, none by default), so there is no delivery address to collect — only who is
// collecting. The choice is only offered when at least one store actually opts in to pickup.
const pickupStores = ref([])
const fulfilment = ref('deliver')
const pickupStoreId = ref(null)
const isPickup = computed(() => fulfilment.value === 'pickup')
// An FFL-only cart must ship to the buyer's FFL dealer, so collecting in store is not offered for it.
const pickupMethod = ref(null)
const pickupOffered = computed(() => pickupStores.value.length > 0 && !fflShipsToDealer.value &&
  subtotal.value >= (pickupMethod.value?.minimumOrderAmount || 0))
const fulfilmentOptions = computed(() => {
  const m = pickupMethod.value
  const fee = m?.handlingFee > 0 ? ` (+${format(m.handlingFee)})` : ''
  return [
    { label: 'Deliver to me', value: 'deliver', icon: 'o_local_shipping' },
    { label: (m?.name || 'Pick up in store') + fee, value: 'pickup', icon: 'o_storefront' }
  ]
})
// The cart dropped below the pickup minimum: back to delivery.
watch(pickupOffered, (offered) => { if (!offered && fulfilment.value === 'pickup') fulfilment.value = 'deliver' })

async function loadPickupStores () {
  try {
    const [stores, method] = await Promise.all([checkoutApi.pickupStores(), checkoutApi.pickupMethod().catch(() => null)])
    pickupMethod.value = method
    pickupStores.value = Array.isArray(stores) ? stores : []
    // Pre-select the only store rather than making the buyer click the one choice available.
    if (pickupStores.value.length === 1) pickupStoreId.value = pickupStores.value[0].id
  } catch (e) {
    // No pickup stores reachable → the option simply isn't offered; delivery is unaffected.
    pickupStores.value = []
  }
}

// ---- Signed-in address book (Amazon-style: pick a saved address or add a new one) ---------------
const isAuthed = computed(() => customerAuth.isAuthenticated)
const savedAddresses = ref([])
const selectedAddressId = ref('new') // a saved address id, or 'new' for manual entry
const profile = ref(null)
const profileEmail = ref('')
const saveNewAddress = ref(true)
const settingDefaultId = ref(null) // id of the saved address whose "Set as default" is in flight

// Show the manual form for guests, signed-in users with no saved address, or when "new" is chosen.
const showAddressForm = computed(() =>
  !isAuthed.value || !savedAddresses.value.length || selectedAddressId.value === 'new'
)
// Contact is always collected inline under pickup: there is no saved "pickup address" to select from, and
// the store still needs to know who is collecting.
const showContactForm = computed(() => isPickup.value || fflOnly.value || showAddressForm.value)

function fillFromAddress (a) {
  addr.value = {
    ...emptyAddress(),
    firstName: a.firstName || '', lastName: a.lastName || '', company: a.company || '',
    addressLine1: a.addressLine1 || '', addressLine2: a.addressLine2 || '', landmark: a.landmark || '',
    city: a.city || '', stateProvince: a.stateProvince || '', postalCode: a.postalCode || '',
    countryCode: a.countryCode || '', phoneNumber: a.phoneNumber || ''
  }
}
function selectSaved (a) {
  selectedAddressId.value = a.id
  fillFromAddress(a)
}
function selectNew () {
  selectedAddressId.value = 'new'
  addr.value = {
    ...emptyAddress(),
    firstName: profile.value?.firstName || '',
    lastName: profile.value?.lastName || '',
    phoneNumber: profile.value?.phoneNumber || ''
  }
}
function formatAddr (a) {
  return [a.addressLine1, a.addressLine2, a.landmark, a.city, a.stateProvince, a.postalCode, a.countryCode]
    .filter(Boolean).join(', ')
}

// Load the signed-in buyer's profile (contact email) + saved shipping addresses, and pre-select the
// default so checkout is one tap away.
async function loadAccountAddresses () {
  try {
    const [prof, book] = await Promise.all([
      accountApi.getProfile().catch(() => null),
      accountApi.addressBook().catch(() => null)
    ])
    profile.value = prof
    if (prof && prof.email) { email.value = prof.email; profileEmail.value = prof.email }
    const shipping = Array.isArray(book && book.shipping) ? book.shipping : []
    const billingBook = Array.isArray(book && book.billing) ? book.billing : []
    savedBillingBook.value = [
      ...[...billingBook].sort((a, b) => Number(!!b.isDefault) - Number(!!a.isDefault)),
      ...shipping
    ]
    if (!billingUsesShipping.value) seedBilling()
    savedAddresses.value = shipping
    if (shipping.length) selectSaved(shipping.find((a) => a.isDefault) || shipping[0])
    else selectNew()
  } catch (e) {
    selectedAddressId.value = 'new'
  }
}

// Persist the just-entered delivery address to the signed-in buyer's address book. Returns the created
// address DTO (with its new id) so the caller can select it.
function saveCurrentAddress () {
  const a = addr.value
  return accountApi.createAddress({
    addressType: 'Shipping',
    isDefault: savedAddresses.value.length === 0,
    firstName: (a.firstName || '').trim(),
    lastName: (a.lastName || '').trim(),
    company: null,
    addressLine1: (a.addressLine1 || '').trim(),
    addressLine2: (a.addressLine2 || '').trim() || null,
    landmark: (a.landmark || '').trim() || null,
    city: (a.city || '').trim(),
    stateProvince: (a.stateProvince || '').trim() || null,
    postalCode: (a.postalCode || '').trim(),
    countryCode: (a.countryCode || '').toUpperCase().trim(),
    phoneNumber: (a.phoneNumber || '').trim() || null
  })
}

// Persist the current NEW address to the signed-in buyer's book when they calculate shipping (this is what
// the "Save & calculate shipping" action now does). Best-effort and guarded so recalculating never creates
// duplicates; a no-op for guests, when the "save" toggle is off, or when a saved address is already chosen.
async function maybeSaveNewAddress () {
  // Pickup collects no address — without this it would post the empty form to the buyer's address book.
  // An FFL-only order ships to the dealer, whose address must not land in the buyer's own address book.
  if (isPickup.value || fflOnly.value) return
  if (!isAuthed.value || !saveNewAddress.value || selectedAddressId.value !== 'new') return
  try {
    const created = await saveCurrentAddress()
    if (created && created.id) {
      // Insert + select the saved row WITHOUT touching `addr`, so the just-priced quote stays valid.
      // The optimistic insert survives a failed refresh; the refresh then replaces it with the
      // authoritative DTO from the address book.
      savedAddresses.value = [...savedAddresses.value, created]
      selectedAddressId.value = created.id
      await refreshSavedAddresses()
      notify.success('Address saved to your account')
    }
  } catch (e) { /* non-fatal: the order can still be placed with this address */ }
}

// Reload the saved shipping addresses (refreshes the Default badges) without disturbing the current
// selection or the entered address, so an in-progress quote is preserved.
async function refreshSavedAddresses () {
  try {
    const book = await accountApi.addressBook()
    if (Array.isArray(book && book.shipping)) savedAddresses.value = book.shipping
  } catch (e) { /* ignore */ }
}

// Make an already-saved address the default (active) delivery address. Uses the dedicated set-default
// endpoint (only the id) so it works even if the address is missing a field the full-update validator
// requires — flipping the default must not depend on re-validating the whole address.
async function setSavedAddressDefault (a) {
  if (a.isDefault || settingDefaultId.value) return
  settingDefaultId.value = a.id
  try {
    await accountApi.setDefaultAddress(a.id)
    // Move the default flag in the local list right away so the badge/button update immediately and
    // reliably — independent of any re-fetch (a cached address-book GET could otherwise show the old
    // default). The chosen address becomes the only default; all others lose it (one default per type).
    savedAddresses.value = savedAddresses.value.map((x) => ({ ...x, isDefault: x.id === a.id }))
    // Also make it the selected delivery address (fills the form) — setting default selects it too.
    selectSaved(a)
    notify.success('Default delivery address updated')
  } catch (e) {
    notify.error(getApiErrorMessage(e))
  } finally {
    settingDefaultId.value = null
  }
}

// ---- Billing address (shown for every order) ----------------------------------------------------
// A delivery order defaults to "same as delivery address" (a recap is shown). Pickup and FFL-only orders have
// no buyer ship-to, so the billing address is always entered; signed-in buyers can pick a saved one.
const billingFormRef = ref(null)
const billingCardRef = ref(null)
const billing = ref(emptyAddress())
const billingSameAsShipping = ref(true)
const billingAttempted = ref(false)
const billingSavedId = ref(null)
const savedBillingBook = ref([]) // address-book billing addresses first, then shipping ones
const billingCanMatchShipping = computed(() => !isPickup.value && !fflOnly.value)
const billingUsesShipping = computed(() => billingCanMatchShipping.value && billingSameAsShipping.value)
const savedBillingOptions = computed(() => savedBillingBook.value.map((a) => ({
  value: a.id,
  label: `${[a.firstName, a.lastName].filter(Boolean).join(' ')} — ${formatAddr(a)}`
})))
const shippingNameText = computed(() => [addr.value.firstName, addr.value.lastName].filter(Boolean).join(' '))
const shippingAddressText = computed(() => ((addr.value.addressLine1 || '').trim() ? formatAddr(addr.value) : ''))
// The FFL dealer search starts from the billing ZIP (FFL-22).
const billingZip = computed(() => ((billingUsesShipping.value ? addr.value.postalCode : billing.value.postalCode) || '').trim())

function applySavedBilling (id) {
  billingSavedId.value = id || null
  const a = savedBillingBook.value.find((x) => x.id === id)
  if (!a) return
  billing.value = {
    ...emptyAddress(),
    firstName: a.firstName || '', lastName: a.lastName || '',
    addressLine1: a.addressLine1 || '', addressLine2: a.addressLine2 || '', landmark: a.landmark || '',
    city: a.city || '', stateProvince: a.stateProvince || '', postalCode: a.postalCode || '',
    countryCode: a.countryCode || '', phoneNumber: a.phoneNumber || ''
  }
}

// When the billing form opens empty, start it with the buyer's default saved billing address, else their name.
function seedBilling () {
  if ((billing.value.addressLine1 || '').trim()) return
  const preferred = savedBillingBook.value.find((a) => a.isDefault && a.addressType === 'Billing') ||
    savedBillingBook.value.find((a) => a.addressType === 'Billing')
  if (preferred) return applySavedBilling(preferred.id)
  billing.value = {
    ...billing.value,
    firstName: billing.value.firstName || addr.value.firstName || profile.value?.firstName || '',
    lastName: billing.value.lastName || addr.value.lastName || profile.value?.lastName || ''
  }
}

// What the billing address still lacks, phrased for "Please add your billing …".
const billingMissing = computed(() => {
  const fflUs = fflVisible.value
  if (billingUsesShipping.value) {
    // The delivery address is checked by the contact step; only the FFL US-billing rule applies here.
    if (addr.value.countryCode && !billingAllowed(addr.value.countryCode)) return ['address in a country we accept for billing']
    return fflUs && addr.value.countryCode && addr.value.countryCode !== 'US'
      ? ['address in the United States (required for FFL items)']
      : []
  }
  const a = billing.value
  const m = []
  if (!(a.firstName || '').trim()) m.push('first name')
  if (!(a.lastName || '').trim()) m.push('last name')
  if (!a.countryCode) m.push('country')
  if (!(a.addressLine1 || '').trim()) m.push('street address')
  if (!(a.city || '').trim()) m.push('city')
  if (!(a.stateProvince || '').trim()) m.push('state')
  const zipLabel = (postalMeta(a.countryCode).label || 'postal code').toLowerCase()
  const zip = (a.postalCode || '').trim()
  if (!zip) m.push(zipLabel)
  else if (a.countryCode && !postalValid(a.countryCode, zip)) m.push(`a valid ${zipLabel}`)
  if (a.countryCode && !billingAllowed(a.countryCode)) m.push('address in a country we accept for billing')
  if (fflUs && a.countryCode && a.countryCode !== 'US') m.push('address in the United States (required for FFL items)')
  return m
})

function buildBillTo () {
  if (billingUsesShipping.value) return buildShipTo()
  const a = billing.value
  return {
    firstName: (a.firstName || '').trim(),
    lastName: (a.lastName || '').trim(),
    email: email.value.trim(),
    phoneNumber: (a.phoneNumber || addr.value.phoneNumber || '').trim() || null,
    line1: (a.addressLine1 || '').trim(),
    line2: (a.addressLine2 || '').trim() || null,
    city: (a.city || '').trim(),
    region: (a.stateProvince || '').trim() || null,
    postalCode: (a.postalCode || '').trim() || null,
    countryCode: (a.countryCode || '').toUpperCase().trim(),
    landmark: (a.landmark || '').trim() || null
  }
}

// ---- Guest contact persistence ----------------------------------------------
// Save the contact + delivery details to localStorage so a guest who must create an account can sign
// in and come straight back to a fully-filled checkout (cleared once the order is placed). Restored on
// mount for everyone, so returning after login/registration re-populates the form automatically.
const CHECKOUT_KEY = 'sf.checkout.contact'
function persistContact () {
  try {
    LocalStorage.set(CHECKOUT_KEY, {
      email: email.value, addr: addr.value, billing: billing.value, billingSameAsShipping: billingSameAsShipping.value
    })
  } catch (e) { /* storage disabled — non-fatal */ }
}
function restoreContact () {
  try {
    const saved = LocalStorage.getItem(CHECKOUT_KEY)
    if (saved && typeof saved === 'object') {
      if (typeof saved.email === 'string' && !email.value) email.value = saved.email
      if (saved.addr && typeof saved.addr === 'object') addr.value = { ...emptyAddress(), ...saved.addr }
      if (saved.billing && typeof saved.billing === 'object') billing.value = { ...emptyAddress(), ...saved.billing }
      if (typeof saved.billingSameAsShipping === 'boolean') billingSameAsShipping.value = saved.billingSameAsShipping
    }
  } catch (e) { /* ignore malformed */ }
}
function clearContact () {
  try { LocalStorage.remove(CHECKOUT_KEY) } catch (e) { /* ignore */ }
  // The next checkout asks for the method again (guest checkout U-01).
  try { sessionStorage.removeItem(METHOD_KEY) } catch (e) { /* ignore */ }
  // Order completed — clear the persisted backorder flag and any redeemed reward points (callers that
  // need the backorder flag for the confirmation notice read it before calling this).
  try { LocalStorage.remove(BACKORDER_FLAG_KEY) } catch (e) { /* ignore */ }
  pointsApplied.value = 0
  pointsDiscountAmount.value = 0
}
watch([email, addr, billing, billingSameAsShipping], persistContact, { deep: true })

const emailValid = computed(() => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.value.trim()))

// Vuelidate-style field object driving AppTextField's inline error (stacked label, shown on blur).
const emailTouched = ref(false)
const emailV = computed(() => {
  const errors = []
  if (emailTouched.value) {
    const val = email.value.trim()
    if (!val) errors.push({ $message: 'Email is required' })
    else if (!emailValid.value) errors.push({ $message: 'Enter a valid email' })
  }
  return { $error: errors.length > 0, $errors: errors, $touch: () => { emailTouched.value = true } }
})

// The phone emits E.164 when valid, otherwise raw digits; isValidPhoneNumber gates on a real number.
const phoneValid = computed(() => {
  const p = (addr.value.phoneNumber || '').trim()
  return !!p && isPossiblePhoneNumber(p)
})

// What is still missing or invalid, in form order, phrased for "Please add …". Who the order is for is
// always needed (and is all pickup needs); a delivery also needs a postal address with a valid ZIP.
const { postalMeta, postalValid, statesFor } = useAddress()
const missingFields = computed(() => {
  const a = addr.value
  const m = []
  if (!(a.firstName || '').trim()) m.push('first name')
  if (!(a.lastName || '').trim()) m.push('last name')
  if (!email.value.trim()) m.push('email')
  else if (!emailValid.value) m.push('a valid email')
  if (!(a.phoneNumber || '').trim()) m.push('phone number')
  else if (!phoneValid.value) m.push('a valid phone number')
  // Collecting in store, or an inquiry that only collects contact details — nothing is shipped
  // anywhere, so a postal address would be noise.
  // An FFL-only cart ships to the dealer: the dealer's address is the ship-to, not the buyer's.
  if (isPickup.value || contactOnly.value || fflOnly.value) return m
  if (!a.countryCode) m.push('country')
  if (!(a.addressLine1 || '').trim()) m.push('street address')
  if (!(a.stateProvince || '').trim()) m.push('state')
  const zipLabel = (postalMeta(a.countryCode).label || 'postal code').toLowerCase()
  const zip = (a.postalCode || '').trim()
  if (!zip) m.push(zipLabel)
  else if (a.countryCode && !postalValid(a.countryCode, zip)) m.push(`a valid ${zipLabel}`)
  // Country Settings: a switched-off shipping country (e.g. from a saved address).
  if (a.countryCode && !shippingAllowed(a.countryCode)) m.push('a country we ship to')
  return m
})
const requiredComplete = computed(() => missingFields.value.length === 0)

// "a, b and c"
function joinList (list) {
  if (list.length <= 1) return list.join('')
  return `${list.slice(0, -1).join(', ')} and ${list[list.length - 1]}`
}


// ---- Inquiry mode (REQ-INQ-001) ---------------------------------------------
// Either the whole tenant sells by inquiry, or the cart holds a quote-only product. In inquiry mode this
// page collects contact details + a requirement and posts them; there is no quote step, no shipping
// selection, no payment and no tax — the server prices the request and mails it to the sales team.
const { isInquiryOnly, collectAddress, submitNote } = useCommerceMode()

const cartHasInquiryItem = computed(() => items.value.some((i) => i.isInquiryOnly === true))
const isInquiry = computed(() => isInquiryOnly.value || cartHasInquiryItem.value)
// No postal address is collected when the tenant asked for contact details only — the name/email/phone
// still reach the order's address row, which is where the notifications read the contact from.
const contactOnly = computed(() => isInquiry.value && !collectAddress.value)

const contactSectionTitle = computed(() => {
  if (isPickup.value) return 'Contact & pickup store'
  if (contactOnly.value || fflOnly.value) return 'Your contact details'
  if (fflMixed.value) return 'Shipping information'
  if (isInquiry.value) return 'Contact & delivery address'
  return 'Contact & delivery address'
})

const companyName = ref('')
const preferredContact = ref('Email')
const requiredBy = ref('')
const inquiryMessage = ref('')
const inquiryResult = ref(null)
const contactPreferenceOptions = [
  { label: 'Email', value: 'Email' },
  { label: 'Phone', value: 'Phone' },
  { label: 'WhatsApp', value: 'WhatsApp' }
]

// An inquiry needs contact details and a cart — nothing else. Deliberately not gated on a quote: there is
// no routing, shipping or tax to resolve first, so making the buyer press "calculate" would be theatre.
const canSubmitInquiry = computed(
  () => isInquiry.value && requiredComplete.value && items.value.length > 0 && !placing.value
)

async function submitInquiry () {
  placeError.value = ''
  const ok = await formRef.value.validate()
  if (!ok || !canSubmitInquiry.value) return
  placing.value = true
  try {
    const recaptchaToken = await getRecaptchaToken('inquiry')
    const result = await checkoutApi.submitInquiry({
      cartId: null,
      sessionId: sessionId.value,
      contact: buildShipTo(),
      message: inquiryMessage.value.trim() || null,
      companyName: companyName.value.trim() || null,
      preferredContact: preferredContact.value || null,
      // <input type="date"> yields a plain YYYY-MM-DD; send it as UTC midnight.
      requiredByUtc: requiredBy.value ? new Date(requiredBy.value + 'T00:00:00Z').toISOString() : null,
      couponCode: null,
      recaptchaToken
    })
    if (result && result.success) {
      inquiryResult.value = result
      clearContact()
      // The cart was consumed server-side; refresh so the badge resets.
      await refresh().catch(() => {})
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } else {
      placeError.value = 'Your request could not be submitted. Please try again.'
      notify.error(placeError.value)
    }
  } catch (err) {
    placeError.value = getApiErrorMessage(err)
    notify.error(placeError.value)
  } finally {
    placing.value = false
  }
}

// ---- Quote ------------------------------------------------------------------
const quote = ref(null)
const quoting = ref(false)
const quoteError = ref('')
const selectedShippingMethodId = ref(null)

// Shipping add-ons (SR-80): the buyer's answers, sent with every quote and with the placement so both are
// priced the same way. The quote reports which are offered and what they cost.
const requireSignature = ref(false)
const insureShipment = ref(false)
const shippingAddOns = computed(() => quote.value?.shippingAddOns || null)
function addOnSelection () {
  return { requireSignature: requireSignature.value, insurance: insureShipment.value }
}
const shippingAddOnTotal = computed(() =>
  quote.value ? Math.max(0, (quote.value.shippingTotal || 0) - (quote.value.shippingMethodTotal || 0)) : 0
)
const shippingAddOnLabel = computed(() => {
  const a = shippingAddOns.value
  if (!a) return ''
  return [a.signatureSelected ? 'signature' : null, a.insuranceSelected ? 'insurance' : null]
    .filter(Boolean).join(' + ')
})
function onAddOnChange (which, value) {
  if (which === 'signature') requireSignature.value = value
  else insureShipment.value = value
  runQuote()
}

// The summary's "Subtotal" row shows the list-price subtotal so the itemized customer-group discount
// reconciles with the (list-priced) line items above it; the group saving is then subtracted on its own
// line. Falls back to the member subtotal when there is no group saving, and to the cart before a quote.
const displaySubtotal = computed(() => {
  if (!quote.value) return subtotal.value
  return quote.value.groupDiscountTotal > 0 ? quote.value.baseSubtotal : quote.value.subtotal
})

// ---- Backorder (WO-86) ------------------------------------------------------
// A line is backordered when orderable ONLY via backorder: still purchasable (available) but out of stock
// with backorder allowed. In-stock and hard-unavailable lines are both excluded.
// Quote lines are never sold from stock (REQ-INQ-001), so they are never backordered either.
function isBackordered (item) {
  return (
    !isInquiryOnly.value &&
    item.isInquiryOnly !== true &&
    !!item.allowBackorder &&
    item.available !== false &&
    item.stockQuantity != null &&
    item.stockQuantity <= 0
  )
}
// Estimated restock date isn't on the cart line DTO today — degrade to empty until the backend sends it.
function restockDate (item) {
  const raw = item.estimatedRestockDate
  if (!raw) return ''
  const d = new Date(raw)
  if (Number.isNaN(d.getTime())) return ''
  return d.toLocaleDateString(undefined, { year: 'numeric', month: 'short', day: 'numeric' })
}
const hasBackorder = computed(() => items.value.some((i) => isBackordered(i)))
const hasInStock = computed(() => items.value.some((i) => i.available !== false && !isBackordered(i)))
// The split-shipment option is only meaningful when the cart mixes in-stock and backordered items.
const hasMixedFulfilment = computed(() => hasBackorder.value && hasInStock.value)
// UI-only preference passed along in the place payload (AC-CHK-005.2); the backend may ignore it for now.
const splitShipment = ref(false)
// Snapshot of "did this order contain backordered items", captured at placement so the confirmation notice
// survives the cart being emptied afterwards (persisted for the redirect-gateway return, which reloads).
const BACKORDER_FLAG_KEY = 'sf.checkout.backorder'
const orderHadBackorder = ref(false)

const shippingOptions = computed(() => quote.value?.shippingOptions || [])
// An empty option list never means "nothing to ship": no product can be marked non-shippable, and pickup
// prices its own zero-cost option. It always means no rate source could quote this address — a broken
// shipping setup or an unserviceable destination — so it blocks placement rather than waving the order
// through with no carrier and no shipping cost.
const shippingUnavailable = computed(
  () => !!quote.value && !quoting.value && !shippingOptions.value.length &&
    // An FFL-only cart has no buyer shipment: its only options are the FFL ones.
    (!quote.value.ffl || quote.value.ffl.hasNonFflItems)
)

// ---- FFL dealer shipment (docs/ffl-shipping-information-requirements.md) ------------------------
// The panel keeps the cart's dealer on the server; the quote then rates the firearms to that dealer
// separately from the buyer's own items. Placement needs a dealer and an FFL method (FFL-51).
const fflPanelRef = ref(null)
const fflState = ref(null)
const fflReloadKey = ref(0)
const fflRequiredError = ref('')
const selectedFflMethodId = ref(null)
const fflRequireSignature = ref(false)
const fflInsure = ref(false)
const fflQuote = computed(() => quote.value?.ffl || null)
// The summary prints a shipping amount only once there is one to print: collection, or a method chosen for
// a shipment (the buyer's own, or the FFL one). Until then it reads TBD, as on the legacy site.
const shippingKnown = computed(() =>
  isPickup.value || !!selectedShipping.value || !!fflQuote.value?.selectedMethodId)
// Total before the first quote: the cart's amount due (subtotal less any gift certificate).
const preQuoteTotal = computed(() => cart.value?.amountDue ?? subtotal.value)
// Every shippable line needs a dealer: the whole order ships to the dealer, so the buyer's own delivery
// address is not collected and the dealer's premise address is sent as the ship-to.
// Independent of the fulfilment choice, so it can also withdraw the pickup option.
const fflShipsToDealer = computed(() =>
  !isInquiry.value && !!fflState.value?.enabled &&
  !!fflState.value?.hasFflItems && !fflState.value?.hasNonFflItems
)
const fflOnly = computed(() => fflShipsToDealer.value && !isPickup.value)
// FFL items plus ordinary ones: one order, two shipments — firearms to the dealer, the rest to the buyer's own
// shipping address, which the contact step therefore still collects (and labels as such).
const fflMixed = computed(() =>
  !isInquiry.value && !isPickup.value && !!fflState.value?.enabled &&
  !!fflState.value?.hasFflItems && !!fflState.value?.hasNonFflItems
)
// Pickup was chosen before the cart became FFL-only: switch back to delivery (to the dealer).
watch(fflShipsToDealer, (v) => { if (v && isPickup.value) fulfilment.value = 'deliver' }, { immediate: true })
function fflAddOnSelection () {
  return { requireSignature: fflRequireSignature.value, insurance: fflInsure.value }
}
function onFflState (s) {
  fflState.value = s
}
function onFflSelected (s) {
  fflState.value = s
  fflRequiredError.value = ''
  // A new dealer re-rates the FFL shipment (and may change tax for an FFL-only cart).
  if (quote.value) runQuote()
}
function onFflShippingChange (methodId) {
  selectedFflMethodId.value = methodId
  runQuote()
}
function onFflAddOnChange (which, value) {
  if (which === 'signature') fflRequireSignature.value = value
  else fflInsure.value = value
  runQuote()
}
function scrollToFflPanel () {
  fflPanelRef.value?.scrollIntoView()
}
// The cart changed (lines added/removed): re-read which lines need a dealer.
watch(() => items.value.map((i) => i.productId + ':' + i.quantity).join(','), () => { fflReloadKey.value++ })

// The server recommends at most one option, and only when selection is automatic. When it does, show that
// one and collapse the rest; otherwise every option is primary and the expander stays empty.
const recommendedShipping = computed(() => shippingOptions.value.find((o) => o.isRecommended) || null)
const primaryShippingOptions = computed(() =>
  recommendedShipping.value ? [recommendedShipping.value] : shippingOptions.value
)
const otherShippingOptions = computed(() =>
  recommendedShipping.value ? shippingOptions.value.filter((o) => !o.isRecommended) : []
)
const showOtherShipping = ref(false)

function deliveryText (opt) {
  const days = opt.estimatedDeliveryDays
  if (days == null) return ''
  if (days === 0) return 'same day'
  return days === 1 ? 'arrives in 1 day' : `arrives in ${days} days`
}

// ---- Active calculation partners (shipping carriers + tax provider), shown like the payment partners ----
// Distinct carriers behind the current shipping options — each option already reports its carrier.
const CARRIER_META = {
  Custom: { label: 'Store rates', icon: 'o_store' },
  Pickup: { label: 'Store pickup', icon: 'o_storefront' },
  USPS: { label: 'USPS', icon: 'o_local_post_office' },
  UPS: { label: 'UPS', icon: 'o_local_shipping' },
  FedEx: { label: 'FedEx', icon: 'o_local_shipping' },
  'DHL Express': { label: 'DHL Express', icon: 'o_local_shipping' }
}
const shippingCarriers = computed(() => {
  const seen = new Set()
  const out = []
  for (const o of shippingOptions.value) {
    if (!o.carrier || seen.has(o.carrier)) continue
    seen.add(o.carrier)
    out.push({ carrier: o.carrier, ...(CARRIER_META[o.carrier] || { label: o.carrier, icon: 'o_local_shipping' }) })
  }
  return out
})

// The active tax provider reported by the quote, mapped to a label + icon for the summary.
const TAX_PROVIDER_META = {
  TaxJar: { label: 'TaxJar', icon: 'o_receipt_long' },
  StripeTax: { label: 'Stripe Tax', icon: 'o_credit_card' },
  FlatRate: { label: 'Flat rate', icon: 'o_percent' }
}
const taxProviderInfo = computed(() => {
  const p = quote.value?.taxProvider
  return p ? (TAX_PROVIDER_META[p] || { label: p, icon: 'o_account_balance' }) : null
})
console.log("Quote Terms & Conditions: ", quote.value?.termsUrl)
const isRoutable = computed(() => !!quote.value?.isRoutable)
const guestOrderingAllowed = computed(() => (quote.value ? quote.value.guestOrderingAllowed !== false : true))
const canCollectDetails = computed(() => !!quote.value && isRoutable.value && guestOrderingAllowed.value)
const selectedShipping = computed(
  () => shippingOptions.value.find((o) => o.methodId === selectedShippingMethodId.value) || null
)
// Friendly name of the integration/carrier behind the selected shipping method (summary tooltip).
const shippingIntegrationName = computed(() => {
  const c = selectedShipping.value?.carrier
  return c ? (CARRIER_META[c] || { label: c }).label : null
})
const canQuote = computed(() =>
  requiredComplete.value && items.value.length > 0 && (!isPickup.value || !!pickupStoreId.value) &&
  (!fflOnly.value || !!fflState.value?.dealer)
)

// Mode-aware calls to action: under pickup there is no shipping to calculate, only a total.
const quoteLabel = computed(() => {
  if (isPickup.value) return quote.value ? 'Recalculate total' : 'Calculate total'
  return quote.value ? 'Recalculate shipping' : 'Save & calculate shipping'
})
// The contact step's button: prices the order and moves on to the billing address. An FFL-only cart is priced
// later (once the dealer is chosen), and an unchanged, already-priced order just continues.
const contactContinueLabel = computed(() => {
  if (fflOnly.value) return 'Save & continue'
  if (quote.value && canCollectDetails.value) return 'Continue'
  return isPickup.value ? 'Calculate total' : 'Save & calculate shipping'
})

// The quote button stays clickable: with details missing, a click flags the fields inline and says what to
// add, instead of a greyed-out button that never explains itself.
const quoteAttempted = ref(false)
const quoteMissingText = computed(() => {
  if (isPickup.value && !pickupStoreId.value) return 'Please choose a store to collect from.'
  if (missingFields.value.length) return `Please add ${joinList(missingFields.value)}.`
  if (fflOnly.value && !fflState.value?.dealer) return 'Please choose an FFL dealer below.'
  return ''
})
async function onQuoteClick () {
  quoteAttempted.value = true
  if (canQuote.value) return runQuote()
  emailTouched.value = true
  if (showContactForm.value) await formRef.value?.validate(true)
}

// A saved address with a gap: open the form pre-filled with it so the buyer only adds what is missing.
// Not re-saved to the address book (that would duplicate the address).
function editSelectedAddress () {
  const keep = { ...addr.value }
  selectedAddressId.value = 'new'
  addr.value = keep
  saveNewAddress.value = false
  quoteAttempted.value = true
  emailTouched.value = true
  nextTick(() => formRef.value?.validate(true))
}

// ---- Guest → account (express registration) ---------------------------------
// When a store disallows guest ordering, turn the already-entered checkout details into an account:
// the backend creates a verified customer, emails a password and saves the delivery address. The buyer
// signs in and returns here (details preserved) to place the order.
const registering = ref(false)
const loginTo = computed(() => ({ name: 'shop-login', query: { redirect: route.fullPath } }))
const registerTo = computed(() => ({ name: 'shop-register', query: { redirect: route.fullPath } }))

// ---- Guest checkout (docs/guest-checkout-requirements.md) ------------------------------------
// U-05: before a quote exists, the cart-level answer (admin switch, account-required items) comes from
// /checkout/options; once quoted, the quote is the full answer (it adds the order limit and store policy).
const guestOptions = ref(null)
const guestAllowedNow = computed(() => {
  if (quote.value) return quote.value.guestOrderingAllowed !== false
  return !guestOptions.value || guestOptions.value.guestAllowed !== false
})
const guestBlockedReasonNow = computed(() =>
  (quote.value && quote.value.guestBlockedReason) ||
  (guestOptions.value && guestOptions.value.guestBlockedReason) ||
  'This order needs an account. Please sign in or create an account to continue.'
)
async function loadGuestOptions () {
  if (isAuthed.value) return
  try {
    guestOptions.value = await checkoutApi.options({ sessionId: sessionId.value || undefined })
  } catch (e) { /* non-fatal: the quote reports the same rules */ }
}

// U-01 / U-03: the Checkout Methods screen. The choice is kept for the browser session, so a guest who reloads or
// comes back from another page goes straight to the checkout steps; signing in replaces it (U-02).
const METHOD_KEY = 'sf-checkout-method'
function readMethod () {
  try { return sessionStorage.getItem(METHOD_KEY) } catch (e) { return null }
}
const checkoutMethod = ref(readMethod())
const showMethodStep = computed(() =>
  !isAuthed.value && !isInquiry.value && checkoutMethod.value !== 'guest' && !orderResult.value && !inquiryResult.value)

function chooseGuestCheckout () {
  checkoutMethod.value = 'guest'
  try { sessionStorage.setItem(METHOD_KEY, 'guest') } catch (e) { /* the choice just isn't remembered */ }
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

// Signed in on the Checkout Methods screen: carry on with this cart and load the account's saved details.
function onSignedInAtCheckout () {
  try { sessionStorage.removeItem(METHOD_KEY) } catch (e) { /* ignore */ }
  checkoutMethod.value = null
  guestOptions.value = null
  emailHasAccount.value = false
  notify.success('Signed in. Your cart is ready to check out.')
  loadAccountAddresses()
  loadPoints()
}

// Back to the Checkout Methods screen from the guest banner (sign in or join instead, U-07: details are kept).
function changeCheckoutMethod () {
  try { sessionStorage.removeItem(METHOD_KEY) } catch (e) { /* ignore */ }
  checkoutMethod.value = null
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

// U-13: does the typed email belong to an account? Checked once per distinct valid email.
const emailHasAccount = ref(false)
// U-11: the email's domain has no mail server, so the receipt would bounce (checked once per email).
const emailUndeliverable = ref(false)
let lastCheckedEmail = ''
// The check in flight (or last finished), so Continue can wait for it instead of racing the blur.
let emailCheck = null
async function checkGuestEmail () {
  if (isAuthed.value) return
  const value = email.value.trim().toLowerCase()
  if (!emailValid.value || value === lastCheckedEmail) return
  lastCheckedEmail = value
  emailCheck = runEmailCheck(value)
  await emailCheck
}
async function runEmailCheck (value) {
  try {
    const check = await checkoutApi.contactCheck(value)
    emailHasAccount.value = !!check?.accountExists
    emailUndeliverable.value = check ? check.deliverable === false : false
  } catch (e) {
    emailHasAccount.value = false
  }
}
watch(email, () => {
  if (email.value.trim().toLowerCase() !== lastCheckedEmail) { emailHasAccount.value = false; emailUndeliverable.value = false }
})
// PHP parity: a guest whose email is already registered must log in before the order goes on (inquiries excepted).
async function guestEmailBlocked () {
  if (isAuthed.value || isInquiry.value) return false
  await checkGuestEmail()
  if (emailCheck) await emailCheck
  if (!emailHasAccount.value) return false
  emailTouched.value = true
  notify.error('An account with this email address already exists. Please log in to continue.')
  return true
}

// U-14: "Email me news and offers", unchecked by default; sent with the order.
const marketingOptIn = ref(false)

async function registerAndContinue () {
  if (!canQuote.value || registering.value) return
  registering.value = true
  try {
    const recaptchaToken = await getRecaptchaToken('register')
    const a = addr.value
    const res = await customerAuthApi.registerAtCheckout({
      email: email.value.trim(),
      firstName: (a.firstName || '').trim(),
      lastName: (a.lastName || '').trim(),
      phoneNumber: (a.phoneNumber || '').trim() || null,
      addressLine1: (a.addressLine1 || '').trim(),
      addressLine2: (a.addressLine2 || '').trim() || null,
      landmark: (a.landmark || '').trim() || null,
      city: (a.city || '').trim(),
      stateProvince: (a.stateProvince || '').trim() || null,
      postalCode: (a.postalCode || '').trim(),
      countryCode: a.countryCode,
      recaptchaToken
    })
    persistContact()
    notify.success(
      `We've emailed a password to ${res.email}. Sign in to finish your order — your details are saved.`
    )
    router.push({ name: 'shop-login', query: { redirect: route.fullPath } })
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    registering.value = false
  }
}

function buildShipTo () {
  const a = addr.value
  const contact = {
    firstName: (a.firstName || '').trim(),
    lastName: (a.lastName || '').trim(),
    email: email.value.trim(),
    phoneNumber: (a.phoneNumber || '').trim() || null
  }
  // A pickup order, and a contact-only inquiry, both ship nowhere: send the contact details with no
  // postal address rather than stamping the record with one that was never used.
  if (isPickup.value || contactOnly.value) {
    return { ...contact, line1: '', line2: null, city: '', region: null, postalCode: null, countryCode: '', landmark: null }
  }
  // FFL-only: the order ships to the selected dealer, so the dealer's premise address is the ship-to.
  const dealer = fflOnly.value ? fflState.value?.dealer : null
  if (dealer) {
    return {
      ...contact,
      line1: (dealer.street || '').trim(),
      line2: null,
      city: (dealer.city || '').trim(),
      region: (dealer.state || '').trim() || null,
      postalCode: (dealer.zip || '').trim() || null,
      countryCode: 'US',
      landmark: null
    }
  }
  return {
    ...contact,
    line1: (a.addressLine1 || '').trim(),
    line2: (a.addressLine2 || '').trim() || null,
    city: (a.city || '').trim(),
    region: (a.stateProvince || '').trim() || null,
    postalCode: (a.postalCode || '').trim() || null,
    countryCode: a.countryCode,
    landmark: (a.landmark || '').trim() || null
  }
}

async function runQuote () {
  if (!canQuote.value) return
  quoting.value = true
  quoteError.value = ''
  try {
    const q = await checkoutApi.quote({
      cartId: null,
      sessionId: sessionId.value,
      shipTo: buildShipTo(),
      shippingMethodId: selectedShippingMethodId.value || null,
      pickupInStore: isPickup.value,
      pickupStoreId: isPickup.value ? pickupStoreId.value : null,
      addOns: isPickup.value ? null : addOnSelection(),
      fflShippingMethodId: isPickup.value ? null : (selectedFflMethodId.value || null),
      fflAddOns: isPickup.value ? null : fflAddOnSelection(),
      // Guest checkout A-43: kept on the cart so an abandoned cart is only emailed when the guest opted in.
      marketingOptIn: !isAuthed.value && marketingOptIn.value
    })
    quote.value = q
    // Mirror the server's FFL method pick (requested, else recommended, else cheapest).
    selectedFflMethodId.value = q?.ffl?.selectedMethodId || null
    trackLock(q && q.checkoutLockExpiresUtc)
    // Keep a valid shipping selection, defaulting to whatever the quote actually priced. This mirrors the
    // server's rule (recommended, else cheapest) — if the two disagreed, the radio would show one option
    // while the totals reflected another.
    const opts = q.shippingOptions || []
    if (!opts.some((o) => o.methodId === selectedShippingMethodId.value)) {
      const recommended = opts.find((o) => o.isRecommended)
      const cheapest = [...opts].sort((a, b) => (a.rate ?? 0) - (b.rate ?? 0))[0]
      const fallback = recommended || cheapest
      selectedShippingMethodId.value = fallback ? fallback.methodId : null
    }
    // Keep a selection made from the collapsed group visible rather than appearing to lose it.
    if (selectedShippingMethodId.value && opts.some((o) => o.methodId === selectedShippingMethodId.value && !o.isRecommended) &&
        opts.some((o) => o.isRecommended)) {
      showOtherShipping.value = true
    }
    // Shipping is calculated → persist the new address to the signed-in buyer's account (best-effort).
    await maybeSaveNewAddress()
  } catch (err) {
    quote.value = null
    if (handleGiftCertificateError(err)) return
    if (handleCheckoutSessionError(err)) return
    quoteError.value = getApiErrorMessage(err)
  } finally {
    quoting.value = false
  }
}

// The buyer explicitly calculates shipping via the button. Any change to a pricing-relevant field
// afterwards invalidates the quote so they must recalculate before Place order re-enables.
const quoteSignature = computed(() => {
  const a = addr.value
  return JSON.stringify([
    (a.addressLine1 || '').trim(),
    (a.addressLine2 || '').trim(),
    (a.city || '').trim(),
    (a.stateProvince || '').trim(),
    (a.postalCode || '').trim(),
    a.countryCode || '',
    email.value.trim(),
    // Switching fulfilment, or collecting from a different store, re-prices everything (tax included).
    fulfilment.value,
    pickupStoreId.value || ''
  ])
})

watch(quoteSignature, () => {
  quote.value = null
  quoteError.value = ''
  selectedShippingMethodId.value = null
  // The payment section (and the Square card's container) unmounts with the quote — drop the card field so a
  // fresh quote re-attaches a new one rather than leaving it bound to a removed element.
  square.destroy()
})

// Selecting a different shipping method re-quotes immediately for real-time totals.
function onShippingChange (methodId) {
  selectedShippingMethodId.value = methodId
  runQuote()
}

// ---- Payment ----------------------------------------------------------------
// Label + icon for every supported gateway. The checkout shows only the methods the quote reports as
// available (active/enabled gateways + Cash on Delivery when the fulfilling store allows it).
const PAYMENT_METHOD_META = {
  CashOnDelivery: { label: 'Cash on delivery', icon: 'o_payments', hint: 'Pay in cash when your order is delivered' },
  Stripe: { label: 'Stripe', icon: 'o_credit_card', hint: 'Visa, Mastercard, Amex & more — via Stripe' },
  PayPal: { label: 'PayPal', icon: 'o_account_balance_wallet', hint: 'Pay with your PayPal account' },
  Razorpay: { label: 'Razorpay', icon: 'o_payment', hint: 'Cards, UPI, netbanking & wallets' },
  Square: { label: 'Square', icon: 'o_qr_code_2', hint: 'Secure card payment via Square' },
  AuthorizeNet: { label: 'Authorize.Net', icon: 'o_credit_score', hint: 'Secure card payment' },
  BankTransfer: { label: 'Bank transfer', icon: 'o_account_balance', hint: 'Transfer to our bank account; we confirm once received' },
  PurchaseOrder: { label: 'Purchase Order', icon: 'o_request_quote', hint: 'Pay later with your PO number' },
  Affirm: { label: 'Affirm', icon: 'o_calendar_month', hint: 'Pay over time with Affirm' },
  HostedPci: { label: 'Credit Card', icon: 'o_credit_card', hint: 'Secure card payment' },
  FortisPay: { label: 'Credit Card', icon: 'o_credit_card', hint: 'Secure card payment via FortisPay' },
  CardPointe: { label: 'Credit Card', icon: 'o_credit_card', hint: 'Secure card payment via CardPointe' }
}
// The quote reports each offered method with its live/sandbox mode: { method, isProduction }
// (isProduction is null for manual methods like COD/Bank transfer, which have no gateway environment).
const paymentMethods = computed(() =>
  (quote.value?.availablePaymentMethods || [])
    .filter((m) => PAYMENT_METHOD_META[m.method])
    // The default method (Authorize.Net) is listed first; the rest keep the server's order.
    .slice()
    .sort((a, b) => (b.method === 'AuthorizeNet') - (a.method === 'AuthorizeNet'))
    // A configured display name (e.g. Authorize.Net shown as "Credit Card") overrides the default label.
    .map((m) => ({
      value: m.method,
      isProduction: m.isProduction,
      feePercent: m.feePercent || 0,
      ...PAYMENT_METHOD_META[m.method],
      ...(m.displayName ? { label: m.displayName } : {})
    }))
)
const paymentMethod = ref(null)

// ---- Gift certificate --------------------------------------------------------
// The quote carries the cart certificate re-validated server-side: min(balance, total) is applied, and when
// it covers everything the payment step becomes "Pay with Gift Certificate".
const giftCertificateApplied = computed(() => quote.value?.giftCertificateApplied || 0)
const payWithGiftCertificate = computed(() => !!quote.value?.payWithGiftCertificate)
// The server decides which payment view applies (6.1): Methods / GiftCertificate / None (total is 0.00).
const noPaymentRequired = computed(() => quote.value?.paymentMode === 'None')
const GC_NO_LONGER_VALID = 'The gift certificate you have submitted is no longer valid'

// A certificate that became invalid (deactivated, spent elsewhere, expired) is detached server-side; send the
// shopper back to the cart with the message, as the cart re-prices without it.
function handleGiftCertificateError (err) {
  const title = err?.response?.data?.title
  if (err?.response?.status !== 422 || !title || !/gift certificate/i.test(title)) return false
  notify.error(title === GC_NO_LONGER_VALID ? GC_NO_LONGER_VALID : title)
  router.push({ name: 'shop-cart' })
  return true
}

// Transaction fee for the selected gateway: a percent of the order total, added to what the buyer pays.
// The server re-resolves and re-applies this authoritatively at placement; this mirrors it for the preview.
const selectedPaymentFeePercent = computed(() => {
  const m = paymentMethods.value.find((x) => x.value === paymentMethod.value)
  return m ? m.feePercent || 0 : 0
})
const paymentFee = computed(() => {
  if (!quote.value) return 0
  // The fee applies only to what the gateway collects, i.e. after the gift certificate.
  return Math.round(Math.max(0, quote.value.total - giftCertificateApplied.value) * selectedPaymentFeePercent.value) / 100
})
// ---- Reward points (WO-27) --------------------------------------------------
// Signed-in buyers with a positive balance can redeem points for a discount. The balance comes from
// GET /api/customer/points; apply/remove hit the checkout endpoints and return the resulting discount, which
// is shown as its own summary row and folded into the grand total here (the backend re-applies it to the
// order total authoritatively at placement, so the quote total stays pre-points).
const pointsBalance = ref(0)
const pointsApplied = ref(0)
const pointsDiscountAmount = ref(0)
const pointsInput = ref(null)
const pointsBusy = ref(false)
const showLoyalty = computed(() => isAuthed.value && (pointsBalance.value > 0 || pointsApplied.value > 0))
const pointsDiscount = computed(() => (pointsApplied.value > 0 ? pointsDiscountAmount.value || 0 : 0))
const canApplyPoints = computed(() => {
  const n = Number(pointsInput.value)
  return Number.isInteger(n) && n > 0 && n <= pointsBalance.value && !pointsBusy.value
})

const grandTotal = computed(() => {
  if (!quote.value) return 0
  const total = quote.value.total + paymentFee.value - pointsDiscount.value - giftCertificateApplied.value
  return total > 0 ? total : 0
})
// Keep the selection valid as availability changes — default to the first offered method.
// Authorize.Net (the store's card gateway, "Credit Card") is the default method whenever it is offered;
// otherwise the first available one. A buyer's own choice is kept while it stays available.
const DEFAULT_PAYMENT_METHOD = 'AuthorizeNet'
watch(paymentMethods, (methods) => {
  if (!methods.length) paymentMethod.value = null
  else if (!methods.some((m) => m.value === paymentMethod.value)) {
    paymentMethod.value = methods.some((m) => m.value === DEFAULT_PAYMENT_METHOD)
      ? DEFAULT_PAYMENT_METHOD
      : methods[0].value
  }
}, { immediate: true })

// ---- Square on-site card field (Web Payments SDK) ---------------------------
// Square takes the card on-site: a hosted field is rendered here and tokenized into a single-use nonce on
// Place order (the nonce is sent as the paymentToken; the store never sees the card number).
const squareConfig = square.config
const squareCardError = ref('')
// The quote offers Square as soon as its credential exists, but on-site card entry also needs the public
// Application Id + Location Id. When those are missing the field can't render, so placement is blocked.
const squareNotConfigured = computed(
  () => paymentMethod.value === 'Square' && !!squareConfig.value && squareConfig.value.configured === false
)

// Mount the card field once Square is the chosen method and the payment section is on screen.
async function ensureSquareCard () {
  if (paymentMethod.value !== 'Square' || !canCollectDetails.value || wizardStep.value !== 'shipping') return
  squareCardError.value = ''
  await nextTick()
  const ok = await square.mount('#sq-card-container')
  // A not-configured integration is surfaced by squareNotConfigured; only report an actual load failure here.
  if (!ok && !(squareConfig.value && squareConfig.value.configured === false)) {
    squareCardError.value = 'Could not load the Square card field. Check your connection and try again.'
  }
}

watch([paymentMethod, canCollectDetails, wizardStep], ensureSquareCard)

// ---- Authorize.Net on-site card fields (Accept.js) --------------------------
// Authorize.Net takes the card in plain fields; on Place order Accept.js tokenizes them into a single-use
// nonce (sent as the paymentToken) in the browser, so the raw card number never reaches our server.
const authNetConfig = authNet.config
const authNetCard = ref({ number: '', expiry: '', cvc: '' })
// Authorize.Net offers two instruments on the same credential: a card or a bank account (ACH/eCheck). The
// buyer picks one; both tokenize through Accept.js into the same kind of nonce and the server is told which.
const authNetInstrument = ref('card') // 'card' | 'ach'
const authNetInstrumentOptions = [
  { label: 'Credit / debit card', value: 'card', icon: 'o_credit_card' },
  { label: 'Bank account (ACH)', value: 'ach', icon: 'o_account_balance' }
]
// Labels shown to the buyer → the accountType values Accept.js expects for bankData.
const authNetAccountTypes = [
  { label: 'Checking', value: 'checking' },
  { label: 'Savings', value: 'savings' },
  { label: 'Business checking', value: 'businessChecking' }
]
const authNetBank = ref({ nameOnAccount: '', routingNumber: '', accountNumber: '', accountType: 'checking' })
// Offered as soon as its credential exists, but on-site entry also needs the public API Login ID + Client Key.
// When those are missing Accept.js can't tokenize, so placement is blocked (mirrors squareNotConfigured).
const authNetNotConfigured = computed(
  () => paymentMethod.value === 'AuthorizeNet' && !!authNetConfig.value && authNetConfig.value.configured === false
)

// Start loading Accept.js as soon as Authorize.Net is chosen and the payment section is on screen, so the
// library is fully initialised before Place order tokenizes (mirrors Square mounting its field on select).
async function ensureAuthNetSdk () {
  if (paymentMethod.value !== 'AuthorizeNet' || !canCollectDetails.value) return
  authNet.preload().catch(() => {})
}
watch([paymentMethod, canCollectDetails], ensureAuthNetSdk)

// ---- Purchase order, CardPointe, Hosted PCI ---------------------------------
const poNumber = ref('')
const { config: cardPointeConfig, frame: cardPointeFrame, token: cardPointeToken, error: cardPointeError } = cardPointe
const { config: hostedPciConfig, frame: hostedPciFrame } = hostedPci
const hostedPciFrameUrl = computed(() => (hostedPciConfig.value ? hostedPci.frameUrl() : null))
const hostedPciCard = ref({ cardType: null, expMonth: null, expYear: null })
const expMonths = Array.from({ length: 12 }, (_, i) => String(i + 1).padStart(2, '0'))
const expYears = Array.from({ length: 11 }, (_, i) => String(new Date().getFullYear() + i))
watch([paymentMethod, canCollectDetails, wizardStep], () => {
  if (paymentMethod.value === 'CardPointe') cardPointe.load()
  if (paymentMethod.value === 'HostedPci') hostedPci.load()
}, { immediate: true })
onMounted(() => window.addEventListener('message', cardPointe.onMessage))
onBeforeUnmount(() => window.removeEventListener('message', cardPointe.onMessage))

// What is still missing for the chosen method ('' = nothing).
const methodDetailsMissing = computed(() => {
  if (payWithGiftCertificate.value || noPaymentRequired.value) return ''
  switch (paymentMethod.value) {
    case 'PurchaseOrder': return poNumber.value.trim() ? '' : 'Enter your PO number'
    case 'CardPointe':
      if (cardPointeConfig.value && !cardPointeConfig.value.configured) return 'Choose another payment method'
      return cardPointeToken.value ? '' : 'Enter valid card details'
    case 'HostedPci': {
      if (hostedPciConfig.value && !hostedPciConfig.value.configured) return 'Choose another payment method'
      const c = hostedPciCard.value
      return hostedPciConfig.value && c.cardType && c.expMonth && c.expYear ? '' : 'Choose your card type and expiry date'
    }
    default: return ''
  }
})

// Load the signed-in buyer's reward-points balance. A missing/disabled programme (404/501) simply leaves the
// balance at 0 so the loyalty UI never shows — never a red error on the checkout.
async function loadPoints () {
  if (!isAuthed.value) return
  try {
    const res = await pointsApi.balance()
    pointsBalance.value = Number(res?.balance ?? res?.pointsBalance ?? res?.points ?? 0) || 0
  } catch (e) {
    pointsBalance.value = 0
  }
}

async function applyPoints () {
  if (!canApplyPoints.value) return
  pointsBusy.value = true
  try {
    const res = await pointsApi.apply({ points: Number(pointsInput.value), sessionId: sessionId.value })
    pointsApplied.value = Number(res?.pointsApplied) || 0
    pointsDiscountAmount.value = Number(res?.pointsDiscountAmount) || 0
    if (res && typeof res.remainingBalance === 'number') pointsBalance.value = res.remainingBalance
    pointsInput.value = null
    notify.success(`${pointsApplied.value} reward points applied`)
    // Refresh the summary so shipping/tax/total are server-fresh; the points row overlays on top.
    if (quote.value) await runQuote()
  } catch (err) {
    // Insufficient points, exceeds subtotal, etc. — surface the server message.
    notify.error(getApiErrorMessage(err))
  } finally {
    pointsBusy.value = false
  }
}

async function removePoints () {
  if (pointsBusy.value) return
  pointsBusy.value = true
  try {
    await pointsApi.remove({ sessionId: sessionId.value })
    pointsApplied.value = 0
    pointsDiscountAmount.value = 0
    notify.info('Reward points removed')
    await loadPoints() // authoritative balance after the points are released
    if (quote.value) await runQuote()
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    pointsBusy.value = false
  }
}

// ---- Place ------------------------------------------------------------------
const placing = ref(false)
const placeError = ref('')
const orderResult = ref(null)
// Settings → Global: Order Confirmation Scripts + GA purchase event once the confirmation shows (any payment path).
watch(() => orderResult.value && orderResult.value.orderId, (id) => { if (id) trackOrderConfirmation(id) })
// Redirect-payment (Stripe Checkout) return handling.
const confirming = ref(false)
const retrying = ref(false)
const retryState = ref(null) // { orderId, message } while a payment is cancelled/unconfirmed

// Authorize.Net is chosen but the card / bank fields are empty or invalid.
const paymentDetailsIncomplete = computed(() =>
  paymentMethod.value === 'AuthorizeNet' && !payWithGiftCertificate.value && !noPaymentRequired.value &&
  !authNetNotConfigured.value &&
  !authNetDetailsValid(authNetInstrument.value, authNetCard.value, authNetBank.value)
)

const canPlace = computed(
  () =>
    !!quote.value &&
    isRoutable.value &&
    guestOrderingAllowed.value &&
    (!termsRequired.value || termsAccepted.value) &&
    items.value.length > 0 &&
    // An all-online-gift-certificate cart ships nothing, so it has no shipping options to pick from.
    (!!selectedShippingMethodId.value || !(quote.value.shippingOptions || []).length) &&
    // FFL items need a dealer and a method for the dealer shipment (FFL-51).
    (!quote.value.ffl || (!!quote.value.ffl.dealer && !!selectedFflMethodId.value)) &&
    (payWithGiftCertificate.value || noPaymentRequired.value || !!paymentMethod.value) &&
    billingMissing.value.length === 0 &&
    orderAttributesMissing.value.length === 0 &&
    !squareNotConfigured.value &&
    !authNetNotConfigured.value &&
    // Card / bank fields live outside the q-form, so check them here (and again before tokenizing).
    (paymentMethod.value !== 'AuthorizeNet' || payWithGiftCertificate.value || noPaymentRequired.value ||
      authNetDetailsValid(authNetInstrument.value, authNetCard.value, authNetBank.value)) &&
    !methodDetailsMissing.value &&
    // Placed from the last step only, after every panel was confirmed in turn.
    wizardStep.value === 'shipping' &&
    !placing.value
)

// ---- Step guidance --------------------------------------------------------------------------------------
// Numbered section headers (a tick once a step is complete) and the "To place your order" checklist under
// the Place order button: the button is only ever disabled together with a reason the buyer can act on.
const fflVisible = computed(() =>
  !isInquiry.value && !isPickup.value && !!fflState.value?.enabled && !!fflState.value?.hasFflItems
)
const fflDealerChosen = computed(() => !!fflState.value?.dealer)
const needsPayment = computed(() => !payWithGiftCertificate.value && !noPaymentRequired.value)

// Declared here (not with the billing state) because billingUsesShipping reads fflOnly, defined further up.
watch(billingUsesShipping, (same) => { if (!same) seedBilling() })

const steps = computed(() => {
  if (isInquiry.value) return {}
  let n = 0
  const s = { contact: ++n }
  s.billing = ++n
  if (fflVisible.value) s.ffl = ++n
  s.shipping = ++n
  if (needsPayment.value) s.payment = ++n
  return s
})

const stepDone = computed(() => {
  const q = quote.value
  const shippingChosen = !!q && !shippingUnavailable.value &&
    (!!selectedShippingMethodId.value || !shippingOptions.value.length) &&
    (!q.ffl || (!!q.ffl.dealer && !!selectedFflMethodId.value))
  return {
    contact: !!q && isRoutable.value,
    billing: billingMissing.value.length === 0 && (!billingUsesShipping.value || !!shippingAddressText.value),
    ffl: fflDealerChosen.value,
    shipping: shippingChosen,
    payment: !!paymentMethod.value && !paymentDetailsIncomplete.value && !methodDetailsMissing.value &&
      !squareNotConfigured.value && !authNetNotConfigured.value
  }
})

const placeBlockers = computed(() => {
  if (isInquiry.value || orderResult.value) return []
  const q = quote.value
  const b = []
  if (!q) {
    if (isPickup.value && !pickupStoreId.value) {
      b.push({ key: 'store', text: 'Choose a store to collect from', target: 'contact' })
    } else if (missingFields.value.length) {
      b.push({ key: 'details', text: `Add your ${joinList(missingFields.value)}`, target: 'contact' })
    }
    // FFL-only carts are priced once the dealer is chosen (FFL step), not from the contact step.
    if (!fflOnly.value) {
      b.push({ key: 'quote', text: `Click "${quoteLabel.value}" to see delivery options and totals`, target: 'contact' })
    }
  } else if (!isRoutable.value) {
    b.push({ key: 'route', text: q.unroutableReason || "We can't deliver to this address. Try a different address", target: 'contact' })
  }

  if (billingMissing.value.length) {
    b.push({ key: 'billing', text: `Add your billing ${joinList(billingMissing.value)}`, target: 'billing' })
  }

  if (fflVisible.value && !fflDealerChosen.value) {
    b.push({ key: 'ffl', text: 'Select an FFL dealer to receive your firearm', target: 'ffl' })
  }

  if (canCollectDetails.value) {
    const ffl = q.ffl
    if (ffl && ffl.dealer && !ffl.shippingOptions.length) {
      b.push({ key: 'ffl-ship', text: "We can't ship to your selected FFL dealer. Choose another dealer", target: 'ffl' })
    } else if (ffl && ffl.dealer && !selectedFflMethodId.value) {
      b.push({ key: 'ffl-method', text: 'Choose a shipping method for your FFL items', target: 'shipping' })
    }
    if (shippingUnavailable.value) {
      b.push({ key: 'no-ship', text: 'No delivery options for this address. Try a different address', target: 'contact' })
    } else if (shippingOptions.value.length && !selectedShippingMethodId.value) {
      b.push({ key: 'method', text: 'Choose a shipping method', target: 'shipping' })
    }
    if (needsPayment.value) {
      if (!paymentMethods.value.length) {
        b.push({ key: 'pay-none', text: 'No payment method is available for this order. Please contact us', target: 'payment' })
      } else if (!paymentMethod.value) {
        b.push({ key: 'pay', text: 'Choose a payment method', target: 'payment' })
      } else if (squareNotConfigured.value || authNetNotConfigured.value) {
        b.push({ key: 'pay-setup', text: 'Choose another payment method', target: 'payment' })
      } else if (methodDetailsMissing.value) {
        b.push({ key: 'pay-details', text: methodDetailsMissing.value, target: 'payment' })
      } else if (paymentDetailsIncomplete.value) {
        b.push({
          key: 'pay-details',
          text: authNetInstrument.value === 'ach' ? 'Enter valid bank account details' : 'Enter valid card details',
          target: 'payment'
        })
      }
    }
    if (termsRequired.value && !termsAccepted.value) {
      b.push({ key: 'terms', text: 'Tick the terms and conditions box above', target: 'terms' })
    }
    if (orderAttributesMissing.value.length) {
      b.push({ key: 'attributes', text: `Answer ${joinList(orderAttributesMissing.value)}`, target: 'attributes' })
    }
  }
  // Everything is filled in, but the buyer is still on an earlier step (e.g. went Back): send them forward.
  if (!b.length && wizardStep.value !== 'shipping') {
    b.push({ key: 'next', text: `Continue to ${wizardSteps.value[wizardSteps.value.length - 1].label.toLowerCase()}`, target: 'shipping' })
  }
  return b
})

// ---- Step-by-step flow ---------------------------------------------------------------------------------
// One panel at a time: Delivery → Billing → FFL dealer (FFL carts) → Shipping & payment. Back goes to the
// previous panel; forward only once the current one is complete. Inquiries keep the single-page form.
const wizardSteps = computed(() => {
  const s = [
    { key: 'contact', label: isPickup.value ? 'Contact & store' : (fflOnly.value ? 'Contact' : (fflMixed.value ? 'Shipping address' : 'Delivery address')) },
    { key: 'billing', label: 'Billing address' }
  ]
  if (fflVisible.value) s.push({ key: 'ffl', label: 'FFL dealer' })
  const last = isPickup.value ? 'Collection' : 'Shipping'
  s.push({ key: 'shipping', label: needsPayment.value ? `${last} & payment` : last })
  return s
})
const wizardIndex = computed(() => Math.max(0, wizardSteps.value.findIndex((s) => s.key === wizardStep.value)))
const isFirstWizardStep = computed(() => wizardIndex.value === 0)

// Whether a step's own panel is complete (the last step has nothing after it).
function wizardStepComplete (key) {
  if (key === 'contact') return fflOnly.value ? requiredComplete.value : canCollectDetails.value
  if (key === 'billing') return billingMissing.value.length === 0
  if (key === 'ffl') return fflDealerChosen.value
  return false
}
// A step can be opened once every step before it is complete; the last one also needs a live quote.
function canReachStep (index) {
  const list = wizardSteps.value
  for (let i = 0; i < index; i++) if (!wizardStepComplete(list[i].key)) return false
  return list[index]?.key !== 'shipping' || canCollectDetails.value
}
function goToStep (key, scroll = true) {
  const list = wizardSteps.value
  let target = list.findIndex((s) => s.key === key)
  if (target < 0) target = list.length - 1
  // Never skip an incomplete step: stop at the first one that still needs attention.
  while (target > 0 && !canReachStep(target)) target--
  wizardStep.value = list[target].key
  if (scroll) nextTick(() => window.scrollTo({ top: 0, behavior: 'smooth' }))
}
function goBack () {
  if (wizardIndex.value > 0) goToStep(wizardSteps.value[wizardIndex.value - 1].key)
}

// "Continue" on the Billing and FFL steps.
const continuing = ref(false)
async function goNext () {
  const key = wizardStep.value
  if (key === 'billing') {
    if (await guestEmailBlocked()) return
    billingAttempted.value = true
    const ok = billingUsesShipping.value || !billingFormRef.value || await billingFormRef.value.validate()
    if (!ok || billingMissing.value.length) return
  }
  if (key === 'ffl' && !fflDealerChosen.value) {
    fflRequiredError.value = 'Please select an FFL dealer to continue.'
    return
  }
  const next = wizardSteps.value[wizardIndex.value + 1]
  if (!next) return
  // Entering the last step needs a live quote; an FFL-only cart is first priced here, once the dealer is known.
  if (next.key === 'shipping' && !quote.value) {
    continuing.value = true
    try { await runQuote() } finally { continuing.value = false }
  }
  goToStep(next.key)
}

// "Save & calculate shipping" (contact step): price the order, then move on to the billing address.
async function onContactContinue () {
  if (await guestEmailBlocked()) return
  if (fflOnly.value) {
    // Nothing to price until the dealer is chosen: just check the contact details and continue.
    quoteAttempted.value = true
    emailTouched.value = true
    if (!requiredComplete.value) { await formRef.value?.validate(true); return }
    return goToStep('billing')
  }
  // Already priced and nothing changed (an edit clears the quote): no need to price again.
  if (quote.value && canCollectDetails.value) return goToStep('billing')
  // Address verification first (AV-01): a refused or corrected address is dealt with before shipping is rated.
  if (canQuote.value && !(await verifyDeliveryAddress())) return
  await onQuoteClick()
  if (canCollectDetails.value) goToStep('billing')
}

// ---- Delivery address verification (docs/shipstation-verification-requirements.md AV-01/10/13) ----------
// The server checks the P.O. box rule and the configured provider (USPS / Avalara) and records the answer on
// the cart; placement re-checks it, so this step is the friendly version of a rule that is enforced anyway.
const verifyingAddress = ref(false)
const addressError = ref(null)
const suggestionOpen = ref(false)
const addressSuggestion = ref(null)
const addressSuggestionNotes = ref([])
const enteredAddressForDialog = ref(null)
const acceptingAddress = ref('')
let verifiedAddressKey = ''
let resolveSuggestion = null

function deliveryAddressKey () { return JSON.stringify(buildShipTo()) }

function formatVerifiedAddress (a) {
  if (!a) return ''
  return [a.line1, a.line2, a.city, [a.region, a.postalCode].filter(Boolean).join(' '), a.countryCode].filter(Boolean).join(', ')
}

// Resolves true when checkout may go on with the delivery address as it now stands.
async function verifyDeliveryAddress () {
  if (isPickup.value || contactOnly.value || fflOnly.value) return true
  const key = deliveryAddressKey()
  if (key === verifiedAddressKey) return true
  addressError.value = null
  verifyingAddress.value = true
  let res
  try {
    res = await checkoutApi.verifyAddress({ cartId: null, sessionId: sessionId.value, shipTo: buildShipTo() })
  } catch {
    // The verify call itself failing never locks the buyer out (AV-14); placement checks the address again.
    return true
  } finally {
    verifyingAddress.value = false
  }
  if (res && res.canContinue === false) {
    addressError.value = {
      message: res.message || 'We could not verify your shipping address. Please check it and try again.',
      messages: res.messages || []
    }
    return false
  }
  if (res?.status === 'suggested' && res.suggestion) {
    enteredAddressForDialog.value = buildShipTo()
    addressSuggestion.value = res.suggestion
    addressSuggestionNotes.value = res.messages || []
    suggestionOpen.value = true
    return new Promise((resolve) => { resolveSuggestion = resolve })
  }
  verifiedAddressKey = key
  return true
}

function finishSuggestion (ok) {
  const resolve = resolveSuggestion
  resolveSuggestion = null
  suggestionOpen.value = false
  if (resolve) resolve(ok)
}
// Closing the dialog with "Edit address" leaves the buyer on the form.
watch(suggestionOpen, (open) => { if (!open && resolveSuggestion) finishSuggestion(false) })

// Keep what the buyer typed where it only differs in letter case or punctuation.
function sameText (a, b) {
  const norm = (v) => String(v || '').toUpperCase().replace(/[^A-Z0-9]+/g, ' ').trim()
  return norm(a) === norm(b)
}

async function acceptAddress (keepMine) {
  acceptingAddress.value = keepMine ? 'mine' : 'suggested'
  try {
    if (!keepMine) {
      const sug = addressSuggestion.value || {}
      const a = addr.value
      const stateLabel = statesFor(a.countryCode).find((o) => o.value === sug.region)?.label
      addr.value = {
        ...a,
        addressLine1: sug.line1 && !sameText(sug.line1, a.addressLine1) ? sug.line1 : a.addressLine1,
        addressLine2: sameText(sug.line2, a.addressLine2) ? a.addressLine2 : (sug.line2 || ''),
        city: sug.city && !sameText(sug.city, a.city) ? sug.city : a.city,
        stateProvince: stateLabel && !sameText(stateLabel, a.stateProvince) ? stateLabel : a.stateProvince,
        postalCode: sug.postalCode || a.postalCode
      }
      await nextTick()
    }
    await checkoutApi.acceptAddress({ cartId: null, sessionId: sessionId.value, shipTo: buildShipTo(), keepMine })
    verifiedAddressKey = deliveryAddressKey()
    finishSuggestion(true)
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    acceptingAddress.value = ''
  }
}

// Editing the address clears an old refusal.
watch(addr, () => { addressError.value = null }, { deep: true })

// The buyer is past a step that is no longer complete (an address change voided the quote, the cart
// changed…): bring them back to it, so the visible panel always matches what still needs doing.
watch(
  () => [wizardStep.value, quoting.value, canCollectDetails.value, billingMissing.value.length, fflDealerChosen.value, wizardSteps.value.length],
  () => {
    if (isInquiry.value || quoting.value || continuing.value || orderResult.value) return
    if (!wizardSteps.value.some((s) => s.key === wizardStep.value)) return goToStep('shipping')
    if (!canReachStep(wizardIndex.value)) goToStep(wizardStep.value)
  }
)

const contactCardRef = ref(null)
const shippingCardRef = ref(null)
const paymentCardRef = ref(null)
const termsRef = ref(null)
const orderAttributesRef = ref(null)
async function scrollToSection (target) {
  // Open the step that holds the section first (clamped to the first incomplete step).
  if (!isInquiry.value && target !== 'terms') {
    const stepKey = { contact: 'contact', billing: 'billing', ffl: 'ffl', shipping: 'shipping', payment: 'shipping' }[target]
    if (stepKey && stepKey !== wizardStep.value) {
      goToStep(stepKey, false)
      await nextTick()
      if (stepKey !== wizardStep.value) return // the step isn't reachable yet; the earlier one is now shown
    }
  }
  if (target === 'ffl') return scrollToFflPanel()
  if (target === 'billing') billingAttempted.value = true
  if (target === 'attributes') attributesAttempted.value = true
  const r = { contact: contactCardRef, billing: billingCardRef, shipping: shippingCardRef, payment: paymentCardRef, terms: termsRef, attributes: orderAttributesRef }[target]
  const el = r?.value?.$el || r?.value
  if (!el || !el.scrollIntoView) return
  el.scrollIntoView({ behavior: 'smooth', block: 'center' })
  // Show where to act: a short highlight on the section (the terms box may already be on screen, so a
  // scroll alone looks like nothing happened), and keyboard focus on the terms checkbox itself.
  el.classList.remove('sf-flash')
  void el.offsetWidth // restart the animation when clicked twice
  el.classList.add('sf-flash')
  setTimeout(() => el.classList.remove('sf-flash'), 1600)
  if (target === 'terms') el.querySelector('.q-checkbox')?.focus()
}

async function placeOrder () {
  placeError.value = ''
  const ok = await formRef.value.validate()
  billingAttempted.value = true
  const billOk = billingUsesShipping.value || !billingFormRef.value || await billingFormRef.value.validate()
  if (!ok || !billOk || !canPlace.value) return
  placing.value = true
  // Snapshot backorder state now — the cart is emptied after a successful placement, so the confirmation
  // notice reads this rather than the (then-empty) cart. Persisted too, so it survives a gateway redirect.
  orderHadBackorder.value = hasBackorder.value
  try {
    if (hasBackorder.value) LocalStorage.set(BACKORDER_FLAG_KEY, true)
    else LocalStorage.remove(BACKORDER_FLAG_KEY)
  } catch (e) { /* storage disabled — non-fatal */ }
  try {
    // Signed-in buyer entering a new address who opted to save it → add it to their account (best-effort).
    if (!isPickup.value && !fflOnly.value && isAuthed.value && selectedAddressId.value === 'new' && saveNewAddress.value) {
      await saveCurrentAddress().catch(() => {})
    }
    // Square: tokenize the entered card into a single-use nonce (source id) before placing — the server
    // charges this token. A tokenization error (empty/invalid card) stops placement with a clear message;
    // the finally block resets `placing` on the early return.
    // Pay with Gift Certificate, or nothing to pay (0.00 total): no gateway, no card tokenization.
    if (payWithGiftCertificate.value || noPaymentRequired.value) {
      const submit = payWithGiftCertificate.value ? checkoutApi.payWithGiftCertificate : checkoutApi.payNone
      const result = await submit({
        cartId: null,
        sessionId: sessionId.value,
        shipTo: buildShipTo(),
        billTo: buildBillTo(),
        selectedShippingMethodId: selectedShippingMethodId.value,
        paymentToken: null,
        couponCode: null,
        recaptchaToken: await getRecaptchaToken('guestCheckout'),
        pickupInStore: isPickup.value,
        pickupStoreId: isPickup.value ? pickupStoreId.value : null,
        marketingOptIn: !isAuthed.value && marketingOptIn.value,
        ...shownPrices()
      })
      if (result && result.success) {
        orderResult.value = result
        clearContact()
        await refresh().catch(() => {})
        window.scrollTo({ top: 0, behavior: 'smooth' })
      } else {
        placeError.value = (result && result.error) || 'The order could not be placed. Please try again.'
        notify.error(placeError.value)
      }
      return
    }

    let paymentToken = null
    if (paymentMethod.value === 'Square') {
      try {
        paymentToken = await square.tokenize()
      } catch (e) {
        placeError.value = e.message || 'Please check your card details and try again.'
        notify.error(placeError.value)
        return
      }
    }
    // Authorize.Net: tokenize the entered card OR bank account into an Accept.js nonce before placing — the
    // server charges this token. A tokenization error (empty/invalid details) stops placement with a clear
    // message. The instrument chosen here is sent alongside so the server applies the right (card/eCheck) rules.
    if (paymentMethod.value === 'AuthorizeNet') {
      try {
        paymentToken = authNetInstrument.value === 'ach'
          ? await authNet.tokenizeBank(authNetBank.value)
          : await authNet.tokenize(authNetCard.value)
      } catch (e) {
        placeError.value = e.message || 'Please check your payment details and try again.'
        notify.error(placeError.value)
        return
      }
    }
    if (paymentMethod.value === 'CardPointe') paymentToken = cardPointeToken.value
    if (paymentMethod.value === 'HostedPci') {
      try {
        paymentToken = JSON.stringify({ ...(await hostedPci.tokenize()), ...hostedPciCard.value })
      } catch (e) {
        placeError.value = e.message
        notify.error(placeError.value)
        return
      }
    }
    // reCAPTCHA token for the guest-checkout form (no-op when reCAPTCHA is disabled/unconfigured).
    const recaptchaToken = await getRecaptchaToken('guestCheckout')
    const result = await checkoutApi.place({
      cartId: null,
      sessionId: sessionId.value,
      shipTo: buildShipTo(),
      billTo: buildBillTo(),
      selectedShippingMethodId: selectedShippingMethodId.value,
      paymentMethod: paymentMethod.value,
      paymentToken,
      poNumber: paymentMethod.value === 'PurchaseOrder' ? poNumber.value.trim() : null,
      // Only Authorize.Net distinguishes instruments; 'BankAccount' selects the ACH/eCheck path server-side.
      paymentInstrument:
        paymentMethod.value === 'AuthorizeNet' && authNetInstrument.value === 'ach' ? 'BankAccount' : null,
      couponCode: null,
      recaptchaToken,
      pickupInStore: isPickup.value,
      pickupStoreId: isPickup.value ? pickupStoreId.value : null,
      // UI-only preference for mixed carts (AC-CHK-005.2); harmless extra field the backend may ignore.
      splitShipment: hasMixedFulfilment.value ? splitShipment.value : false,
      marketingOptIn: !isAuthed.value && marketingOptIn.value,
      ...shownPrices()
    })
    if (result && result.redirectUrl) {
      // Redirect gateway (Stripe Checkout): hand off to the hosted payment page. The buyer returns to
      // this page with ?order=…&session_id=… (success) or ?order=…&cancelled=1, handled on mount.
      window.location.href = result.redirectUrl
      return
    }
    if (result && result.clientPayment) {
      // On-site widget gateway (Razorpay Checkout): open the widget; payment is verified in its handler.
      await openClientPaymentWidget(result)
      return
    }
    if (result && result.success) {
      orderResult.value = result
      // Order placed — the saved checkout details are no longer needed.
      clearContact()
      // The cart is now checked out; refreshing yields a fresh empty cart (badge resets).
      await refresh().catch(() => {})
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } else if (result && result.error === GC_NO_LONGER_VALID) {
      // The certificate was spent elsewhere while paying: the card was reversed; start again from the cart.
      notify.error(GC_NO_LONGER_VALID)
      router.push({ name: 'shop-cart' })
    } else {
      placeError.value = (result && result.error) || 'Payment could not be processed. Please try again.'
      notify.error(placeError.value)
    }
  } catch (err) {
    if (handleGiftCertificateError(err)) return
    if (handleCheckoutSessionError(err)) return
    placeError.value = getApiErrorMessage(err)
    notify.error(placeError.value)
    // No (or no longer eligible) FFL dealer: send the buyer back to the dealer panel.
    const code = err?.response?.data?.code
    if (code === 'FFL_DEALER_REQUIRED' || code === 'FFL_DEALER_NOT_ELIGIBLE') {
      fflRequiredError.value = placeError.value
      fflReloadKey.value++
      wizardStep.value = 'ffl'
      nextTick(scrollToFflPanel)
    }
    // A billing problem the page didn't catch (e.g. the FFL US-billing rule): reopen the billing step.
    if (/billing|billed/i.test(placeError.value || '')) {
      billingAttempted.value = true
      wizardStep.value = 'billing'
    }
    // 409 = the server refused before charging (price changed, method gone, address no longer allowed, …).
    // Re-price so the summary shows what placing again would cost; the buyer then confirms it.
    if (err?.response?.status === 409) runQuote()
  } finally {
    placing.value = false
  }
}

// What the buyer was shown, sent with the placement: the server refuses (409, nothing charged) when its
// re-priced shipping or total differs, so the buyer is never charged a price they did not see (OP-11/41).
function shownPrices () {
  return {
    addOns: isPickup.value ? null : addOnSelection(),
    // The FFL shipment's method and add-ons, priced the same way as the last quote.
    selectedFflShippingMethodId: isPickup.value ? null : (selectedFflMethodId.value || null),
    fflAddOns: isPickup.value ? null : fflAddOnSelection(),
    expectedShippingTotal: quote.value ? quote.value.shippingTotal : null,
    expectedTotal: quote.value ? quote.value.total : null,
    // SH-41 / PY-13: the server refuses the placement without it when terms are required.
    termsAccepted: termsAccepted.value,
    // Order Attributes: one answer per question the buyer filled in.
    orderAttributes: orderAttributes.value
      .map((a) => ({ orderAttributeId: a.id, value: answerOf(a) }))
      .filter((x) => x.value)
  }
}

// ---- Terms, checkout lock and session (checkout settings) -----------------
const termsAccepted = ref(false)
const termsRequired = computed(() => !!quote.value?.termsRequired)

// ---- Order Attributes ----
const attributeAnswers = ref({})
const attributesAttempted = ref(false)
function answerOf (a) { return String(attributeAnswers.value[a.id] ?? '').trim() }
// Names of the required questions still unanswered.
const orderAttributesMissing = computed(() => orderAttributes.value.filter((a) => a.isRequired && !answerOf(a)).map((a) => a.name))

// The cart was idle too long (CHECKOUT_EXPIRED), a low-stock item is held by another buyer (CHECKOUT_LOCKED), or an
// item is short of stock (OUT_OF_STOCK, PHP parity: "We are sorry, but some item(s) in your cart are now out of
// stock: <item>"): back to the cart with the server message, as the legacy checkout did. The cart page shows it too.
function handleCheckoutSessionError (err) {
  const code = err?.response?.data?.code
  if (code !== 'CHECKOUT_EXPIRED' && code !== 'CHECKOUT_LOCKED' && code !== 'OUT_OF_STOCK') return false
  const message = getApiErrorMessage(err)
  notify.error(message)
  try { sessionStorage.setItem('sf-cart-message', message) } catch (e) { /* the toast still says it */ }
  router.push({ name: 'shop-cart' })
  return true
}

// CK-21 / CK-23: count down to the lock deadline the server set (a refresh never extends it); at 0 release
// the lock and send the buyer back to the cart.
const nowMs = ref(Date.now())
// Kept apart from the quote: clearing the quote (an address edit) must not look like the lock ran out.
const lockExpiresMs = ref(null)
function trackLock (at) {
  if (!at) {
    lockExpiresMs.value = null
    return
  }
  // The API sends UTC; add the zone when the serializer left it off.
  const iso = /(Z|[+-]\d\d:\d\d)$/.test(at) ? at : at + 'Z'
  lockExpiresMs.value = new Date(iso).getTime()
}
const lockSecondsLeft = computed(() => {
  if (!lockExpiresMs.value || orderResult.value) return 0
  return Math.max(0, Math.floor((lockExpiresMs.value - nowMs.value) / 1000))
})
const lockExpired = computed(() => !!lockExpiresMs.value && !orderResult.value && lockExpiresMs.value <= nowMs.value)
const lockCountdown = computed(() => {
  const s = lockSecondsLeft.value
  return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0')
})
const lockTimer = setInterval(() => { nowMs.value = Date.now() }, 1000)
onBeforeUnmount(() => clearInterval(lockTimer))

watch(lockExpired, async (expired) => {
  if (!expired || placing.value) return
  lockExpiresMs.value = null
  await checkoutApi.releaseLock({ cartId: null, sessionId: sessionId.value }).catch(() => {})
  notify.error('Your reservation on a low-stock item has expired. Please check out again.')
  router.push({ name: 'shop-cart' })
})

// ---- On-site payment widget (Razorpay Checkout) -----------------------------
// checkout.js is loaded on demand — only when a Razorpay payment is actually placed — and once per page.
let razorpayScriptPromise = null
function loadRazorpayScript () {
  if (window.Razorpay) return Promise.resolve(true)
  if (!razorpayScriptPromise) {
    razorpayScriptPromise = new Promise((resolve) => {
      const s = document.createElement('script')
      s.src = 'https://checkout.razorpay.com/v1/checkout.js'
      s.async = true
      s.onload = () => resolve(true)
      s.onerror = () => { razorpayScriptPromise = null; resolve(false) }
      document.head.appendChild(s)
    })
  }
  return razorpayScriptPromise
}

// Opens the provider's on-site widget for a placed-but-unpaid order. The server already created the
// provider order and returned its config in `placeResult.clientPayment`; the buyer pays inside the widget
// and its result is verified server-side in confirmClientPayment. The order stays pending until then.
async function openClientPaymentWidget (placeResult) {
  const cp = placeResult.clientPayment
  if (cp?.provider === 'affirm') return payWithAffirm(placeResult)
  if (cp?.provider === 'fortispay') return openFortis(placeResult)
  if (!cp || cp.provider !== 'razorpay') {
    placeError.value = 'This payment method is not supported here. Please choose another.'
    notify.error(placeError.value)
    return
  }

  const loaded = await loadRazorpayScript()
  if (!loaded || !window.Razorpay) {
    placeError.value = 'Could not load Razorpay Checkout. Check your connection and try again.'
    notify.error(placeError.value)
    retryState.value = { orderId: placeResult.orderId, message: placeError.value }
    return
  }

  const rzp = new window.Razorpay({
    key: cp.keyId,
    order_id: cp.gatewayOrderId,
    amount: cp.amountMinor,
    currency: cp.currencyCode,
    description: `Order ${cp.orderNumber}`,
    prefill: {
      name: cp.customerName || '',
      email: cp.customerEmail || '',
      contact: cp.customerPhone || ''
    },
    handler (response) {
      // Buyer completed payment — verify + capture server-side.
      confirmClientPayment(placeResult.orderId, {
        razorpay_payment_id: response.razorpay_payment_id,
        razorpay_order_id: response.razorpay_order_id,
        razorpay_signature: response.razorpay_signature
      })
    },
    modal: {
      // Buyer dismissed the widget without paying — the order stays pending and is retryable.
      ondismiss () {
        retryState.value = {
          orderId: placeResult.orderId,
          message: 'Your payment was not completed. You can try again.'
        }
      }
    }
  })
  rzp.on('payment.failed', (response) => {
    const err = (response && response.error) || {}
    // Full gateway error (code / step / reason / source) pinpoints a rejection; description is buyer-facing.
    console.error('Razorpay payment.failed:', err)
    const msg = err.description || 'Your payment could not be processed.'
    notify.error(msg)
    retryState.value = { orderId: placeResult.orderId, message: msg }
  })
  rzp.open()
}

// Affirm: the buyer applies in Affirm's window; the token it returns is authorized and checked server-side.
async function payWithAffirm (placeResult) {
  const back = window.location.origin + route.path + '?order=' + encodeURIComponent(placeResult.orderId)
  try {
    const token = await openAffirm(placeResult.clientPayment, { confirm: back, cancel: back + '&cancelled=1' })
    if (token) await confirmClientPayment(placeResult.orderId, { checkout_token: token })
    else retryState.value = { orderId: placeResult.orderId, message: 'Your Affirm payment was not completed. You can try again.' }
  } catch (e) {
    retryState.value = { orderId: placeResult.orderId, message: e.message || 'Affirm could not be opened.' }
  }
}

// FortisPay: the hosted pay form reports the finished transaction; the server reads it back from FortisPay.
const fortisOpen = ref(false)
const fortisUrl = ref(null)
const fortisFrame = ref(null)
let fortisOrderId = null
function openFortis (placeResult) {
  fortisOrderId = placeResult.orderId
  fortisUrl.value = placeResult.clientPayment.data.url
  fortisOpen.value = true
}
async function finishFortis (data) {
  if (confirming.value || !fortisOrderId) return
  const orderId = fortisOrderId
  fortisOrderId = null
  fortisOpen.value = false
  fortisUrl.value = null
  await confirmClientPayment(orderId, data)
}
// Closed by hand: the payment may still have gone through, so ask the server before offering a retry.
function closeFortis () { return finishFortis({}) }
function onFortisMessage (e) {
  if (!fortisUrl.value || e.origin !== new URL(fortisUrl.value).origin || e.source !== fortisFrame.value?.contentWindow) return
  let data = e.data
  try { if (typeof data === 'string') data = JSON.parse(data) } catch (err) { return }
  const id = data?.id || data?.transaction?.id
  if (id) finishFortis({ id: String(id) })
}
onMounted(() => window.addEventListener('message', onFortisMessage))
onBeforeUnmount(() => window.removeEventListener('message', onFortisMessage))

// Verifies an on-site widget result server-side (signature + capture) and finalizes on success.
async function confirmClientPayment (orderId, response) {
  confirming.value = true
  placeError.value = ''
  try {
    const result = await checkoutApi.confirmClientPayment(orderId, response)
    if (result && result.success) {
      retryState.value = null
      orderResult.value = result
      clearContact()
      await refresh().catch(() => {})
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } else {
      retryState.value = { orderId, message: (result && result.error) || 'We could not confirm your payment.' }
    }
  } catch (err) {
    retryState.value = { orderId, message: getApiErrorMessage(err) }
  } finally {
    confirming.value = false
  }
}

// Handle the buyer's return from a redirect gateway (Stripe Checkout). Success carries ?order&session_id
// (verify the payment server-side and finalize); ?cancelled shows the retry card. The payment params are
// stripped from the URL so a refresh doesn't re-trigger.
async function handlePaymentReturn () {
  const q = route.query || {}
  const orderId = q.order
  if (!orderId) return

  const cleanQuery = { ...q }
  delete cleanQuery.order
  delete cleanQuery.session_id
  delete cleanQuery.cancelled
  delete cleanQuery.checkout_token
  router.replace({ query: cleanQuery }).catch(() => {})

  if (q.cancelled) {
    retryState.value = { orderId, message: 'Your payment was cancelled before it completed.' }
    return
  }

  // Affirm may return by redirect instead of its window.
  if (q.checkout_token) {
    await confirmClientPayment(orderId, { checkout_token: String(q.checkout_token) })
    return
  }

  confirming.value = true
  try {
    const result = await checkoutApi.confirm(orderId)
    if (result && result.success) {
      // Restore the backorder snapshot persisted before the redirect so the confirmation notice still shows.
      try { if (LocalStorage.getItem(BACKORDER_FLAG_KEY)) orderHadBackorder.value = true } catch (e) { /* ignore */ }
      orderResult.value = result
      clearContact()
      await refresh().catch(() => {})
      window.scrollTo({ top: 0, behavior: 'smooth' })
    } else {
      retryState.value = { orderId, message: (result && result.error) || 'We could not confirm your payment.' }
    }
  } catch (err) {
    retryState.value = { orderId, message: getApiErrorMessage(err) }
  } finally {
    confirming.value = false
  }
}

// Re-open a payment session for the pending order and send the buyer back to the gateway.
async function retryPayment () {
  if (!retryState.value) return
  retrying.value = true
  try {
    const result = await checkoutApi.retryPayment(retryState.value.orderId)
    if (result && result.redirectUrl) {
      window.location.href = result.redirectUrl
      return
    }
    if (result && result.clientPayment) {
      // On-site widget gateway (Razorpay Checkout): re-open the widget for the same pending order.
      retryState.value = null
      await openClientPaymentWidget(result)
      return
    }
    if (result && result.success) {
      // The order was already paid — show the confirmation instead.
      orderResult.value = result
      retryState.value = null
      await refresh().catch(() => {})
    } else {
      notify.error((result && result.error) || 'Could not restart payment. Please try again.')
    }
  } catch (err) {
    notify.error(getApiErrorMessage(err))
  } finally {
    retrying.value = false
  }
}

onMounted(() => {
  loadCurrencies()
  refresh().catch((err) => notify.error(getApiErrorMessage(err)))
  // Returning from a redirect payment (Stripe Checkout)? Verify/settle it before anything else.
  handlePaymentReturn()
  // Which stores allow collection — decides whether the fulfilment choice is offered at all.
  loadPickupStores()
  // Warm the public Square config so the card field (or the not-configured notice) resolves without a click.
  square.isConfigured().catch(() => {})
  // Same for Authorize.Net, so its card fields (or the not-configured notice) resolve without a click.
  authNet.isConfigured().catch(() => {})
  // Signed-in buyers get their profile + saved addresses (pick-or-add); guests restore any draft.
  if (isAuthed.value) loadAccountAddresses()
  else { restoreContact(); loadGuestOptions(); nextTick(checkGuestEmail) }
  // Reward-points balance for signed-in buyers (WO-27) — no-op/hidden for guests or a disabled programme.
  loadPoints()
})
</script>

<style scoped lang="scss">
/* Card entry of the hosted-frame gateways (CardPointe, Hosted PCI): one bordered panel holding the frame and our fields. */
.sf-card-fields {
  border: 1px solid rgba(0, 0, 0, 0.12);
  border-radius: 6px;
  padding: 12px 14px;
  background: #fff;
}
.sf-card-fields__title {
  font-size: 13px;
  font-weight: 600;
  color: #424242;
  margin-bottom: 10px;
}
.sf-card-fields__frame {
  display: block;
  width: 100%;
  border: 0;
  background: transparent;
}
.address-choice {
  border: 1px solid rgba(0, 0, 0, 0.12);
  border-radius: 6px;
  padding: 8px 10px;
  margin-top: 4px;
  min-height: 56px;
}
.address-choice--suggested {
  border-color: var(--q-primary);
}
/* Guest checkout method banner (U-01 / U-05). */
.sf-guest-method {
  border: 1px solid rgba(0, 0, 0, 0.12);
  background: #fafafa;
}
.body--dark .sf-guest-method {
  border-color: rgba(255, 255, 255, 0.18);
  background: rgba(255, 255, 255, 0.04);
}
.storefront-container {
  max-width: 1200px;
  margin: 0 auto;
}

/* Checkout step progress (wraps to a horizontal scroller on narrow screens). */
.sf-wizard {
  overflow-x: auto;
  scrollbar-width: none;
}
.sf-wizard__step {
  white-space: nowrap;
  flex: 0 0 auto;
}

/* Read-only billing recap when billing matches the delivery address. */
.sf-billing-recap {
  padding: 10px 12px;
  background: #f7f8fa;
  border: 1px solid rgba(0, 0, 0, 0.08);
}

/* Numbered checkout step; turns into a green tick once complete. */
.sf-step {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: 0 0 22px;
  width: 22px;
  height: 22px;
  margin-right: 8px;
  border-radius: 50%;
  background: var(--q-primary);
  color: #fff;
  font-size: 12px;
  font-weight: 700;
  line-height: 1;
}
.sf-step--done {
  background: var(--q-positive);
}

/* "To place your order" checklist under the Place order button. */
.sf-checklist {
  background: rgba(0, 0, 0, 0.03);
  border: 1px solid rgba(0, 0, 0, 0.08);
  padding: 8px 12px;
}
.sf-checklist__item {
  cursor: pointer;
  padding: 2px 0;
  color: var(--q-primary);
  &:hover .sf-checklist__text, &:focus-visible .sf-checklist__text {
    text-decoration: underline;
  }
  &:focus-visible { outline: none; }
}

/* Brief highlight on the section a checklist item points to. */
.sf-flash {
  animation: sf-flash 1.6s ease-out;
  border-radius: 4px;
}
@keyframes sf-flash {
  0%, 40% { box-shadow: 0 0 0 3px rgba(242, 140, 40, 0.75); background-color: rgba(242, 140, 40, 0.12); }
  100% { box-shadow: 0 0 0 3px rgba(242, 140, 40, 0); background-color: transparent; }
}
body.body--dark .sf-checklist {
  background: rgba(255, 255, 255, 0.04);
  border-color: rgba(255, 255, 255, 0.12);
}

.sf-address-option {
  border: 1px solid rgba(0, 0, 0, 0.16);
  transition: border-color 0.15s ease, background 0.15s ease;
}

// Let a store's address wrap onto a few readable lines instead of one long strip.
.sf-store-tooltip {
  max-width: 260px;
}
.sf-address-option--active {
  border-color: var(--q-primary);
  background: rgba(0, 0, 0, 0.02);
}
body.body--dark .sf-address-option {
  border-color: rgba(255, 255, 255, 0.22);
}
body.body--dark .sf-address-option--active {
  background: rgba(255, 255, 255, 0.05);
}

.sf-payment-option {
  border: 1px solid rgba(0, 0, 0, 0.16);
  transition: border-color 0.15s ease, background 0.15s ease, box-shadow 0.15s ease;
}
.sf-payment-option:hover {
  border-color: var(--q-primary);
}
.sf-payment-option--active {
  border-color: var(--q-primary);
  background: rgba(0, 0, 0, 0.02);
  box-shadow: inset 0 0 0 1px var(--q-primary);
}
.sf-payment-icon {
  background: rgba(0, 0, 0, 0.05);
  color: var(--q-primary);
}
body.body--dark .sf-payment-option {
  border-color: rgba(255, 255, 255, 0.22);
}
body.body--dark .sf-payment-option--active {
  background: rgba(255, 255, 255, 0.05);
}
body.body--dark .sf-payment-icon {
  background: rgba(255, 255, 255, 0.08);
}

.sf-square-card {
  border: 1px solid rgba(0, 0, 0, 0.16);
  border-radius: 6px;
  padding: 8px 12px;
  min-height: 44px;
}
body.body--dark .sf-square-card {
  border-color: rgba(255, 255, 255, 0.22);
}

.confirm-card {
  max-width: 640px;
}
.sf-txn-id {
  font-family: 'Roboto Mono', monospace;
  word-break: break-all;
}
.sf-partner-chip {
  background: rgba(0, 0, 0, 0.05);
}
body.body--dark .sf-partner-chip {
  background: rgba(255, 255, 255, 0.08);
}

.summary-card {
  position: sticky;
  top: 88px;
}

// ---- Backorder (WO-86) ----
.sf-badge--backorder {
  background: var(--sf-badge-hot);
}
.sf-backorder-note {
  background: rgba(249, 115, 22, 0.08);
  border: 1px solid rgba(249, 115, 22, 0.28);
  border-radius: var(--sf-radius, 4px);
  padding: 8px 10px;
  color: #b45309;

  .q-icon {
    color: var(--sf-badge-hot);
  }
}
.sf-backorder-banner {
  background: rgba(249, 115, 22, 0.1);
  color: #b45309;
}
body.body--dark .sf-backorder-note,
body.body--dark .sf-backorder-banner {
  color: #fdba74;
}
</style>
