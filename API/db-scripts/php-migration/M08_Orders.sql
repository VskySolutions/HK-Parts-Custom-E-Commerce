/* =====================================================================================
 PHP data migration - M08 Orders and payments. Needs 00_Prepare, M01, M03, M05, M06, M07. Safe to re-run.

 ecomm_order -> Orders + billing / shipping Addresses + one OrderShippings row (no live order mixes FFL and
     non-FFL items) + OrderAttributeValues (the 9 order custom fields, raw PHP text);
     orders without a (surviving) customer -> Guests (one per email, linked to a customer with that email).
 ecomm_order_item -> OrderLineItems (ProductId = the PHP product's id even when that product was deleted:
     the column has no FK and the line keeps its own name / SKU).
 ecomm_order_comment -> OrderStatusHistory (FromStatus = previous comment's status).
 ecomm_order_shipment -> Shipments (+ Orders.ShippedOnUtc / TrackingNumber / ShippingCarrier from the latest).
 ecomm_payment -> PaymentRecords + PaymentTransactions:
     * PHP writes every approved card payment twice: at the cart stage (no order) and again on the order with
       the same transaction id. The order copy is kept; the cart copy is a duplicate and stays in php_archive.
       PO payments are duplicated the same way (matched by PO number + amount).
     * Declined attempts (no order) -> PaymentRecords with OrderId NULL, CartReference = quote_id, Status
       Failed and the decline reason from the matching authnet ecomm_log row (same few seconds).
     * credit rows (refunds) -> Refund transactions on the order's payment; RefundedAmount / status updated.
 Times: orders, comments and cart-stage payments are New York local (php_archive.utc); payment rows that
 carry an order id were written in UTC (always 4-5 h after the cart copy) and are used as is; shipment
 ship_date is Unix time.
 Finally dbo.OrderNumberSequence restarts after the highest migrated number.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @store uniqueidentifier = (SELECT StoreId FROM php_archive._ctx);

/* ---- Working set ------------------------------------------------------------------------------- */
IF OBJECT_ID(N'tempdb..#o') IS NOT NULL DROP TABLE #o;
SELECT o.*, php_archive.g('ecomm_order', o.id) AS net_id, m.customer_id AS net_customer_id,
       LOWER(LTRIM(RTRIM(php_archive.nz(o.customer_email)))) AS email_norm,
       CASE o.status WHEN N'shipped' THEN 6 WHEN N'canceled' THEN 8 WHEN N'processing' THEN 10 WHEN N'pending' THEN 9
                     WHEN N'backorder' THEN 15 WHEN N'delivered' THEN 7 WHEN N'refunded' THEN 14 ELSE 9 END AS net_status,
       ISNULL(php_archive.utc(o.created_at), @now) AS placed_utc
INTO #o
FROM php_archive.ecomm_order o
LEFT JOIN php_archive._map_customer m ON m.php_id = o.customer_id;
CREATE UNIQUE CLUSTERED INDEX IX_o ON #o (id);

/* ---- Guests ------------------------------------------------------------------------------------ */
INSERT dbo.Guests (Id, EmailNormalized, FirstName, LastName, PhoneNumber, MarketingOptIn, OptInOnUtc, LinkedCustomerId, LinkedOnUtc,
                   LastOrderOnUtc, CreatedOnUtc, UpdatedOnUtc, AnonymizedOnUtc)
SELECT php_archive.gs('guest', g.email_norm), LEFT(g.email_norm, 256), LEFT(php_archive.nz(g.customer_first_name), 200),
       LEFT(php_archive.nz(g.customer_last_name), 200), LEFT(php_archive.nz(g.billing_phone), 50), 0, NULL,
       (SELECT TOP 1 customer_id FROM php_archive._map_customer c WHERE c.email = g.email_norm), NULL,
       g.last_order, g.first_order, g.last_order, NULL
FROM (
    SELECT email_norm, customer_first_name, customer_last_name, billing_phone,
           MIN(placed_utc) OVER (PARTITION BY email_norm) AS first_order, MAX(placed_utc) OVER (PARTITION BY email_norm) AS last_order,
           ROW_NUMBER() OVER (PARTITION BY email_norm ORDER BY placed_utc DESC, id DESC) AS rn
    FROM #o WHERE net_customer_id IS NULL AND email_norm IS NOT NULL
) g
WHERE g.rn = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.Guests x WHERE x.EmailNormalized = LEFT(g.email_norm, 256));

UPDATE g SET LinkedOnUtc = g.CreatedOnUtc
FROM dbo.Guests g WHERE g.LinkedCustomerId IS NOT NULL AND g.LinkedOnUtc IS NULL;

/* ---- Order addresses --------------------------------------------------------------------------- */
INSERT dbo.Addresses (Id, FirstName, LastName, Company, AddressLine1, AddressLine2, City, StateProvince, PostalCode, CountryCode,
                      PhoneNumber, Deleted, CreatedOnUtc, UpdatedOnUtc, Email)
SELECT php_archive.g('order_billing', o.id), LEFT(php_archive.nz(o.billing_first_name), 200), LEFT(php_archive.nz(o.billing_last_name), 200),
       LEFT(php_archive.nz(o.billing_company), 200), LEFT(ISNULL(php_archive.nz(o.billing_address), N''), 255), LEFT(php_archive.nz(o.billing_address2), 255),
       LEFT(ISNULL(php_archive.nz(o.billing_city), N''), 120), LEFT(php_archive.nz(o.billing_state), 120), LEFT(ISNULL(php_archive.nz(o.billing_zip), N''), 20),
       LEFT(ISNULL(php_archive.nz(o.billing_country), N'US'), 2), LEFT(php_archive.nz(o.billing_phone), 50), 0, o.placed_utc, o.placed_utc,
       LEFT(php_archive.nz(o.customer_email), 256)
FROM #o o
WHERE NOT EXISTS (SELECT 1 FROM dbo.Addresses x WHERE x.Id = php_archive.g('order_billing', o.id));

INSERT dbo.Addresses (Id, FirstName, LastName, Company, AddressLine1, AddressLine2, City, StateProvince, PostalCode, CountryCode,
                      PhoneNumber, Deleted, CreatedOnUtc, UpdatedOnUtc, Email)
SELECT php_archive.g('order_shipping', o.id), LEFT(php_archive.nz(o.shipping_first_name), 200), LEFT(php_archive.nz(o.shipping_last_name), 200),
       LEFT(php_archive.nz(o.shipping_company), 200), LEFT(ISNULL(php_archive.nz(o.shipping_address), N''), 255), LEFT(php_archive.nz(o.shipping_address2), 255),
       LEFT(ISNULL(php_archive.nz(o.shipping_city), N''), 120), LEFT(php_archive.nz(o.shipping_state), 120), LEFT(ISNULL(php_archive.nz(o.shipping_zip), N''), 20),
       LEFT(ISNULL(php_archive.nz(o.shipping_country), N'US'), 2), LEFT(php_archive.nz(o.shipping_phone), 50), 0, o.placed_utc, o.placed_utc, NULL
FROM #o o
WHERE COALESCE(php_archive.nz(o.shipping_address), php_archive.nz(o.shipping_city), php_archive.nz(o.shipping_zip)) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Addresses x WHERE x.Id = php_archive.g('order_shipping', o.id));

/* ---- Orders ------------------------------------------------------------------------------------ */
INSERT dbo.Orders (Id, OrderNumber, CustomerId, Status, AssignedStoreId, PlacedOnUtc, RoutedOnUtc, TotalAmount, Deleted, CreatedOnUtc, UpdatedOnUtc,
       AppliedCouponCode, CurrencyCode, DiscountTotal, PaymentStatus, ShippingMethodName, ShippingTotal, Subtotal, TaxTotal, IsPickup,
       ShippingAddressId, ShippingMethodId, CompanyName, EbayBuyerMessage, EbayOrderId, GiftCertificateAppliedAmount, GiftCertificateCode,
       HasFflItems, BillingAddressId, GuestId, TaxDocumentCode, CustomerGroupId, CustomerGroupName, CheckoutMethod, CreditTotal, CustomerIp,
       FollowUpRuleId, Referer, SiteDomain)
SELECT o.net_id, LEFT(o.order_number, 40), o.net_customer_id, o.net_status, @store, o.placed_utc, o.placed_utc, ISNULL(o.grandTotal, 0), 0,
       o.placed_utc, ISNULL(php_archive.utc(o.updated_at), o.placed_utc),
       LEFT(php_archive.nz(o.coupon_code), 64), N'USD', ISNULL(o.couponTotal, 0) + ISNULL(o.discountTotal, 0),
       CASE WHEN o.paid = 1 THEN 2 ELSE 0 END, LEFT(php_archive.nz(o.shipping_method_display_name), 200),
       ISNULL(o.shipping_price, 0) + ISNULL(o.shipping_handling_fee, 0), ISNULL(o.subTotal, 0), ISNULL(o.taxTotal, 0),
       CASE WHEN o.shipping_method_type = N'pickup' THEN 1 ELSE 0 END,
       CASE WHEN EXISTS (SELECT 1 FROM dbo.Addresses a WHERE a.Id = php_archive.g('order_shipping', o.id)) THEN php_archive.g('order_shipping', o.id) END,
       LEFT(php_archive.nz(o.shipping_method_type), 200), LEFT(php_archive.nz(o.shipping_company), 200), php_archive.nz(o.ebayBuyerMessage),
       LEFT(php_archive.nz(o.ebay_order_id), 50), ISNULL(o.gift_certificate_applied_amount, 0), LEFT(php_archive.nz(o.gift_certificate_code), 50),
       CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN 1 ELSE 0 END, php_archive.g('order_billing', o.id),
       CASE WHEN o.net_customer_id IS NULL AND o.email_norm IS NOT NULL THEN php_archive.gs('guest', o.email_norm) END,
       LEFT(php_archive.nz(o.avalara_doc_code), 50), g.net_id, LEFT(g.Name, 200), LEFT(php_archive.nz(o.checkout_method), 20),
       ISNULL(o.creditTotal, 0), LEFT(php_archive.nz(o.ip_address), 45),
       CASE WHEN EXISTS (SELECT 1 FROM dbo.FollowUpRules r WHERE r.Id = php_archive.g('ecomm_followup_rule', o.followup_rule_id)) THEN php_archive.g('ecomm_followup_rule', o.followup_rule_id) END,
       LEFT(php_archive.nz(o.referer), 2000), LEFT(php_archive.nz(o.domain), 255)
FROM #o o
LEFT JOIN php_archive._map_group g ON g.php_id = o.group_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.Orders x WHERE x.Id = o.net_id);

/* ---- Shipping row (one per order) -------------------------------------------------------------- */
INSERT dbo.OrderShippings (Id, OrderId, ShipmentType, ShipToType, MethodId, MethodName, DisplayName, Carrier, MethodPrice, HandlingFee,
       SignatureRequired, SignatureFee, InsuranceSelected, InsuranceFee, DeclaredValue, ShippingTotal, EstimatedDeliveryDays, WasRecommended,
       ItemCount, WeightLb, ContainsFflItems, FflDealerName, FflNumber, RulesVersion, FflDealerCity, FflDealerKey, FflDealerPhone, FflDealerState,
       FflDealerStreet, FflDealerZip, FflSource, AddressOverridden, AddressVerifyStatus)
SELECT php_archive.g('order_shipping_row', o.id), o.net_id, 0,
       CASE WHEN o.shipping_method_type = N'pickup' THEN 2 WHEN ISNULL(o.ffl_count, 0) > 0 THEN 1 ELSE 0 END,
       LEFT(ISNULL(php_archive.nz(o.shipping_method_type), N'no_shipping'), 200),
       CASE o.shipping_method_type WHEN N'custom' THEN N'TableRate' WHEN N'flatrate' THEN N'FlatRate' WHEN N'free' THEN N'FreeShipping'
            WHEN N'pickup' THEN N'pickup' ELSE N'no_shipping' END,
       LEFT(ISNULL(php_archive.nz(o.shipping_method_display_name), N'No Shipment Required'), 300),
       CASE WHEN o.shipping_method_type = N'pickup' THEN N'Pickup' WHEN o.shipping_method_type IS NULL THEN N'None' ELSE N'Custom' END,
       CASE WHEN ISNULL(o.shipping_price, 0) - f.fees >= 0 THEN ISNULL(o.shipping_price, 0) - f.fees ELSE ISNULL(o.shipping_price, 0) END,
       ISNULL(o.shipping_handling_fee, 0), f.sig, f.sig_fee, f.ins, f.ins_fee, ISNULL(o.subTotal, 0),
       ISNULL(o.shipping_price, 0) + ISNULL(o.shipping_handling_fee, 0), NULL, 0,
       ISNULL(o.ffl_count, 0) + ISNULL(o.non_ffl_count, 0), NULLIF(o.weightTotal, 0), CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(o.ffl_shipping_company), 300), LEFT(php_archive.nz(o.ffl_number), 50), 0,
       LEFT(php_archive.nz(o.ffl_shipping_city), 100), NULL, LEFT(php_archive.nz(o.ffl_shipping_phone), 30), LEFT(php_archive.nz(o.ffl_shipping_state), 50),
       LEFT(CONCAT_WS(N', ', php_archive.nz(o.ffl_shipping_address), php_archive.nz(o.ffl_shipping_address2)), 200), LEFT(php_archive.nz(o.ffl_shipping_zip), 20),
       NULL, 0, NULL
FROM #o o
CROSS APPLY (
    SELECT CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN CASE WHEN o.custom_varchar_6 = N'Yes' THEN 1 ELSE 0 END ELSE CASE WHEN o.custom_varchar_2 = N'Yes' THEN 1 ELSE 0 END END AS sig,
           ISNULL(TRY_CONVERT(decimal(18,2), CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN o.custom_varchar_7 ELSE o.custom_varchar_5 END), 0) AS sig_fee,
           CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN CASE WHEN o.custom_varchar_8 = N'Yes' THEN 1 ELSE 0 END ELSE CASE WHEN o.custom_varchar_3 = N'Yes' THEN 1 ELSE 0 END END AS ins,
           ISNULL(TRY_CONVERT(decimal(18,2), CASE WHEN ISNULL(o.ffl_count, 0) > 0 THEN o.custom_varchar_9 ELSE o.custom_varchar_4 END), 0) AS ins_fee
) f0
CROSS APPLY (SELECT f0.sig, f0.sig_fee, f0.ins, f0.ins_fee,
                    (CASE WHEN f0.sig = 1 THEN f0.sig_fee ELSE 0 END) + (CASE WHEN f0.ins = 1 THEN f0.ins_fee ELSE 0 END) AS fees) f
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderShippings x WHERE x.Id = php_archive.g('order_shipping_row', o.id));

/* ---- Order custom fields ----------------------------------------------------------------------- */
INSERT dbo.OrderAttributes (Id, Name, Code, Type, IsRequired, IsActive, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_order_custom_attribute', a.id), LEFT(a.name, 100), LEFT(a.code, 100),
       CASE a.type WHEN N'dropdown' THEN 0 WHEN N'textarea' THEN 2 ELSE 1 END, CASE WHEN a.required = 1 THEN 1 ELSE 0 END,
       CASE WHEN a.active = 1 THEN 1 ELSE 0 END, ISNULL(php_archive.utc(a.created_at), @now), ISNULL(php_archive.utc(a.updated_at), @now)
FROM php_archive.ecomm_order_custom_attribute a
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderAttributes x WHERE x.Code = LEFT(a.code, 100));

IF OBJECT_ID(N'tempdb..#ov') IS NOT NULL DROP TABLE #ov;
CREATE TABLE #ov (order_id int NOT NULL, attr_id int NOT NULL, val nvarchar(max) NULL);
DECLARE @sql nvarchar(max) = N'INSERT #ov SELECT o.id, v.attr_id, php_archive.nz(v.val) FROM php_archive.ecomm_order o CROSS APPLY (VALUES '
    + (SELECT STRING_AGG(CONVERT(nvarchar(max), CONCAT(N'(', a.id, N', CONVERT(nvarchar(max), o.', QUOTENAME(a.field), N'))')), N', ')
       FROM php_archive.ecomm_order_custom_attribute a WHERE COL_LENGTH(N'php_archive.ecomm_order', a.field) IS NOT NULL)
    + N') v(attr_id, val) WHERE php_archive.nz(v.val) IS NOT NULL;';
EXEC sp_executesql @sql;

INSERT dbo.OrderAttributeValues (Id, OrderId, OrderAttributeId, Name, Value)
SELECT php_archive.gs('order_attr', CONCAT(v.order_id, ':', v.attr_id)), php_archive.g('ecomm_order', v.order_id), x.Id, x.Name, LEFT(v.val, 2000)
FROM #ov v
JOIN php_archive.ecomm_order_custom_attribute a ON a.id = v.attr_id
JOIN dbo.OrderAttributes x ON x.Code = LEFT(a.code, 100)
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderAttributeValues y WHERE y.Id = php_archive.gs('order_attr', CONCAT(v.order_id, ':', v.attr_id)));

/* ---- Line items -------------------------------------------------------------------------------- */
INSERT dbo.OrderLineItems (Id, OrderId, ProductId, ProductVariantId, ProductName, Sku, Quantity, UnitPrice, LineTotal, QuantityShipped,
       DiscountAmount, OriginalUnitPrice, CustomAttributesJson, EbayLineItemId, GcMessage, GcRecipientEmail, GcRecipientName, GcSenderEmail,
       GcSenderName, IsFfl, QuantityRefunded, RefundedOnUtc, Weight)
SELECT php_archive.g('ecomm_order_item', i.id), o.net_id, php_archive.g('ecomm_product', ISNULL(i.product_id, 0)), NULL,
       LEFT(ISNULL(php_archive.nz(i.name), N'(no name)'), 400), LEFT(php_archive.nz(i.sku), 100), ISNULL(CONVERT(int, i.qty), 0),
       CASE WHEN ISNULL(i.discounted_price, 0) > 0 THEN i.discounted_price ELSE ISNULL(i.price, 0) END,
       ISNULL(i.base_row_price, ISNULL(i.price, 0) * ISNULL(i.qty, 0)),
       CASE WHEN o.net_status IN (6, 7) THEN ISNULL(CONVERT(int, i.qty), 0) ELSE 0 END,
       CASE WHEN ISNULL(i.discounted_price, 0) > 0 AND i.price > i.discounted_price THEN (i.price - i.discounted_price) * ISNULL(i.qty, 0) ELSE 0 END,
       ISNULL(i.price, 0), NULL, NULL, LEFT(php_archive.nz(i.gc_message), 1000), LEFT(php_archive.nz(i.gc_recipient_email), 75),
       LEFT(php_archive.nz(i.gc_recipient_name), 75), LEFT(php_archive.nz(i.gc_sender_email), 75), LEFT(php_archive.nz(i.gc_sender_name), 75),
       CASE WHEN i.is_ffl = 1 THEN 1 ELSE 0 END, ISNULL(CONVERT(int, i.qty_refunded), 0), NULL, NULLIF(i.weight, 0)
FROM php_archive.ecomm_order_item i
JOIN #o o ON o.id = i.order_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderLineItems x WHERE x.Id = php_archive.g('ecomm_order_item', i.id));

/* ---- Status history ---------------------------------------------------------------------------- */
INSERT dbo.OrderStatusHistory (Id, OrderId, FromStatus, ToStatus, ChangedById, ChangedOnUtc, Note, CustomerNotified)
SELECT php_archive.g('ecomm_order_comment', h.id), o.net_id, h.from_status, h.to_status, NULL, ISNULL(php_archive.utc(h.created_at), o.placed_utc),
       LEFT(php_archive.nz(h.comment), 1000), CASE WHEN h.notified = 1 THEN 1 ELSE 0 END
FROM (
    SELECT c.*, s.v AS to_status, LAG(s.v, 1, 9) OVER (PARTITION BY c.order_id ORDER BY c.created_at, c.id) AS from_status
    FROM php_archive.ecomm_order_comment c
    CROSS APPLY (SELECT CASE c.status WHEN N'shipped' THEN 6 WHEN N'canceled' THEN 8 WHEN N'processing' THEN 10 WHEN N'pending' THEN 9
                        WHEN N'backorder' THEN 15 WHEN N'delivered' THEN 7 WHEN N'refunded' THEN 14 ELSE 9 END AS v) s
) h
JOIN #o o ON o.id = h.order_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderStatusHistory x WHERE x.Id = php_archive.g('ecomm_order_comment', h.id));

/* ---- Shipments --------------------------------------------------------------------------------- */
INSERT dbo.Shipments (Id, OrderId, ShipmentNumber, Status, Carrier, ServiceName, TrackingNumber, ShippedOnUtc, Notes, Deleted, CreatedOnUtc, UpdatedOnUtc, Source)
SELECT php_archive.g('ecomm_order_shipment', s.id), o.net_id,
       LEFT(o.order_number, 50) + N'-S' + CONVERT(nvarchar(10), ROW_NUMBER() OVER (PARTITION BY s.order_id ORDER BY s.id)) + N'-' + CONVERT(nvarchar(12), s.id),
       2, LEFT(php_archive.nz(s.carrier), 128), NULL, LEFT(php_archive.nz(s.tracking_number), 128),
       COALESCE(php_archive.unix(s.ship_date), php_archive.utc(s.created_at)), LEFT(php_archive.nz(s.comments), 1024), 0,
       ISNULL(php_archive.utc(s.created_at), o.placed_utc), ISNULL(php_archive.utc(s.updated_at), o.placed_utc), N'php'
FROM php_archive.ecomm_order_shipment s
JOIN #o o ON o.id = s.order_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.Shipments x WHERE x.Id = php_archive.g('ecomm_order_shipment', s.id));

UPDATE ord SET ShippedOnUtc = l.ShippedOnUtc, TrackingNumber = LEFT(l.TrackingNumber, 100), ShippingCarrier = LEFT(l.Carrier, 100)
FROM dbo.Orders ord
CROSS APPLY (SELECT TOP 1 ShippedOnUtc, TrackingNumber, Carrier FROM dbo.Shipments sh WHERE sh.OrderId = ord.Id AND sh.Source = N'php'
             ORDER BY sh.ShippedOnUtc DESC, sh.CreatedOnUtc DESC) l
WHERE ord.Id IN (SELECT net_id FROM #o) AND ord.ShippedOnUtc IS NULL;

/* ---- Payments ---------------------------------------------------------------------------------- */
IF OBJECT_ID(N'tempdb..#p') IS NOT NULL DROP TABLE #p;
SELECT p.*,
       CASE WHEN p.order_id > 0 AND EXISTS (SELECT 1 FROM #o o WHERE o.id = p.order_id) THEN php_archive.g('ecomm_order', p.order_id) END AS net_order_id,
       CASE WHEN p.order_id > 0 THEN p.created_at ELSE php_archive.utc(p.created_at) END AS at_utc,   -- see header
       CASE WHEN p.type = N'credit' THEN N'refund'
            WHEN ISNULL(p.order_id, 0) = 0 AND p.success = 1 AND p.method = N'authorize'
                 AND EXISTS (SELECT 1 FROM php_archive.ecomm_payment q WHERE q.transaction_id = p.transaction_id AND q.order_id > 0) THEN N'duplicate'
            WHEN ISNULL(p.order_id, 0) = 0 AND p.method = N'po'
                 AND EXISTS (SELECT 1 FROM php_archive.ecomm_payment q WHERE q.method = N'po' AND q.order_id > 0 AND q.amount = p.amount
                             AND ISNULL(q.po_number, N'') = ISNULL(p.po_number, N'') AND ABS(DATEDIFF(HOUR, p.created_at, q.created_at)) <= 6) THEN N'duplicate'
            ELSE N'payment' END AS kind
INTO #p
FROM php_archive.ecomm_payment p;
CREATE UNIQUE CLUSTERED INDEX IX_p ON #p (id);

-- Decline reason from the gateway log written in the same few seconds.
IF OBJECT_ID(N'tempdb..#err') IS NOT NULL DROP TABLE #err;
SELECT p.id, COALESCE(JSON_VALUE(l.data, '$.response.error_message'), JSON_VALUE(l.data, '$.response')) AS msg,
       JSON_VALUE(l.data, '$.response.error_code') AS code
INTO #err
FROM #p p
CROSS APPLY (SELECT TOP 1 data FROM php_archive.ecomm_log l
             WHERE l.log_type = N'authnet' AND l.success = 0 AND ISJSON(l.data) = 1
               AND l.created_at BETWEEN DATEADD(SECOND, -5, p.created_at) AND DATEADD(SECOND, 5, p.created_at)
             ORDER BY ABS(DATEDIFF(SECOND, l.created_at, p.created_at))) l
WHERE p.kind = N'payment' AND p.success = 0 AND p.method <> N'po' AND ISNULL(p.order_id, 0) = 0;

INSERT dbo.PaymentRecords (Id, OrderId, Method, GatewayName, Status, Amount, CurrencyCode, RefundedAmount, AuthorizationId, TransactionId,
       GatewayReference, ErrorMessage, AuthorizedOnUtc, CapturedOnUtc, RefundedOnUtc, AuthorizationExpiresUtc, CreatedOnUtc, UpdatedOnUtc,
       PaymentInstrument, IsMaster, AuthCode, AuthorizedAmount, CardLastFour, CardType, GatewayReasonCode, GatewayResponseText, PoNumber,
       CartReference, CustomerIp)
SELECT php_archive.g('ecomm_payment', p.id), p.net_order_id, CASE WHEN p.method = N'po' THEN 10 ELSE 4 END,
       LEFT(COALESCE(php_archive.nz(p.method_name), CASE WHEN p.method = N'po' THEN N'Purchase Order' ELSE N'Authorize.Net' END), 100),
       CASE WHEN p.success = 0 THEN 3
            WHEN p.method = N'po' THEN CASE WHEN EXISTS (SELECT 1 FROM #o o WHERE o.id = p.order_id AND o.paid = 1) THEN 2 ELSE 0 END
            ELSE 2 END,
       ISNULL(p.amount, 0), N'USD', 0, LEFT(php_archive.nz(p.transaction_id), 200), LEFT(php_archive.nz(p.transaction_id), 200), NULL,
       CASE WHEN p.success = 0 THEN COALESCE(e.msg, php_archive.nz(p.comments), N'Declined') END,
       CASE WHEN p.success = 1 AND p.method <> N'po' THEN ISNULL(p.at_utc, @now) END,
       CASE WHEN p.success = 1 AND p.method <> N'po' THEN ISNULL(p.at_utc, @now) END, NULL, NULL,
       ISNULL(p.at_utc, @now), ISNULL(p.at_utc, @now),
       CASE WHEN p.method = N'po' THEN N'po' ELSE N'card' END, CASE WHEN p.master = 0 THEN 0 ELSE 1 END, NULL,
       CASE WHEN p.success = 1 THEN p.amount END, LEFT(php_archive.nz(p.last_four), 4), LEFT(php_archive.nz(p.card_type), 50),
       LEFT(e.code, 20), LEFT(php_archive.nz(p.comments), 1000), LEFT(php_archive.nz(p.po_number), 50),
       LEFT(php_archive.nz(p.quote_id), 100), LEFT(php_archive.nz(p.ip_address), 45)
FROM #p p
LEFT JOIN #err e ON e.id = p.id
WHERE p.kind = N'payment'
  AND NOT EXISTS (SELECT 1 FROM dbo.PaymentRecords x WHERE x.Id = php_archive.g('ecomm_payment', p.id));

-- The gateway call behind each payment.
INSERT dbo.PaymentTransactions (Id, PaymentRecordId, Type, Amount, Success, TransactionId, RefTransactionId, ResponseCode, ReasonCode, Message, CreatedOnUtc)
SELECT php_archive.g('ecomm_payment_tx', p.id), php_archive.g('ecomm_payment', p.id), 0, ISNULL(p.amount, 0), CASE WHEN p.success = 1 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(p.transaction_id), 200), NULL, NULL, LEFT(e.code, 20),
       LEFT(COALESCE(e.msg, php_archive.nz(p.comments)), 1000), ISNULL(p.at_utc, @now)
FROM #p p
LEFT JOIN #err e ON e.id = p.id
WHERE p.kind = N'payment' AND p.method <> N'po'
  AND NOT EXISTS (SELECT 1 FROM dbo.PaymentTransactions x WHERE x.Id = php_archive.g('ecomm_payment_tx', p.id));

-- Refunds: transactions on the order's approved payment (the master one first).
IF OBJECT_ID(N'tempdb..#parent') IS NOT NULL DROP TABLE #parent;
SELECT p.order_id, (SELECT TOP 1 php_archive.g('ecomm_payment', q.id) FROM #p q
                    WHERE q.order_id = p.order_id AND q.kind = N'payment' AND q.success = 1 ORDER BY q.master DESC, q.amount DESC, q.id) AS parent_id
INTO #parent
FROM (SELECT DISTINCT order_id FROM #p WHERE kind = N'refund') p;

INSERT dbo.PaymentTransactions (Id, PaymentRecordId, Type, Amount, Success, TransactionId, RefTransactionId, ResponseCode, ReasonCode, Message, CreatedOnUtc)
SELECT php_archive.g('ecomm_payment_tx', p.id), r.parent_id, 4, ISNULL(p.amount, 0), CASE WHEN p.success = 1 THEN 1 ELSE 0 END,
       LEFT(php_archive.nz(p.transaction_id), 200), (SELECT TransactionId FROM dbo.PaymentRecords x WHERE x.Id = r.parent_id), NULL, NULL,
       LEFT(COALESCE(php_archive.nz(p.comments), php_archive.nz(p.notes)), 1000), ISNULL(p.at_utc, @now)
FROM #p p
JOIN #parent r ON r.order_id = p.order_id AND r.parent_id IS NOT NULL
WHERE p.kind = N'refund'
  AND NOT EXISTS (SELECT 1 FROM dbo.PaymentTransactions x WHERE x.Id = php_archive.g('ecomm_payment_tx', p.id));

UPDATE pr SET RefundedAmount = t.refunded, RefundedOnUtc = t.last_at,
              Status = CASE WHEN t.refunded >= pr.Amount THEN 4 ELSE 5 END, UpdatedOnUtc = t.last_at
FROM dbo.PaymentRecords pr
JOIN (SELECT PaymentRecordId, SUM(Amount) AS refunded, MAX(CreatedOnUtc) AS last_at FROM dbo.PaymentTransactions
      WHERE Type = 4 AND Success = 1 AND Id IN (SELECT php_archive.g('ecomm_payment_tx', id) FROM #p WHERE kind = N'refund')
      GROUP BY PaymentRecordId) t ON t.PaymentRecordId = pr.Id
WHERE pr.RefundedAmount <> t.refunded;

UPDATE ord SET PaymentStatus = CASE WHEN r.refunded >= r.paid THEN 4 ELSE 5 END
FROM dbo.Orders ord
JOIN (SELECT OrderId, SUM(Amount) AS paid, SUM(RefundedAmount) AS refunded FROM dbo.PaymentRecords
      WHERE OrderId IS NOT NULL AND Status IN (2, 4, 5) GROUP BY OrderId HAVING SUM(RefundedAmount) > 0) r ON r.OrderId = ord.Id
WHERE ord.Id IN (SELECT net_id FROM #o);

/* ---- Order number sequence --------------------------------------------------------------------- */
DECLARE @prefix nvarchar(50) = ISNULL((SELECT Value FROM dbo.PlatformSettings WHERE [Key] = N'Orders.OrderNumberPrefix'), N'');
DECLARE @maxNo bigint = (SELECT MAX(TRY_CONVERT(bigint, SUBSTRING(order_number, LEN(@prefix) + 1, 40))) FROM #o WHERE LEFT(order_number, LEN(@prefix)) = @prefix);
DECLARE @cur bigint = (SELECT CONVERT(bigint, current_value) FROM sys.sequences WHERE name = N'OrderNumberSequence');
IF @maxNo IS NOT NULL AND (@cur IS NULL OR @cur <= @maxNo)
BEGIN
    DECLARE @restart nvarchar(200) = N'ALTER SEQUENCE dbo.OrderNumberSequence RESTART WITH ' + CONVERT(nvarchar(30), @maxNo + 1) + N';';
    EXEC sp_executesql @restart;
END

/* ---- Followup Emails links (rules and log come from M06, coupons from M07) ----------------------- */
UPDATE l SET OrderId = php_archive.g('ecomm_order', p.order_id)
FROM dbo.FollowUpLog l
JOIN php_archive.ecomm_followup_log p ON php_archive.g('ecomm_followup_log', p.id) = l.Id
WHERE l.OrderId IS NULL AND ISNULL(p.order_id, 0) <> 0
  AND EXISTS (SELECT 1 FROM dbo.Orders o WHERE o.Id = php_archive.g('ecomm_order', p.order_id));

UPDATE fr SET DiscountId = php_archive.g('ecomm_coupon', r.coupon_id)
FROM dbo.FollowUpRules fr
JOIN php_archive.ecomm_followup_rule r ON php_archive.g('ecomm_followup_rule', r.id) = fr.Id
WHERE fr.DiscountId IS NULL AND r.enable_coupon = 1 AND ISNULL(r.coupon_id, 0) <> 0
  AND EXISTS (SELECT 1 FROM dbo.Discounts d WHERE d.Id = php_archive.g('ecomm_coupon', r.coupon_id));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2), @n nvarchar(400);
SELECT @a = COUNT(*) FROM php_archive.ecomm_order; SELECT @b = COUNT(*) FROM dbo.Orders WHERE Id IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Orders', @a, @b;
SELECT @a = SUM(grandTotal) FROM php_archive.ecomm_order; SELECT @b = SUM(TotalAmount) FROM dbo.Orders WHERE Id IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Orders: sum of grand totals', @a, @b;
SELECT @a = SUM(ISNULL(taxTotal, 0)) FROM php_archive.ecomm_order; SELECT @b = SUM(TaxTotal) FROM dbo.Orders WHERE Id IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Orders: sum of tax', @a, @b;
SELECT @a = COUNT(*) FROM #o WHERE net_customer_id IS NULL AND email_norm IS NOT NULL; SELECT @b = COUNT(*) FROM dbo.Orders WHERE GuestId IS NOT NULL AND Id IN (SELECT net_id FROM #o);
SELECT @n = CONCAT((SELECT COUNT(DISTINCT email_norm) FROM #o WHERE net_customer_id IS NULL AND email_norm IS NOT NULL), N' guests; ',
                   (SELECT COUNT(*) FROM #o WHERE net_customer_id IS NULL AND email_norm IS NULL), N' orders have no customer and no email');
EXEC php_archive.check_add 'M08', N'Guest orders', @a, @b, @n;
SELECT @a = COUNT(*) FROM php_archive.ecomm_order_item i WHERE EXISTS (SELECT 1 FROM #o o WHERE o.id = i.order_id);
SELECT @b = COUNT(*) FROM dbo.OrderLineItems WHERE OrderId IN (SELECT net_id FROM #o);
SELECT @n = CONCAT((SELECT COUNT(*) FROM php_archive.ecomm_order_item i WHERE NOT EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = i.product_id)),
                   N' lines are for products deleted in PHP (name/SKU kept on the line)');
EXEC php_archive.check_add 'M08', N'Order lines', @a, @b, @n;
SELECT @a = SUM(ISNULL(i.base_row_price, ISNULL(i.price, 0) * ISNULL(i.qty, 0))) FROM php_archive.ecomm_order_item i WHERE EXISTS (SELECT 1 FROM #o o WHERE o.id = i.order_id);
SELECT @b = SUM(LineTotal) FROM dbo.OrderLineItems WHERE OrderId IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Order lines: sum of line totals', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_order_comment c WHERE EXISTS (SELECT 1 FROM #o o WHERE o.id = c.order_id);
SELECT @b = COUNT(*) FROM dbo.OrderStatusHistory WHERE OrderId IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Order comments / status history', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_order_shipment s WHERE EXISTS (SELECT 1 FROM #o o WHERE o.id = s.order_id);
SELECT @b = COUNT(*) FROM dbo.Shipments WHERE Source = N'php';
EXEC php_archive.check_add 'M08', N'Shipments', @a, @b;
SELECT @a = COUNT(*) FROM #ov; SELECT @b = COUNT(*) FROM dbo.OrderAttributeValues WHERE OrderId IN (SELECT net_id FROM #o);
EXEC php_archive.check_add 'M08', N'Order custom field values', @a, @b;
SELECT @a = COUNT(*) FROM #p WHERE kind = N'payment'; SELECT @b = COUNT(*) FROM dbo.PaymentRecords WHERE Id IN (SELECT php_archive.g('ecomm_payment', id) FROM #p);
SELECT @n = CONCAT((SELECT COUNT(*) FROM #p WHERE kind = N'duplicate'), N' cart-stage duplicates skipped (kept in php_archive)');
EXEC php_archive.check_add 'M08', N'Payments (excl. duplicates and refunds)', @a, @b, @n;
SELECT @a = SUM(amount) FROM #p WHERE kind = N'payment' AND success = 1;
SELECT @b = SUM(Amount) FROM dbo.PaymentRecords WHERE Status IN (0, 1, 2, 4, 5) AND Id IN (SELECT php_archive.g('ecomm_payment', id) FROM #p);
EXEC php_archive.check_add 'M08', N'Payments: approved amount', @a, @b;
SELECT @a = COUNT(*) FROM #p WHERE kind = N'payment' AND success = 0 AND ISNULL(order_id, 0) = 0 AND method <> N'po'; SELECT @b = COUNT(*) FROM #err WHERE msg IS NOT NULL;
EXEC php_archive.check_add 'M08', N'Declined attempts with a decline reason', @a, @b;
SELECT @a = COUNT(*) FROM #p WHERE kind = N'refund'; SELECT @b = COUNT(*) FROM dbo.PaymentTransactions WHERE Type = 4 AND Id IN (SELECT php_archive.g('ecomm_payment_tx', id) FROM #p);
SELECT @n = CONCAT((SELECT COUNT(*) FROM #p WHERE kind = N'refund' AND success = 0), N' of them were failed refund attempts');
EXEC php_archive.check_add 'M08', N'Refund attempts', @a, @b, @n;
SELECT @a = SUM(amount) FROM #p WHERE kind = N'refund' AND success = 1; SELECT @b = SUM(RefundedAmount) FROM dbo.PaymentRecords WHERE Id IN (SELECT php_archive.g('ecomm_payment', id) FROM #p);
EXEC php_archive.check_add 'M08', N'Refunded amount', @a, @b;
SELECT @a = @maxNo + 1; SELECT @b = CONVERT(bigint, current_value) FROM sys.sequences WHERE name = N'OrderNumberSequence';
EXEC php_archive.check_add 'M08', N'Next order number (sequence)', @a, @b, N'New .NET orders continue after the last PHP order';

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M08' ORDER BY item;
GO
