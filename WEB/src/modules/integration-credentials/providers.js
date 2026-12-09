/*
 * Catalogue for the Integrations hub. Each entry drives the left-hand nav list (icon + label, grouped by
 * category) and the right-hand panel. `kind` selects which panel renders:
 *   - 'credential' (default): typed secret CRUD for a Credentials_* table (fields drive the form).
 *   - 'storage': the file-storage provider settings panel.
 *   - 'smtp': the SMTP sending-accounts panel.
 * `key` is the API route slug for credential items (`/api/integration-credentials/{key}`).
 * `pricing` ('free' | 'paid') and `website` (official console/developer URL for sign-up + API-credential
 * generation) are attached below via INTEGRATION_META and drive the badge + external link in the panel title.
 */

// Shared optional fee field for the payment gateways: a percentage of the order total added to the amount
// the customer pays at checkout when that gateway is used. `type: 'percent'` renders a numeric input.
const TRANSACTION_FEE_FIELD = {
  key: 'transactionFeePercent',
  label: 'Transaction fee (%)',
  type: 'percent',
  placeholder: 'e.g. 4',
  hints: ['Charged as a percent of the order total and added to what the customer pays at checkout when this gateway is used. Leave blank for no fee.']
}

// UPS service codes (ups-shipping-requirements.md §3.2); shared by the allowed and FFL service pickers.
const UPS_SERVICE_OPTIONS = [
  { label: '03 — Ground', value: '03' },
  { label: '12 — 3 Day Select', value: '12' },
  { label: '02 — 2nd Day Air', value: '02' },
  { label: '59 — 2nd Day Air AM', value: '59' },
  { label: '13 — Next Day Air Saver', value: '13' },
  { label: '01 — Next Day Air', value: '01' },
  { label: '14 — Next Day Air Early AM', value: '14' },
  { label: '65 — UPS Saver', value: '65' },
  { label: '11 — UPS Standard (Canada / Mexico)', value: '11' },
  { label: '07 — Worldwide Express', value: '07' },
  { label: '08 — Worldwide Expedited', value: '08' },
  { label: '54 — Worldwide Express Plus', value: '54' },
  { label: '96 — Worldwide Express Freight', value: '96' }
]

// FedEx REST service types (fedex-shipping-requirements.md §3.2); shared by the allowed and FFL pickers.
const FEDEX_SERVICE_OPTIONS = [
  { label: 'Ground', value: 'FEDEX_GROUND' },
  { label: 'Ground Home Delivery', value: 'GROUND_HOME_DELIVERY' },
  { label: 'Express Saver', value: 'FEDEX_EXPRESS_SAVER' },
  { label: '2 Day', value: 'FEDEX_2_DAY' },
  { label: '2 Day AM', value: 'FEDEX_2_DAY_AM' },
  { label: 'Standard Overnight', value: 'STANDARD_OVERNIGHT' },
  { label: 'Priority Overnight', value: 'PRIORITY_OVERNIGHT' },
  { label: 'First Overnight', value: 'FIRST_OVERNIGHT' },
  { label: 'Smart Post (Ground Economy)', value: 'SMART_POST' },
  { label: 'Distance Deferred', value: 'FEDEX_DISTANCE_DEFERRED' },
  { label: 'Next Day - Early Morning', value: 'FEDEX_NEXT_DAY_EARLY_MORNING' },
  { label: 'Next Day - Mid Morning', value: 'FEDEX_NEXT_DAY_MID_MORNING' },
  { label: 'Next Day - Afternoon', value: 'FEDEX_NEXT_DAY_AFTERNOON' },
  { label: 'Next Day - End of Day', value: 'FEDEX_NEXT_DAY_END_OF_DAY' },
  { label: 'International Economy', value: 'INTERNATIONAL_ECONOMY' },
  { label: 'International Priority', value: 'INTERNATIONAL_PRIORITY' },
  { label: 'International Priority (FEDEX_INTERNATIONAL_PRIORITY)', value: 'FEDEX_INTERNATIONAL_PRIORITY' },
  { label: 'International Priority Express', value: 'FEDEX_INTERNATIONAL_PRIORITY_EXPRESS' },
  { label: 'International First', value: 'INTERNATIONAL_FIRST' },
  { label: 'International Connect Plus', value: 'FEDEX_INTERNATIONAL_CONNECT_PLUS' },
  { label: 'Europe First International Priority', value: 'EUROPE_FIRST_INTERNATIONAL_PRIORITY' },
  { label: '1 Day Freight', value: 'FEDEX_1_DAY_FREIGHT' },
  { label: '2 Day Freight', value: 'FEDEX_2_DAY_FREIGHT' },
  { label: '3 Day Freight', value: 'FEDEX_3_DAY_FREIGHT' },
  { label: 'First Overnight Freight', value: 'FIRST_OVERNIGHT_FREIGHT' },
  { label: 'First Freight', value: 'FEDEX_FIRST_FREIGHT' },
  { label: 'Next Day Freight', value: 'FEDEX_NEXT_DAY_FREIGHT' },
  { label: 'Freight Priority', value: 'FEDEX_FREIGHT_PRIORITY' },
  { label: 'Freight Economy', value: 'FEDEX_FREIGHT_ECONOMY' },
  { label: 'International Economy Freight', value: 'INTERNATIONAL_ECONOMY_FREIGHT' },
  { label: 'International Priority Freight', value: 'INTERNATIONAL_PRIORITY_FREIGHT' },
  { label: 'Same Day', value: 'SAME_DAY' },
  { label: 'Same Day City', value: 'SAME_DAY_CITY' }
]

// PHP "Default Order Status": the status an order is placed in once its payment is approved.
const ORDER_STATUS_OPTIONS = [
  { label: 'Pending', value: 'Pending' },
  { label: 'Processing', value: 'Processing' },
  { label: 'Backorder', value: 'Backorder' },
  { label: 'Shipped', value: 'Shipped' },
  { label: 'Cancelled', value: 'Cancelled' }
]
const ORDER_STATUS_HINT = 'Status of an order whose payment was approved. Cancelled only sets the status: the payment is kept and stock is not returned until you refund the order.'

// PHP "Transaction Type": Checkout charges at once, Delayed authorizes and is captured later.
const TRANSACTION_TYPE_OPTIONS = [
  { label: 'Checkout', value: 'AuthCapture' },
  { label: 'Delayed', value: 'AuthOnly' }
]

// The settings every PHP payment method has (PO, Affirm, Hosted PCI, FortisPay, CardPointe).
const methodFields = (displayName, { transactionType = true } = {}) => [
  { key: 'displayName', label: 'Display name', col: 'half', prefill: displayName, hints: ['What the buyer sees at checkout.'] },
  { key: 'sortOrder', label: 'Sort order', type: 'number', col: 'half', prefill: 0, hints: ['Lower shows first; methods without one count as 0.'] },
  ...(transactionType
    ? [{
        key: 'transactionType',
        label: 'Transaction type',
        type: 'select',
        col: 'half',
        prefill: 'AuthCapture',
        options: [
          ...TRANSACTION_TYPE_OPTIONS
        ]
      }]
    : []),
  {
    key: 'defaultOrderStatus',
    label: 'Default order status',
    type: 'select',
    col: 'half',
    prefill: 'Pending',
    options: ORDER_STATUS_OPTIONS,
    hints: [ORDER_STATUS_HINT]
  },
  { key: 'minOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
  { key: 'maxOrderAmount', label: 'Maximum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No maximum' },
  {
    key: 'allowedCustomerGroupIds',
    label: 'Allowed customer groups',
    type: 'multiselect',
    optionsSource: 'customerGroups',
    allOption: 'All customers (guests included)',
    hints: ['Pick "All customers", or only the groups that may use this method. Guests are in no group.']
  },
  { ...TRANSACTION_FEE_FIELD, col: 'half' }
]

const ROUTER_BASE = (process.env.VUE_ROUTER_BASE || '/').replace(/[/]$/, '')
const TAX_PAGE = ROUTER_BASE + '/tax'
const LOG_PAGE = ROUTER_BASE + '/logs'

export const INTEGRATIONS = [
  // ---- Payments ----
  {
    key: 'stripe', kind: 'credential', label: 'Stripe', category: 'Payments', icon: 'o_credit_card',
    description: 'Cards, wallets and more via Stripe (redirect Checkout).',
    drawerWidth: 820,
    fields: [
      { key: 'publishableKey', label: 'Publishable Key', placeholder: 'pk_live_…' },
      { key: 'secretKey', label: 'Secret Key', secret: true, required: true, placeholder: 'sk_live_…' },
      {
        key: 'returnUrl', label: 'Return URL', required: true,
        prefill: '{origin}/shop/checkout',
        placeholder: 'https://your-store.com/shop/checkout',
        hints: ['Storefront page Stripe returns buyers to after payment — the base URL is prefilled; edit the route as needed.']
      },
      // PHP parity: the legacy Stripe method settings.
      {
        key: 'transactionType',
        label: 'Transaction type',
        type: 'select',
        col: 'half',
        prefill: 'AuthCapture',
        options: [
          ...TRANSACTION_TYPE_OPTIONS
        ],
        hints: ['Checkout charges the card at once. Delayed only holds the funds; capture it later with "Charge". Stripe releases uncaptured holds after 7 days.']
      },
      {
        key: 'defaultOrderStatus',
        label: 'Default order status',
        type: 'select',
        col: 'half',
        prefill: 'Pending',
        options: ORDER_STATUS_OPTIONS,
        hints: [ORDER_STATUS_HINT]
      },
      { key: 'minOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
      { key: 'maxOrderAmount', label: 'Maximum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No maximum' },
      {
        key: 'acceptedCardTypes',
        label: 'Accepted card types',
        type: 'multiselect',
        options: [
          { label: 'Visa', value: 'Visa' },
          { label: 'Mastercard', value: 'MasterCard' },
          { label: 'American Express', value: 'AmericanExpress' },
          { label: 'Discover', value: 'Discover' },
          { label: 'JCB', value: 'JCB' },
          { label: 'Diners Club', value: 'DinersClub' },
          { label: 'UnionPay', value: 'UnionPay' }
        ],
        hints: ['Leave empty to accept every card. Stripe can\'t hide brands on its page, so a card of another brand is released straight away (not charged) and the buyer asked for a different card.']
      },
      {
        key: 'allowedCustomerGroupIds',
        label: 'Allowed customer groups',
        type: 'multiselect',
        optionsSource: 'customerGroups',
        allOption: 'All customers (guests included)',
        hints: ['Pick "All customers", or only the groups that may use this method. Guests are in no group.']
      },
      {
        key: 'sortOrder',
        label: 'Sort order',
        type: 'number',
        col: 'half',
        prefill: 0,
        hints: ['Position among the payment methods at checkout. Lower shows first; the other methods count as 0.']
      },
      { ...TRANSACTION_FEE_FIELD, col: 'half' },
      { key: 'customerProfilesEnabled', label: 'Save customer profiles for signed-in customers', type: 'toggle', hints: ['Creates a Stripe Customer and saves the card to it; the Stripe customer ID is kept on the payment.'] }
    ]
  },
  {
    key: 'paypal', kind: 'credential', label: 'PayPal', category: 'Payments', icon: 'o_account_balance_wallet',
    description: 'PayPal Express Checkout. Use the REST app keys (Client ID + Secret), or the classic API username, password and signature from the old site. Test Mode = the Sandbox environment switch above.',
    drawerWidth: 820,
    fields: [
      {
        key: 'baseUrl',
        label: 'REST base URL',
        placeholder: 'Empty = picked from Sandbox / Production',
        hints: ['Sandbox: https://api-m.sandbox.paypal.com', 'Live: https://api-m.paypal.com', 'Only for the REST keys; leave empty to follow the environment switch.']
      },
      { key: 'clientId', label: 'Client ID (REST)', col: 'half' },
      { key: 'secretKey', label: 'Secret (REST)', secret: true, col: 'half' },
      // PHP parity ("PayPal Express"): the classic NVP API credentials, used when the REST keys are empty.
      { key: 'apiUsername', label: 'API Username (classic)', col: 'half', hints: ['PayPal → Account Settings → API access → NVP/SOAP API credentials.'] },
      { key: 'apiPassword', label: 'API Password (classic)', secret: true, writeOnly: true, col: 'half' },
      { key: 'apiSignature', label: 'API Signature (classic)', secret: true, writeOnly: true, hints: ['Write-only: shown masked; leave blank to keep the stored value.'] },
      {
        key: 'returnUrl', label: 'Return URL', required: true,
        prefill: '{origin}/shop/checkout',
        placeholder: 'https://your-store.com/shop/checkout',
        hints: ['Storefront page PayPal returns buyers to after approving payment — the base URL is prefilled; edit the route as needed.']
      },
      { key: 'brandName', label: 'Store name shown in PayPal', col: 'half', hints: ['The business name buyers see on PayPal\'s checkout page (up to 127 characters).'] },
      {
        key: 'defaultOrderStatus',
        label: 'Default order status',
        type: 'select',
        col: 'half',
        prefill: 'Pending',
        options: ORDER_STATUS_OPTIONS,
        hints: [ORDER_STATUS_HINT]
      },
      { key: 'minOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
      { key: 'maxOrderAmount', label: 'Maximum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No maximum' },
      {
        key: 'allowedCustomerGroupIds',
        label: 'Allowed customer groups',
        type: 'multiselect',
        optionsSource: 'customerGroups',
        allOption: 'All customers (guests included)',
        hints: ['Pick "All customers", or only the groups that may use this method. Guests are in no group.']
      },
      {
        key: 'sortOrder',
        label: 'Sort order',
        type: 'number',
        col: 'half',
        prefill: 0,
        hints: ['Position among the payment methods at checkout. Lower shows first; methods without one count as 0.']
      },
      { ...TRANSACTION_FEE_FIELD, col: 'half' }
    ]
  },
  {
    key: 'razorpay', kind: 'credential', label: 'Razorpay', category: 'Payments', icon: 'o_payments',
    description: 'Razorpay payments.',
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://api.razorpay.com/v1',
        hints: ['Live and test share one host — the key prefix (rzp_test_/rzp_live_) decides the mode.']
      },
      { key: 'keyId', label: 'Key ID', required: true, placeholder: 'rzp_live_…' },
      { key: 'keySecret', label: 'Key Secret', secret: true, required: true },
      TRANSACTION_FEE_FIELD
    ]
  },
  {
    key: 'square', kind: 'credential', label: 'Square', category: 'Payments', icon: 'o_qr_code_2',
    description: 'Square payments (on-site card entry via the Web Payments SDK). Mode = the Sandbox / Production switch above.',
    drawerWidth: 820,
    // PHP parity "View Locations": checks the token and lists the account's locations (copy the Location ID).
    testable: true,
    testLabel: 'View locations',
    fields: [
      { key: 'displayName', label: 'Display name', col: 'half', placeholder: 'Square', prefill: 'Credit Card', hints: ['What the buyer sees at checkout.'] },
      {
        key: 'sortOrder',
        label: 'Sort order',
        type: 'number',
        col: 'half',
        prefill: 0,
        hints: ['Position among the payment methods at checkout. Lower shows first; methods without one count as 0.']
      },
      {
        key: 'baseUrl',
        label: 'Base URL',
        placeholder: 'Empty = picked from Mode (Sandbox / Production)',
        hints: ['Sandbox: https://connect.squareupsandbox.com/v2', 'Live: https://connect.squareup.com/v2']
      },
      {
        key: 'applicationId', label: 'Application ID', col: 'half', placeholder: 'sandbox-sq0idb-… / sq0idp-…',
        hints: ['The Square app that issued the tokens. The storefront card field (Web Payments SDK) uses it too.']
      },
      {
        key: 'applicationSecret', label: 'Application Secret', secret: true, col: 'half',
        hints: ['That app\'s OAuth secret: needed to renew the access token with the refresh token.']
      },
      // PHP parity: "Authenticate to Sandbox / Production" (Square OAuth). Square issues the access + refresh tokens
      // to the redirect URL registered on the Square app; enter them below with their expiry.
      {
        key: 'squareAuth',
        type: 'links',
        label: 'Authenticate your Square account (needs the Application ID above)',
        links: [
          { label: 'Authenticate to Sandbox', href: 'https://connect.squareupsandbox.com/oauth2/authorize?client_id={applicationId}&scope=PAYMENTS_WRITE+PAYMENTS_WRITE_ADDITIONAL_RECIPIENTS+MERCHANT_PROFILE_READ' },
          { label: 'Authenticate to Production', href: 'https://connect.squareup.com/oauth2/authorize?client_id={applicationId}&scope=PAYMENTS_WRITE+PAYMENTS_WRITE_ADDITIONAL_RECIPIENTS+MERCHANT_PROFILE_READ' }
        ]
      },
      { key: 'accessToken', label: 'Access Token', secret: true, required: true, col: 'half' },
      { key: 'refreshToken', label: 'Refresh Token', secret: true, writeOnly: true, col: 'half', hints: ['With the Application ID + Secret, the access token is renewed automatically before it expires.'] },
      { key: 'accessTokenExpiresAtUtc', label: 'Token expires at (UTC)', type: 'datetime', col: 'half', hints: ['Renewed (and updated here) automatically. Empty = a personal access token that does not expire.'] },
      {
        key: 'locationId', label: 'Location ID', col: 'half', placeholder: 'e.g. L1A2B3C4D5E6F',
        hints: ['The Square location payments are taken at. Save, then use "View locations" in the list to find it.']
      },
      {
        key: 'transactionType',
        label: 'Transaction type',
        type: 'select',
        col: 'half',
        prefill: 'AuthCapture',
        options: [
          ...TRANSACTION_TYPE_OPTIONS
        ],
        hints: ['Checkout charges the card at once. Delayed only holds the funds; capture it later with "Charge". Square releases uncaptured holds after 7 days.']
      },
      {
        key: 'defaultOrderStatus',
        label: 'Default order status',
        type: 'select',
        col: 'half',
        prefill: 'Pending',
        options: ORDER_STATUS_OPTIONS,
        hints: [ORDER_STATUS_HINT]
      },
      { key: 'minOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
      { key: 'maxOrderAmount', label: 'Maximum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No maximum' },
      {
        key: 'allowedCustomerGroupIds',
        label: 'Allowed customer groups',
        type: 'multiselect',
        optionsSource: 'customerGroups',
        allOption: 'All customers (guests included)',
        hints: ['Pick "All customers", or only the groups that may use this method. Guests are in no group.']
      },
      { ...TRANSACTION_FEE_FIELD, col: 'half' }
    ]
  },
  {
    key: 'authorizenet', kind: 'credential', label: 'Authorize.Net', category: 'Payments', icon: 'o_credit_score',
    description: 'Authorize.Net card gateway (Accept.js). Add one row per environment (sandbox and production) — each keeps its own keys and settings.',
    // Test button: authenticateTestRequest with the saved row (AN-41).
    testable: true,
    testLabel: 'Test connection',
    drawerWidth: 820,
    fields: [
      {
        key: 'baseUrl',
        label: 'Endpoint URL',
        required: true,
        placeholder: 'https://apitest.authorize.net/xml/v1/request.api',
        hints: [
          'Sandbox: https://apitest.authorize.net/xml/v1/request.api',
          'Production: https://api.authorize.net/xml/v1/request.api',
          'Set Environment to match: it also picks the sandbox or live Accept.js library on the storefront.'
        ]
      },
      { key: 'applicationLoginId', label: 'API Login ID', required: true, col: 'half' },
      {
        key: 'publicClientKey',
        label: 'Public Client Key',
        required: true,
        col: 'half',
        hints: ['Not a secret: Accept.js uses it in the browser. Merchant Interface → Account → Settings → Manage Public Client Key.']
      },
      // Write-only (AN-40): never sent back to the browser; shown masked; blank keeps the stored key.
      { key: 'transactionKey', label: 'Transaction Key', secret: true, writeOnly: true, required: true, col: 'half' },
      {
        key: 'signatureKey',
        label: 'Signature Key',
        secret: true,
        writeOnly: true,
        col: 'half',
        hints: ['Only needed to verify webhooks.']
      },
      { key: 'displayName', label: 'Display name', col: 'half', placeholder: 'Credit Card', prefill: 'Credit Card', hints: ['What the buyer sees at checkout.'] },
      {
        key: 'sortOrder',
        label: 'Sort order',
        type: 'number',
        col: 'half',
        prefill: 0,
        hints: ['Position among the payment methods at checkout. Lower shows first; methods without one count as 0.']
      },
      {
        key: 'transactionType',
        label: 'Transaction type',
        type: 'select',
        col: 'half',
        prefill: 'AuthCapture',
        options: [
          ...TRANSACTION_TYPE_OPTIONS
        ],
        hints: ['Checkout charges the card at once. Delayed only holds the funds; capture it later with "Charge". Authorizations expire after 30 days.']
      },
      { key: 'minOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
      { key: 'maxOrderAmount', label: 'Maximum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No maximum' },
      {
        key: 'acceptedCardTypes',
        label: 'Accepted card types',
        type: 'multiselect',
        options: [
          { label: 'Visa', value: 'Visa' },
          { label: 'Mastercard', value: 'MasterCard' },
          { label: 'American Express', value: 'AmericanExpress' },
          { label: 'Discover', value: 'Discover' },
          { label: 'JCB', value: 'JCB' },
          { label: 'Diners Club', value: 'DinersClub' }
        ],
        hints: ['Leave empty to accept every card. A card of another brand is voided and the buyer asked for a different card.']
      },
      {
        key: 'allowedCustomerGroupIds',
        label: 'Allowed customer groups',
        type: 'multiselect',
        optionsSource: 'customerGroups',
        allOption: 'All customers (guests included)',
        hints: ['Pick "All customers", or only the groups that may use this method. Guests are in no group.']
      },
      {
        key: 'defaultOrderStatus',
        label: 'Default order status',
        type: 'select',
        col: 'half',
        prefill: 'Pending',
        options: ORDER_STATUS_OPTIONS,
        hints: [ORDER_STATUS_HINT, 'Orders held for fraud review always go to Payment Review.']
      },
      { ...TRANSACTION_FEE_FIELD, col: 'half' },
      { key: 'customerProfilesEnabled', label: 'Save customer profiles (CIM) for signed-in customers', type: 'toggle', hints: ['Stores the Authorize.Net customer and payment profile IDs on the payment.'] },
      { key: 'loggingEnabled', label: 'Log gateway calls', type: 'toggle', hints: ['Call type, amount, result codes, transaction ID and duration. The card nonce and keys are never logged.'] }
    ]
  },

  {
    key: 'purchaseorder', kind: 'credential', label: 'Purchase Order (PO)', category: 'Payments', icon: 'o_request_quote',
    description: 'The buyer enters a PO number and pays later. The order stays unpaid until you mark it paid.',
    drawerWidth: 820,
    noEnvironment: true,
    fields: methodFields('Purchase Order', { transactionType: false })
  },
  {
    key: 'affirm', kind: 'credential', label: 'Affirm', category: 'Payments', icon: 'o_calendar_month',
    description: 'Affirm financing: the buyer pays over time in Affirm\'s window.',
    drawerWidth: 820,
    fields: [
      { key: 'publicKey', label: 'Public API Key', required: true, col: 'half' },
      { key: 'privateKey', label: 'Private API Key', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'baseUrl', label: 'API Base URL', col: 'half', placeholder: 'Empty = picked from Environment', hints: ['Production: https://api.affirm.com', 'Testing: https://sandbox.affirm.com'] },
      { key: 'jsUrl', label: 'JS URL', col: 'half', placeholder: 'Empty = picked from Environment', hints: ['Production: https://cdn1.affirm.com/js/v2/affirm.js', 'Testing: https://cdn1-sandbox.affirm.com/js/v2/affirm.js'] },
      { key: 'confirmationUrl', label: 'Confirmation URL', col: 'half', placeholder: 'Empty = the checkout page', hints: ['Must open the storefront checkout page (/shop/checkout).'] },
      { key: 'cancelUrl', label: 'Cancel URL', col: 'half', placeholder: 'Empty = the checkout page' },
      { key: 'merchantName', label: 'Store Display Name', col: 'half' },
      ...methodFields('Affirm')
    ]
  },
  {
    key: 'hostedpci', kind: 'credential', label: 'Hosted PCI', category: 'Payments', icon: 'o_shield',
    description: 'Hosted PCI card gateway. The card is entered in Hosted PCI\'s frame.',
    drawerWidth: 820,
    fields: [
      { key: 'apiUser', label: 'API User', required: true, col: 'half' },
      { key: 'apiPassword', label: 'Password', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'baseUrl', label: 'API URL', required: true, col: 'half', placeholder: 'https://…hostedpci.com/', hints: ['The API host Hosted PCI gave you, without /iSynSApp.'] },
      { key: 'paymentProfile', label: 'Payment Profile', required: true, col: 'half' },
      { key: 'siteId', label: 'Site ID', required: true, col: 'half' },
      { key: 'location', label: 'Location', required: true, col: 'half' },
      {
        key: 'acceptedCardTypes',
        label: 'Accepted card types',
        type: 'multiselect',
        col: 'half',
        prefill: ['Visa', 'MasterCard', 'Amex', 'Discover'],
        options: [
          { label: 'Visa', value: 'Visa' },
          { label: 'Mastercard', value: 'MasterCard' },
          { label: 'American Express', value: 'Amex' },
          { label: 'Discover', value: 'Discover' }
        ]
      },
      ...methodFields('Credit Card')
    ]
  },
  {
    key: 'fortispay', kind: 'credential', label: 'FortisPay', category: 'Payments', icon: 'o_lock',
    description: 'FortisPay hosted pay form. The result is checked with FortisPay before the order is confirmed.',
    drawerWidth: 820,
    fields: [
      { key: 'locationId', label: 'Location ID', required: true, col: 'half' },
      { key: 'developerId', label: 'Developer ID', required: true, col: 'half' },
      { key: 'userId', label: 'User ID', required: true, col: 'half' },
      { key: 'apiKey', label: 'API Key', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'hashKey', label: 'Hash Key', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'baseUrl', label: 'API URL', required: true, col: 'half', placeholder: 'https://api.zeamster.com', hints: ['Without /v2. Sandbox: https://api.sandbox.zeamster.com'] },
      { key: 'stylesheetUrl', label: 'Stylesheet URL (full URL)', col: 'half', hints: ['Default: https://api.zeamster.com/css/payform.css'] },
      ...methodFields('Credit Card')
    ]
  },
  {
    key: 'cardpointe', kind: 'credential', label: 'CardPointe', category: 'Payments', icon: 'o_contactless',
    description: 'CardPointe (CardConnect) card gateway. Mode = the Sandbox / Production switch. The card is entered in CardPointe\'s frame.',
    testable: true,
    testLabel: 'Test credentials',
    drawerWidth: 820,
    fields: [
      { key: 'apiUsername', label: 'API Username', required: true, col: 'half' },
      { key: 'apiPassword', label: 'API Password', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'merchantId', label: 'MID', required: true, col: 'half' },
      { key: 'site', label: 'Site', required: true, col: 'half', placeholder: 'fts', hints: ['First part of the host: fts → https://fts.cardconnect.com (Sandbox adds -uat).'] },
      { key: 'customCss', label: 'Custom CSS', hints: ['Styles the hosted card field.'] },
      ...methodFields('Credit Card'),
      { key: 'loggingEnabled', label: 'Log gateway calls', type: 'toggle', col: 'half', hints: ['Result codes and references only, in the application log.'] },
      { key: 'links', label: 'Log', type: 'links', col: 'half', links: [{ label: 'View Log', href: LOG_PAGE }] }
    ]
  },

  // ---- Tax ----
  {
    key: 'taxjar', kind: 'credential', label: 'TaxJar', category: 'Tax', icon: 'o_receipt_long',
    description: 'TaxJar sales-tax API.',
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://api.sandbox.taxjar.com',
        hints: ['Sandbox: https://api.sandbox.taxjar.com', 'Live: https://api.taxjar.com']
      },
      { key: 'secretKey', label: 'API Token', secret: true, required: true }
    ]
  },
  {
    key: 'stripe-tax', kind: 'credential', label: 'Stripe Tax', category: 'Tax', icon: 'o_receipt',
    description: 'Stripe Tax calculation.',
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://api.stripe.com',
        hints: ['Live and test share one host — the key prefix (sk_test_/sk_live_) decides the mode.']
      },
      { key: 'publishableKey', label: 'Publishable Key', placeholder: 'pk_live_…' },
      { key: 'secretKey', label: 'Secret Key', secret: true, required: true, placeholder: 'sk_live_…' }
    ]
  },
  {
    key: 'avalara', kind: 'credential', label: 'Avalara', category: 'Tax', icon: 'o_fact_check',
    description: 'Avalara AvaTax account, used for Avalara tax (Tax → Avalara) and checkout address verification (Shipping → Verification). Document committing, logging, timeout and shipping tax code are set on Tax → Avalara.',
    drawerWidth: 820,
    testable: true,
    testLabel: 'Test Avalara settings',
    testOnSave: true,
    activeByDefault: true,
    // Environment is read-only, worked out from the Service URL (the API does the same).
    productionHost: 'rest.avatax.com',
    fields: [
      { key: 'accountId', label: 'Account Number', required: true, col: 'half' },
      { key: 'licenseKey', label: 'License Key', secret: true, writeOnly: true, required: true, col: 'half' },
      { key: 'companyCode', label: 'Company Code', required: true, col: 'half' },
      {
        key: 'baseUrl',
        label: 'Service URL',
        col: 'half',
        required: true,
        placeholder: 'https://sandbox-rest.avatax.com',
        hints: ['Sandbox: https://sandbox-rest.avatax.com', 'Live: https://rest.avatax.com']
      },
      {
        key: 'links',
        label: 'Document committing, logging, request timeout and shipping tax code',
        type: 'links',
        links: [
          { label: 'Tax → Avalara settings', href: TAX_PAGE + '?tab=avalara' },
          { label: 'View Log', href: TAX_PAGE + '?tab=log' }
        ]
      }
    ]
  },

  // ---- Shipping ----
  {
    key: 'fedex', kind: 'credential', label: 'FedEx', category: 'Shipping', icon: 'o_local_shipping',
    description: 'FedEx live rates (REST Rate API, OAuth2 client credentials).',
    // Test button: rates a 5 lb residential parcel 28270 → 10001 and shows the token status (FX-40).
    testable: true,
    drawerWidth: 820,
    // The Environment toggle is shown as the legacy "Test Mode" (on = sandbox); it picks the host when Base URL is blank.
    testModeToggle: true,
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL (optional)',
        placeholder: 'Blank = follows Test Mode',
        hints: ['Leave blank: Test Mode on uses https://apis-sandbox.fedex.com, off uses https://apis.fedex.com.', 'Create a project at developer.fedex.com with the Rate API.']
      },
      { key: 'apiKey', label: 'Client ID (API key)', required: true, col: 'half' },
      {
        key: 'apiSecret',
        label: 'Client Secret',
        secret: true,
        required: true,
        col: 'half',
        hints: ['The FedEx REST API signs in with Client ID + Secret.']
      },
      {
        key: 'meterNumber',
        label: 'Meter Number',
        col: 'half',
        hints: ['Old FedEx Web Services only. Not used by the current FedEx API; kept for reference.']
      },
      {
        key: 'password',
        label: 'Password',
        secret: true,
        col: 'half',
        hints: ['Old FedEx Web Services only. Not used by the current FedEx API; kept for reference.']
      },
      {
        key: 'accountNumber',
        label: 'Account Number',
        required: true,
        placeholder: 'FedEx account number',
        col: 'half',
        hints: ['The key and secret only authenticate you — FedEx rejects a rate request that names no account with a 403.']
      },
      { key: 'displayName', label: 'Display name', placeholder: 'FedEx', prefill: 'FedEx', col: 'half', hints: ['Options show as "<display name> - <service>".'] },
      {
        key: 'rateMode',
        label: 'Rate mode',
        type: 'select',
        prefill: 'ACCOUNT',
        col: 'half',
        options: [
          { label: 'Negotiated (account rates)', value: 'ACCOUNT' },
          { label: 'Published (list rates)', value: 'LIST' }
        ]
      },
      {
        key: 'pickupType',
        label: 'Pickup type',
        type: 'select',
        prefill: 'USE_SCHEDULED_PICKUP',
        col: 'half',
        options: [
          { label: 'Scheduled pickup', value: 'USE_SCHEDULED_PICKUP' },
          { label: 'Drop off at FedEx location', value: 'DROPOFF_AT_FEDEX_LOCATION' }
        ],
        hints: ['It changes the rate.']
      },
      {
        key: 'allowedServices',
        label: 'Allowed services',
        type: 'multiselect',
        requiredWhenActive: true,
        prefill: ['FEDEX_GROUND', 'GROUND_HOME_DELIVERY', 'FEDEX_EXPRESS_SAVER', 'FEDEX_2_DAY', 'STANDARD_OVERNIGHT', 'PRIORITY_OVERNIGHT'],
        options: FEDEX_SERVICE_OPTIONS,
        hints: ['At least one is required while active. Freight, Same Day, Europe-only and international services are off by default.']
      },
      {
        key: 'fflAllowedServices',
        label: 'FFL allowed services',
        type: 'multiselect',
        options: FEDEX_SERVICE_OPTIONS,
        hints: ['Optional. When set, a cart holding FFL items is offered only these (e.g. the overnight services). Empty = no extra filter. An FFL cart is always rated as non-residential (dealer).']
      },
      { key: 'handlingFee', label: 'Handling fee (USD)', type: 'number', min: 0, placeholder: '0.00', col: 'half', hints: ['Added to every FedEx option at checkout.'] },
      { key: 'minimumOrderAmount', label: 'Minimum order amount (USD)', type: 'number', min: 0, placeholder: 'No minimum', col: 'half' },
      {
        key: 'shipToScope',
        label: 'Ship to applicable countries',
        type: 'countryScope',
        countriesKey: 'shipToCountries',
        prefill: 'specific',
        col: 'half'
      },
      {
        key: 'shipToCountries',
        label: 'Ship to specific countries',
        type: 'countries',
        prefill: ['US'],
        showWhen: { key: 'shipToScope', value: 'specific' }
      },
      { key: 'defaultLengthIn', label: 'Default package length (in)', type: 'number', min: 0, placeholder: 'e.g. 11', col: 'third' },
      { key: 'defaultWidthIn', label: 'Default package width (in)', type: 'number', min: 0, placeholder: 'e.g. 11', col: 'third' },
      { key: 'defaultHeightIn', label: 'Default package height (in)', type: 'number', min: 0, placeholder: 'e.g. 11', col: 'third', hints: ['Used when a product has no dimensions. Blank: no dimensions sent.'] },
      { key: 'sendPackageInfo', label: 'Send package dimensions (one package per unit)', type: 'toggle', col: 'half', hints: ['Uses each product\'s weight and dimensions, so dimensional weight is right.'] },
      { key: 'loggingEnabled', label: 'Log FedEx requests and responses', type: 'toggle', col: 'half', hints: ['Tokens and secrets are never logged.'] }
    ]
  },
  {
    key: 'dhl', kind: 'credential', label: 'DHL Express', category: 'Shipping', icon: 'o_local_shipping',
    description: 'DHL Express rates and labels.',
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://express.api.dhl.com/mydhlapi/test',
        hints: ['Test: https://express.api.dhl.com/mydhlapi/test', 'Live: https://express.api.dhl.com/mydhlapi']
      },
      { key: 'apiKey', label: 'API Key', required: true },
      { key: 'apiSecret', label: 'API Secret', secret: true, required: true },
      {
        key: 'accountNumber',
        label: 'Account Number',
        placeholder: 'DHL Express account number',
        hints: ['Optional — without it MyDHL quotes generic products rather than your negotiated rates.']
      }
    ]
  },
  {
    key: 'usps', kind: 'credential', label: 'USPS', category: 'Shipping', icon: 'o_markunread_mailbox',
    description: 'USPS domestic + international rates (USPS REST APIs, OAuth2). Also prices the Custom method\'s "International Shipping".',
    // Test button: rates a 2 lb parcel 28270 → 10001 and → Canada with the saved row (US-40).
    testable: true,
    // Many settings: open wider than the default 460px drawer (remembered separately from other forms).
    drawerWidth: 820,
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://apis-tem.usps.com',
        hints: ['Test (TEM): https://apis-tem.usps.com', 'Live: https://apis.usps.com', 'HTTPS only. The old Web Tools USERID does not work — create an app on developers.usps.com.']
      },
      {
        key: 'consumerKey',
        label: 'Consumer Key (API User)',
        required: true,
        col: 'half',
        hints: ['Replaces the old Web Tools "API User" (USERID), which USPS retired on January 25, 2026.']
      },
      { key: 'consumerSecret', label: 'Consumer Secret', secret: true, required: true, col: 'half' },
      { key: 'displayName', label: 'Display name', col: 'half', placeholder: 'USPS', prefill: 'USPS', hints: ['Options show as "<display name> - <service>".'] },
      {
        key: 'priceType',
        col: 'half',
        label: 'Price type',
        type: 'select',
        prefill: 'RETAIL',
        options: [
          { label: 'Retail', value: 'RETAIL' },
          { label: 'Commercial', value: 'COMMERCIAL' }
        ],
        hints: ['Commercial needs a USPS business account.']
      },
      {
        key: 'allowedDomesticServices',
        label: 'Allowed domestic services',
        type: 'multiselect',
        requiredWhenActive: true,
        prefill: ['USPS_GROUND_ADVANTAGE', 'PRIORITY_MAIL', 'PRIORITY_MAIL_EXPRESS'],
        options: [
          // PHP USPS::getClassCodes (48 legacy Web Tools services) in its order, then the REST-only classes. The API
          // (UspsMailClasses.DomesticServices) maps each to a REST mail class + rate indicator; greyed ones have no rate.
          { label: 'First-Class Mail (now Ground Advantage)', value: 'FIRST-CLASS_MAIL' },
          { label: 'Priority Mail', value: 'PRIORITY_MAIL' },
          { label: 'Priority Mail Express: Hold For Pickup', value: 'PRIORITY_MAIL_EXPRESS:PA:HFP' },
          { label: 'Priority Mail Express', value: 'PRIORITY_MAIL_EXPRESS' },
          { label: 'Standard Post (now Ground Advantage)', value: 'STANDARD_POST' },
          { label: 'Media Mail', value: 'MEDIA_MAIL' },
          { label: 'Library Mail', value: 'LIBRARY_MAIL' },
          { label: 'Priority Mail Express: Flat Rate Envelope', value: 'PRIORITY_MAIL_EXPRESS:E4' },
          { label: 'First-Class Mail: Large Postcards (letter mail, not priced for parcels)', value: 'FIRST-CLASS_MAIL:POSTCARD', disable: true },
          { label: 'Priority Mail: Flat Rate Envelope', value: 'PRIORITY_MAIL:FE' },
          { label: 'Priority Mail: Medium Flat Rate Box', value: 'PRIORITY_MAIL:FB' },
          { label: 'Priority Mail: Large Flat Rate Box', value: 'PRIORITY_MAIL:PL' },
          { label: 'Priority Mail Express: Sunday/Holiday Delivery (Sunday/Holiday not priced yet)', value: 'PRIORITY_MAIL_EXPRESS:PA:SUNDAY', disable: true },
          { label: 'Priority Mail Express: Sunday/Holiday Delivery Flat Rate Envelope (Sunday/Holiday not priced yet)', value: 'PRIORITY_MAIL_EXPRESS:E4:SUNDAY', disable: true },
          { label: 'Priority Mail Express: Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL_EXPRESS:E4:HFP' },
          { label: 'Priority Mail: Small Flat Rate Box', value: 'PRIORITY_MAIL:FS' },
          { label: 'Priority Mail: Padded Flat Rate Envelope', value: 'PRIORITY_MAIL:FP' },
          { label: 'Priority Mail Express: Legal Flat Rate Envelope', value: 'PRIORITY_MAIL_EXPRESS:E6' },
          { label: 'Priority Mail Express: Legal Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL_EXPRESS:E6:HFP' },
          { label: 'Priority Mail Express: Sunday/Holiday Delivery Legal Flat Rate Envelope (Sunday/Holiday not priced yet)', value: 'PRIORITY_MAIL_EXPRESS:E6:SUNDAY', disable: true },
          { label: 'Priority Mail: Hold For Pickup', value: 'PRIORITY_MAIL:SP:HFP' },
          { label: 'Priority Mail: Large Flat Rate Box Hold For Pickup', value: 'PRIORITY_MAIL:PL:HFP' },
          { label: 'Priority Mail: Medium Flat Rate Box Hold For Pickup', value: 'PRIORITY_MAIL:FB:HFP' },
          { label: 'Priority Mail: Small Flat Rate Box Hold For Pickup', value: 'PRIORITY_MAIL:FS:HFP' },
          { label: 'Priority Mail: Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FE:HFP' },
          { label: 'Priority Mail: Gift Card Flat Rate Envelope', value: 'PRIORITY_MAIL:FE:GIFTCARD' },
          { label: 'Priority Mail: Gift Card Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FE:GIFTCARD_HFP' },
          { label: 'Priority Mail: Window Flat Rate Envelope', value: 'PRIORITY_MAIL:FE:WINDOW' },
          { label: 'Priority Mail: Window Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FE:WINDOW_HFP' },
          { label: 'Priority Mail: Small Flat Rate Envelope', value: 'PRIORITY_MAIL:FE:SMALL' },
          { label: 'Priority Mail: Small Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FE:SMALL_HFP' },
          { label: 'Priority Mail: Legal Flat Rate Envelope', value: 'PRIORITY_MAIL:FA' },
          { label: 'Priority Mail: Legal Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FA:HFP' },
          { label: 'Priority Mail: Padded Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL:FP:HFP' },
          { label: 'Priority Mail: Regional Rate Box A (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_A', disable: true },
          { label: 'Priority Mail: Regional Rate Box A Hold For Pickup (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_A:HFP', disable: true },
          { label: 'Priority Mail: Regional Rate Box B (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_B', disable: true },
          { label: 'Priority Mail: Regional Rate Box B Hold For Pickup (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_B:HFP', disable: true },
          { label: 'First-Class: Package Service Hold For Pickup (now Ground Advantage)', value: 'FIRST-CLASS_PACKAGE_SERVICE:SP:HFP' },
          { label: 'Priority Mail Express: Flat Rate Boxes (no longer sold by USPS)', value: 'PRIORITY_MAIL_EXPRESS:BOXES', disable: true },
          { label: 'Priority Mail Express: Flat Rate Boxes Hold For Pickup (no longer sold by USPS)', value: 'PRIORITY_MAIL_EXPRESS:BOXES:HFP', disable: true },
          { label: 'Priority Mail Express: Sunday/Holiday Delivery Flat Rate Boxes (Sunday/Holiday not priced yet)', value: 'PRIORITY_MAIL_EXPRESS:BOXES:SUNDAY', disable: true },
          { label: 'Priority Mail: Regional Rate Box C (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_C', disable: true },
          { label: 'Priority Mail: Regional Rate Box C Hold For Pickup (no longer sold by USPS)', value: 'PRIORITY_MAIL:REGIONAL_C:HFP', disable: true },
          { label: 'First-Class: Package Service (now Ground Advantage)', value: 'FIRST-CLASS_PACKAGE_SERVICE' },
          { label: 'Priority Mail Express: Padded Flat Rate Envelope', value: 'PRIORITY_MAIL_EXPRESS:FP' },
          { label: 'Priority Mail Express: Padded Flat Rate Envelope Hold For Pickup', value: 'PRIORITY_MAIL_EXPRESS:FP:HFP' },
          { label: 'Priority Mail Express: Sunday/Holiday Delivery Padded Flat Rate Envelope (Sunday/Holiday not priced yet)', value: 'PRIORITY_MAIL_EXPRESS:FP:SUNDAY', disable: true },
          { label: 'USPS Ground Advantage', value: 'USPS_GROUND_ADVANTAGE' },
          { label: 'Parcel Select', value: 'PARCEL_SELECT' },
          { label: 'Bound Printed Matter', value: 'BOUND_PRINTED_MATTER' }
        ],
        hints: ['At least one is required while active. Hold For Pickup costs the same as delivery; the Gift Card, Window and Small envelopes cost the same as the Flat Rate Envelope. Greyed services cannot be priced by USPS today.']
      },
      {
        key: 'allowedInternationalServices',
        label: 'Allowed international services',
        type: 'multiselect',
        prefill: ['PRIORITY_MAIL_INTERNATIONAL', 'PRIORITY_MAIL_EXPRESS_INTERNATIONAL', 'FIRST-CLASS_PACKAGE_INTERNATIONAL_SERVICE'],
        options: [
          { label: 'Priority Mail International', value: 'PRIORITY_MAIL_INTERNATIONAL' },
          { label: 'Priority Mail Express International', value: 'PRIORITY_MAIL_EXPRESS_INTERNATIONAL' },
          { label: 'First-Class Package International', value: 'FIRST-CLASS_PACKAGE_INTERNATIONAL_SERVICE' }
        ],
        hints: ['The Custom method charges the cheapest of these for non-US orders.']
      },
      { key: 'handlingFee', label: 'Handling fee (USD)', col: 'half', type: 'number', min: 0, placeholder: '0.00', hints: ['Added to every USPS option at checkout.'] },
      { key: 'minimumOrderAmount', label: 'Minimum order amount (USD)', col: 'half', type: 'number', min: 0, placeholder: 'No minimum' },
      {
        key: 'shipToScope',
        label: 'Ship to applicable countries',
        type: 'countryScope',
        countriesKey: 'shipToCountries',
        prefill: 'specific',
        col: 'half'
      },
      {
        key: 'shipToCountries',
        label: 'Ship to specific countries',
        type: 'countries',
        prefill: ['US'],
        showWhen: { key: 'shipToScope', value: 'specific' },
        hints: ['Keep it to United States to leave international orders to the Custom method.']
      },
      { key: 'defaultLengthIn', label: 'Default package length (in)', col: 'third', type: 'number', min: 0, placeholder: '12' },
      { key: 'defaultWidthIn', label: 'Default package width (in)', col: 'third', type: 'number', min: 0, placeholder: '9' },
      { key: 'defaultHeightIn', label: 'Default package height (in)', col: 'third', type: 'number', min: 0, placeholder: '6', hints: ['Used when the cart has no dimensions. Blank: 12 × 9 × 6 domestic, 15 × 15 × 15 international.'] },
      { key: 'loggingEnabled', label: 'Log USPS requests and responses', type: 'toggle', hints: ['Tokens and secrets are never logged.'] }
    ]
  },
  {
    key: 'ups', kind: 'credential', label: 'UPS', category: 'Shipping', icon: 'o_local_shipping',
    description: 'UPS live rates (Rating API, OAuth2 client credentials with HK Parts\' own UPS app).',
    // Test button: rates a 5 lb residential parcel 28270 → 10001 and shows the token status (UP-40/41).
    testable: true,
    drawerWidth: 820,
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://wwwcie.ups.com',
        hints: ['Test (CIE): https://wwwcie.ups.com', 'Live: https://onlinetools.ups.com', 'Create the app at developer.ups.com with the OAuth (Client Credentials) and Rating products.']
      },
      { key: 'clientId', label: 'Client ID', required: true, col: 'half' },
      { key: 'clientSecret', label: 'Client Secret', secret: true, required: true, col: 'half' },
      { key: 'merchantId', label: 'Shipper (account) number', placeholder: 'UPS account / shipper number', col: 'half', hints: ['Sent as ShipperNumber and the bill-shipper account. Required for negotiated rates.'] },
      { key: 'apiVersion', label: 'Rating API version', placeholder: 'v2409', prefill: 'v2409', col: 'half', hints: ['Confirm the current version in the UPS API catalog.'] },
      { key: 'displayName', label: 'Display name', placeholder: 'UPS', prefill: 'UPS', col: 'half', hints: ['Options show as "<display name> - <service>".'] },
      {
        key: 'packageType',
        label: 'Default package type',
        type: 'select',
        prefill: '02',
        col: 'half',
        // Legacy PHP list mapped to UPS Rating API codes. Bag / Box / Carton have no UPS code: rated as "02".
        options: [
          { label: 'Package (customer supplied)', value: '02' },
          { label: 'Pallet', value: '30' },
          { label: 'UPS 10KG Box', value: '25' },
          { label: 'UPS 25KG Box', value: '24' },
          { label: 'UPS Express Box Small', value: '2a' },
          { label: 'UPS Express Box Medium', value: '2b' },
          { label: 'UPS Express Box Large', value: '2c' },
          { label: 'UPS Express Box', value: '21' },
          { label: 'UPS Letter', value: '01' },
          { label: 'UPS PAK', value: '04' },
          { label: 'UPS Tube', value: '03' },
          { label: 'Bag', value: 'BAG' },
          { label: 'Box', value: 'BOX' },
          { label: 'Carton/Piece', value: 'CTN' }
        ],
        hints: ['Bag, Box and Carton/Piece are rated by UPS as a customer-supplied package.']
      },
      {
        key: 'allowedServices',
        label: 'Allowed services',
        type: 'multiselect',
        requiredWhenActive: true,
        prefill: ['03', '12', '02', '13', '01'],
        options: UPS_SERVICE_OPTIONS,
        hints: ['At least one is required while active. International services are off by default — firearms parts often cannot ship abroad.']
      },
      {
        key: 'fflAllowedServices',
        label: 'FFL allowed services',
        type: 'multiselect',
        prefill: ['01', '13', '14'],
        options: UPS_SERVICE_OPTIONS,
        hints: ['A cart holding FFL items is offered only these (and only if also allowed above). It ships to the dealer, so it is rated as non-residential.']
      },
      {
        key: 'pickupType',
        label: 'Pickup type',
        type: 'select',
        prefill: '01',
        col: 'half',
        options: [
          { label: '01 — Daily Pickup', value: '01' },
          { label: '03 — Customer Counter', value: '03' },
          { label: '06 — One Time Pickup', value: '06' },
          { label: '07 — On Call Air', value: '07' },
          { label: '19 — Letter Center', value: '19' },
          { label: '20 — Air Service Center', value: '20' }
        ]
      },
      { key: 'handlingFee', label: 'Handling fee (USD)', type: 'number', min: 0, placeholder: '0.00', col: 'half', hints: ['Added to every UPS option at checkout.'] },
      { key: 'minimumOrderAmount', label: 'Minimum order amount (USD)', type: 'number', min: 0, placeholder: 'No minimum', col: 'half' },
      {
        key: 'shipToScope',
        label: 'Ship to applicable countries',
        type: 'countryScope',
        countriesKey: 'shipToCountries',
        prefill: 'specific',
        col: 'half'
      },
      {
        key: 'shipToCountries',
        label: 'Ship to specific countries',
        type: 'countries',
        prefill: ['US'],
        showWhen: { key: 'shipToScope', value: 'specific' }
      },
      { key: 'useNegotiatedRates', label: 'Use negotiated rates', type: 'toggle', col: 'third' },
      { key: 'sendPackageInfo', label: 'Send package info (one package per unit)', type: 'toggle', col: 'third', hints: ['Uses each product\'s weight and dimensions.'] },
      { key: 'loggingEnabled', label: 'Log UPS requests and responses', type: 'toggle', col: 'third', hints: ['Tokens and secrets are never logged.'] }
    ]
  },
  {
    key: 'freightview', kind: 'credential', label: 'Freightview (LTL)', category: 'Shipping', icon: 'o_rv_hookup',
    description: 'LTL freight quotes for heavy / palletised items.',
    fields: [
      {
        key: 'baseUrl',
        label: 'Base URL',
        required: true,
        placeholder: 'https://www.freightview.com/api/v1.0',
        hints: ['Freightview API host including the version path.']
      },
      { key: 'apiKey', label: 'API Key', secret: true, required: true },
      // Common method settings (AD-04), as on USPS / UPS / FedEx; same order as the legacy PHP screen.
      { key: 'displayName', label: 'Display name', placeholder: 'e.g. Freight', hints: ['Prefixed to every Freightview option at checkout. Blank = carrier and service only.'] },
      { key: 'handlingFee', label: 'Handling fee (USD)', type: 'number', min: 0, placeholder: '0.00', col: 'half', hints: ['Added to every Freightview option at checkout.'] },
      { key: 'minimumOrderAmount', label: 'Minimum order amount (USD)', type: 'number', min: 0, placeholder: 'No minimum', col: 'half', hints: ['Freightview is not offered below this cart subtotal.'] },
      {
        key: 'shipToScope',
        label: 'Ship to applicable countries',
        type: 'countryScope',
        countriesKey: 'shipToCountries',
        prefill: 'all',
        col: 'half'
      },
      {
        key: 'shipToCountries',
        label: 'Ship to specific countries',
        type: 'countries',
        showWhen: { key: 'shipToScope', value: 'specific' }
      },
      { key: 'contactName', label: 'Contact Name' },
      { key: 'contactPhone', label: 'Contact Phone', col: 'half' },
      { key: 'contactEmail', label: 'Contact Email', col: 'half' },
      {
        // Sent to Freightview as the pickup location type (legacy freightview_origin_type).
        key: 'originType',
        label: 'Pickup Type',
        type: 'select',
        prefill: 'business dock',
        options: [
          { label: 'Business dock', value: 'business dock' },
          { label: 'Business no dock', value: 'business no dock' },
          { label: 'Residential', value: 'residential' },
          { label: 'Limited access', value: 'limited access' },
          { label: 'Trade show', value: 'trade show' },
          { label: 'Construction', value: 'construction' },
          { label: 'Farm', value: 'farm' }
        ],
        hints: ['Blank is sent as business dock.']
      },
      { key: 'dockOpenTime', label: 'Open Time', placeholder: '8:00 AM', col: 'half' },
      { key: 'dockCloseTime', label: 'Close Time', placeholder: '5:00 PM', col: 'half' },
      { key: 'pickupInstructions', label: 'Special Pickup Instructions' }
    ]
  },

  // ---- Communication ----
  {
    key: 'smtp', kind: 'smtp', label: 'Email (SMTP) Accounts', category: 'Communication', icon: 'o_mail',
    description: 'SMTP sending accounts, categories and test-send.'
  },
  {
    key: 'twilio', kind: 'credential', label: 'Twilio', category: 'Communication', icon: 'o_sms',
    description: 'Twilio SMS / WhatsApp.',
    fields: [
      { key: 'accountSid', label: 'Account SID', required: true, placeholder: 'AC…' },
      { key: 'authToken', label: 'Auth Token', secret: true, required: true },
      { key: 'whatsAppNumber', label: 'WhatsApp Number', placeholder: '+1…' }
    ]
  },

  // ---- Storage ----
  {
    key: 'storage-settings', kind: 'storage', label: 'Storage Settings', category: 'Storage', icon: 'o_settings',
    description: 'Active file-storage provider, container and CDN.'
  },
  {
    key: 'azure-blob', kind: 'credential', label: 'Azure Blob Storage', category: 'Storage', icon: 'o_cloud',
    description: 'Azure Blob object storage connection string.',
    fields: [
      { key: 'connectionString', label: 'Connection String', secret: true, required: true }
    ]
  },

  // ---- AI ----
  {
    key: 'openai', kind: 'credential', label: 'OpenAI', category: 'AI', icon: 'o_auto_awesome',
    description: 'OpenAI API key for the SEO tab’s “Generate” button, which writes a meta title and description from the page content.',
    fields: [
      { key: 'apiKey', label: 'API Key', secret: true, required: true, placeholder: 'sk-…' },
      { key: 'model', label: 'Model', placeholder: 'gpt-4.1-mini', hints: ['Empty = gpt-4.1-mini (the model the old site used).'] },
      { key: 'baseUrl', label: 'Base URL', placeholder: 'https://api.openai.com/v1', hints: ['Empty = https://api.openai.com/v1.'] }
    ]
  },

  // ---- Security ----
  {
    key: 'recaptcha', kind: 'recaptcha', label: 'reCAPTCHA', category: 'Security', icon: 'o_verified_user',
    description: 'Google reCAPTCHA bot protection for storefront forms.'
  }
]

/*
 * "Free"/"Paid" classification and the official console/developer URL where an admin signs up and generates
 * the API credentials for each integration. Kept as a side table so the catalogue above stays about form
 * structure; merged onto each entry below. Internal settings panels (SMTP, Storage Settings) are omitted —
 * they have no external sign-up, so no badge/link renders for them.
 */
const INTEGRATION_META = {
  stripe: { pricing: 'paid', website: 'https://dashboard.stripe.com/apikeys' },
  paypal: { pricing: 'paid', website: 'https://developer.paypal.com/dashboard/applications' },
  razorpay: { pricing: 'paid', website: 'https://dashboard.razorpay.com/app/keys' },
  square: { pricing: 'paid', website: 'https://developer.squareup.com/apps' },
  affirm: { pricing: 'paid', website: 'https://www.affirm.com/business' },
  hostedpci: { pricing: 'paid', website: 'https://www.hostedpci.com' },
  fortispay: { pricing: 'paid', website: 'https://fortispay.com' },
  cardpointe: { pricing: 'paid', website: 'https://cardpointe.com' },
  authorizenet: { pricing: 'paid', website: 'https://developer.authorize.net' },
  taxjar: { pricing: 'paid', website: 'https://app.taxjar.com/account#api-access' },
  'stripe-tax': { pricing: 'paid', website: 'https://dashboard.stripe.com/tax' },
  avalara: { pricing: 'paid', website: 'https://admin.avalara.com' },
  fedex: { pricing: 'free', website: 'https://developer.fedex.com' },
  dhl: { pricing: 'free', website: 'https://developer.dhl.com' },
  usps: { pricing: 'free', website: 'https://developer.usps.com' },
  ups: { pricing: 'free', website: 'https://developer.ups.com' },
  freightview: { pricing: 'paid', website: 'https://www.freightview.com' },
  twilio: { pricing: 'paid', website: 'https://console.twilio.com' },
  'azure-blob': { pricing: 'paid', website: 'https://portal.azure.com' },
  recaptcha: { pricing: 'free', website: 'https://www.google.com/recaptcha/admin/create' },
  openai: { pricing: 'paid', website: 'https://platform.openai.com/api-keys' }
}

// Merge pricing/website onto each catalogue entry (missing keys are a safe no-op via Object.assign(_, undefined)).
for (const it of INTEGRATIONS) Object.assign(it, INTEGRATION_META[it.key])

/** Category display order for the grouped left-hand list. */
const CATEGORY_ORDER = ['Payments', 'Tax', 'Shipping', 'Communication', 'Storage', 'AI', 'Security']

const CATEGORY_ICON = {
  Payments: 'o_payments',
  Tax: 'o_receipt_long',
  Shipping: 'o_local_shipping',
  Communication: 'o_forum',
  Storage: 'o_cloud',
  AI: 'o_auto_awesome',
  Security: 'o_shield'
}

/** Integrations grouped into ordered categories for rendering the left nav. */
export const INTEGRATION_GROUPS = CATEGORY_ORDER
  .map((category) => ({
    category,
    icon: CATEGORY_ICON[category],
    items: INTEGRATIONS.filter((i) => i.category === category)
  }))
  .filter((g) => g.items.length > 0)

export function findIntegration (key) {
  return INTEGRATIONS.find((i) => i.key === key) || null
}
