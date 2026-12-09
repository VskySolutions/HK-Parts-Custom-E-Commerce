/* =====================================================================================
 PHP data migration - M07 Promotions. Needs 00_Prepare, M01, M03, M05. Safe to re-run.

 Same model as the .NET Promotions port (memory: promotions-php-coupons): one PHP coupon = a coupon-gated
 Discount (Scope CartTotal) + its primary CouponCode, with the condition sets in DiscountCustomerGroups /
 DiscountCategories / DiscountManufacturers / DiscountProducts.
 ecomm_coupon_customer -> CouponRedemptions (per-customer usage log, no order link in PHP).
 ecomm_price_rule -> PriceRules (+ groups / categories); rules with a 0 amount are skipped. Price-rule product prices are rebuilt by the app.
 PHP coupon status 1 = active (EcommPromotion.php); all 7 live coupons are status 0, so they stay inactive.
 The 17 ecomm_coupon_code rows belong to coupon 1, which no longer exists: kept in php_archive only.
 ecomm_gift_certificate(+_log) are empty on live.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @store uniqueidentifier = (SELECT StoreId FROM php_archive._ctx);

/* ---- Coupons -> Discounts + primary code -------------------------------------------------------- */
INSERT dbo.Discounts (Id, Name, Scope, Type, Value, ProductId, CategoryId, StartDateUtc, EndDateUtc, MinimumOrderValue, IsExclusive,
                      IsActive, Deleted, CreatedOnUtc, UpdatedOnUtc, RequiresCoupon, ApplyToShipping, Description, UsesPerCustomer)
SELECT php_archive.g('ecomm_coupon', c.id), LEFT(c.name, 200), 0, CASE WHEN c.discount_type = N'percent' THEN 0 ELSE 1 END,
       ISNULL(c.discount_amount, 0), NULL, NULL, php_archive.unix(c.start_date), php_archive.unix(c.end_date), NULLIF(c.min_amount, 0), 0,
       CASE WHEN c.status = 1 THEN 1 ELSE 0 END, 0, ISNULL(php_archive.utc(c.created_at), @now), ISNULL(php_archive.utc(c.updated_at), @now),
       1, CASE WHEN c.apply_to_shipping = 1 THEN 1 ELSE 0 END, LEFT(php_archive.nz(c.description), 4000), NULLIF(c.uses_per_customer, 0)
FROM php_archive.ecomm_coupon c
WHERE NOT EXISTS (SELECT 1 FROM dbo.Discounts x WHERE x.Id = php_archive.g('ecomm_coupon', c.id));

INSERT dbo.CouponCodes (Id, Code, DiscountId, UsageType, MaxRedemptions, RedemptionCount, StartDateUtc, EndDateUtc, IsActive, Deleted,
                        CreatedOnUtc, UpdatedOnUtc, FreeShipping)
SELECT php_archive.g('ecomm_coupon_primary_code', c.id), LEFT(LTRIM(RTRIM(c.coupon_code)), 64), php_archive.g('ecomm_coupon', c.id),
       CASE WHEN ISNULL(c.uses_per_coupon, 0) > 0 THEN 1 ELSE 2 END, NULLIF(c.uses_per_coupon, 0), ISNULL(c.total_uses, 0),
       php_archive.unix(c.start_date), php_archive.unix(c.end_date), CASE WHEN c.status = 1 THEN 1 ELSE 0 END, 0,
       ISNULL(php_archive.utc(c.created_at), @now), ISNULL(php_archive.utc(c.updated_at), @now), CASE WHEN c.free_shipping = 1 THEN 1 ELSE 0 END
FROM php_archive.ecomm_coupon c
WHERE php_archive.nz(c.coupon_code) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.CouponCodes x WHERE x.Id = php_archive.g('ecomm_coupon_primary_code', c.id))
  AND NOT EXISTS (SELECT 1 FROM dbo.CouponCodes x WHERE x.Code = LEFT(LTRIM(RTRIM(c.coupon_code)), 64) AND x.Deleted = 0);

/* ---- Conditions (comma lists in PHP) ------------------------------------------------------------ */
INSERT dbo.DiscountCustomerGroups (DiscountId, CustomerGroupId)
SELECT DISTINCT php_archive.g('ecomm_coupon', c.id), g.net_id
FROM php_archive.ecomm_coupon c
CROSS APPLY STRING_SPLIT(ISNULL(c.customer_groups, N''), N',') s
JOIN php_archive._map_group g ON g.php_id = TRY_CONVERT(int, LTRIM(s.value))
WHERE NOT EXISTS (SELECT 1 FROM dbo.DiscountCustomerGroups x WHERE x.DiscountId = php_archive.g('ecomm_coupon', c.id) AND x.CustomerGroupId = g.net_id);

INSERT dbo.DiscountCategories (DiscountId, CategoryId)
SELECT DISTINCT php_archive.g('ecomm_coupon', c.id), php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value)))
FROM php_archive.ecomm_coupon c
CROSS APPLY STRING_SPLIT(ISNULL(c.categories, N''), N',') s
WHERE EXISTS (SELECT 1 FROM dbo.Categories k WHERE k.Id = php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value))))
  AND NOT EXISTS (SELECT 1 FROM dbo.DiscountCategories x WHERE x.DiscountId = php_archive.g('ecomm_coupon', c.id)
                  AND x.CategoryId = php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value))));

INSERT dbo.DiscountManufacturers (DiscountId, ManufacturerId)
SELECT DISTINCT php_archive.g('ecomm_coupon', c.id), php_archive.g('ecomm_brand', TRY_CONVERT(int, LTRIM(s.value)))
FROM php_archive.ecomm_coupon c
CROSS APPLY STRING_SPLIT(ISNULL(c.brands, N''), N',') s
WHERE EXISTS (SELECT 1 FROM dbo.Manufacturers k WHERE k.Id = php_archive.g('ecomm_brand', TRY_CONVERT(int, LTRIM(s.value))))
  AND NOT EXISTS (SELECT 1 FROM dbo.DiscountManufacturers x WHERE x.DiscountId = php_archive.g('ecomm_coupon', c.id)
                  AND x.ManufacturerId = php_archive.g('ecomm_brand', TRY_CONVERT(int, LTRIM(s.value))));

-- Product list only counts when the PHP coupon is product-specific (EcommPromotion checks product_specific first).
INSERT dbo.DiscountProducts (DiscountId, ProductId)
SELECT DISTINCT php_archive.g('ecomm_coupon', cp.coupon_id), php_archive.g('ecomm_product', cp.product_id)
FROM php_archive.ecomm_coupon_product cp
JOIN php_archive.ecomm_coupon c ON c.id = cp.coupon_id AND c.product_specific = 1
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = cp.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.DiscountProducts x WHERE x.DiscountId = php_archive.g('ecomm_coupon', cp.coupon_id)
                  AND x.ProductId = php_archive.g('ecomm_product', cp.product_id));

/* ---- Per-customer usage log -------------------------------------------------------------------- */
INSERT dbo.CouponRedemptions (Id, DiscountId, CouponCodeId, OrderId, CustomerId, Email, RedeemedAtUtc)
SELECT php_archive.g('ecomm_coupon_customer', u.id), php_archive.g('ecomm_coupon', u.coupon_id),
       (SELECT Id FROM dbo.CouponCodes k WHERE k.Id = php_archive.g('ecomm_coupon_primary_code', u.coupon_id)),
       NULL, m.customer_id, LEFT(LOWER(php_archive.nz(u.email)), 256), ISNULL(php_archive.utc(u.created_at), @now)
FROM php_archive.ecomm_coupon_customer u
LEFT JOIN php_archive._map_customer m ON m.php_id = u.customer_id
WHERE EXISTS (SELECT 1 FROM dbo.Discounts d WHERE d.Id = php_archive.g('ecomm_coupon', u.coupon_id))
  AND NOT EXISTS (SELECT 1 FROM dbo.CouponRedemptions x WHERE x.Id = php_archive.g('ecomm_coupon_customer', u.id));

/* ---- Price rules ------------------------------------------------------------------------------- */
INSERT dbo.PriceRules (Id, StoreId, Name, Description, IsActive, Priority, StopFurtherRules, StartDate, EndDate, DiscountType, DiscountAmount,
                       LastAppliedAtUtc, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_price_rule', r.id), @store, LEFT(r.name, 100), php_archive.nz(r.description), CASE WHEN r.status = 1 THEN 1 ELSE 0 END,
       0, CASE WHEN r.stop_rules = 1 THEN 1 ELSE 0 END, CONVERT(date, php_archive.unix(r.start_date)), CONVERT(date, php_archive.unix(r.end_date)),
       CASE WHEN r.discount_type = N'percent' THEN 1 ELSE 2 END, ISNULL(r.discount_amount, 0), NULL,
       ISNULL(php_archive.utc(r.created_at), @now), ISNULL(php_archive.utc(r.updated_at), @now)
FROM php_archive.ecomm_price_rule r
WHERE ISNULL(r.discount_amount, 0) > 0   -- .NET requires an amount; a 0 rule does nothing
  AND NOT EXISTS (SELECT 1 FROM dbo.PriceRules x WHERE x.Id = php_archive.g('ecomm_price_rule', r.id));

INSERT dbo.PriceRuleCustomerGroups (PriceRuleId, CustomerGroupId)
SELECT DISTINCT php_archive.g('ecomm_price_rule', r.id), g.net_id
FROM php_archive.ecomm_price_rule r
CROSS APPLY STRING_SPLIT(ISNULL(r.customer_groups, N''), N',') s
JOIN php_archive._map_group g ON g.php_id = TRY_CONVERT(int, LTRIM(s.value))
WHERE EXISTS (SELECT 1 FROM dbo.PriceRules p WHERE p.Id = php_archive.g('ecomm_price_rule', r.id))
  AND NOT EXISTS (SELECT 1 FROM dbo.PriceRuleCustomerGroups x WHERE x.PriceRuleId = php_archive.g('ecomm_price_rule', r.id) AND x.CustomerGroupId = g.net_id);

INSERT dbo.PriceRuleCategories (PriceRuleId, CategoryId)
SELECT DISTINCT php_archive.g('ecomm_price_rule', r.id), php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value)))
FROM php_archive.ecomm_price_rule r
CROSS APPLY STRING_SPLIT(ISNULL(r.categories, N''), N',') s
WHERE EXISTS (SELECT 1 FROM dbo.Categories k WHERE k.Id = php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value))))
  AND EXISTS (SELECT 1 FROM dbo.PriceRules p WHERE p.Id = php_archive.g('ecomm_price_rule', r.id))
  AND NOT EXISTS (SELECT 1 FROM dbo.PriceRuleCategories x WHERE x.PriceRuleId = php_archive.g('ecomm_price_rule', r.id)
                  AND x.CategoryId = php_archive.g('ecomm_category', TRY_CONVERT(int, LTRIM(s.value))));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(*) FROM php_archive.ecomm_coupon; SELECT @b = COUNT(*) FROM dbo.Discounts WHERE Id IN (SELECT php_archive.g('ecomm_coupon', id) FROM php_archive.ecomm_coupon);
EXEC php_archive.check_add 'M07', N'Coupons', @a, @b, N'All inactive in PHP (status 0)';
SELECT @a = COUNT(*) FROM php_archive.ecomm_coupon WHERE php_archive.nz(coupon_code) IS NOT NULL;
SELECT @b = COUNT(*) FROM dbo.CouponCodes WHERE DiscountId IN (SELECT php_archive.g('ecomm_coupon', id) FROM php_archive.ecomm_coupon);
EXEC php_archive.check_add 'M07', N'Coupon codes (primary)', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_coupon_customer u WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_coupon c WHERE c.id = u.coupon_id);
SELECT @b = COUNT(*) FROM dbo.CouponRedemptions WHERE Id IN (SELECT php_archive.g('ecomm_coupon_customer', id) FROM php_archive.ecomm_coupon_customer);
EXEC php_archive.check_add 'M07', N'Coupon usage log', @a, @b, N'Rows for deleted coupons stay in php_archive';
SELECT @a = COUNT(*) FROM php_archive.ecomm_coupon_product cp JOIN php_archive.ecomm_coupon c ON c.id = cp.coupon_id AND c.product_specific = 1
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = cp.product_id);
SELECT @b = COUNT(*) FROM dbo.DiscountProducts WHERE DiscountId IN (SELECT php_archive.g('ecomm_coupon', id) FROM php_archive.ecomm_coupon);
EXEC php_archive.check_add 'M07', N'Coupon product lists', @a, @b, N'Only product-specific coupons, live products';
SELECT @a = COUNT(*) FROM php_archive.ecomm_price_rule WHERE ISNULL(discount_amount, 0) > 0; SELECT @b = COUNT(*) FROM dbo.PriceRules WHERE Id IN (SELECT php_archive.g('ecomm_price_rule', id) FROM php_archive.ecomm_price_rule);
EXEC php_archive.check_add 'M07', N'Price rules', @a, @b, N'Live has 1 inactive "Test" rule at 0% (kept in php_archive)';

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M07' ORDER BY item;
GO
