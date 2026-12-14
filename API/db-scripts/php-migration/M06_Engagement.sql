/* =====================================================================================
 PHP data migration - M06 Reviews, wishlists, stock alerts, newsletter, follow-ups.
 Needs 00_Prepare, M03, M05. Safe to re-run.

 ecomm_review -> ProductReviews (display_name -> ReviewerName, reply -> Reply; no review has media);
 ecomm_wishlist -> Wishlists (one per customer) + WishlistItems; ecomm_stock_notification -> StockNotifications;
 emailz_direct_data (newsletter sign-ups) -> CMSNewsletterSubscriptions;
 ecomm_followup_rule / _log -> FollowUpRules / FollowUpLog.
 Rows whose product or customer was deleted in PHP cannot reference a .NET row; they stay in php_archive
 and are counted in the report.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);

/* ---- Reviews ----------------------------------------------------------------------------------- */
INSERT dbo.ProductReviews (Id, ProductId, CustomerId, Rating, Title, Body, Status, ReviewerName, ModeratedOnUtc, ModeratedById,
                           Deleted, CreatedOnUtc, UpdatedOnUtc, Reply)
SELECT php_archive.g('ecomm_review', r.id), php_archive.g('ecomm_product', r.product_id), m.customer_id,
       CASE WHEN r.rating BETWEEN 1 AND 5 THEN r.rating WHEN r.rating > 5 THEN 5 ELSE 1 END, NULL,
       LEFT(ISNULL(php_archive.nz(r.review), N''), 4000), CASE WHEN r.approved = 1 THEN 1 ELSE 0 END,
       LEFT(ISNULL(php_archive.nz(r.display_name), N'Customer'), 200),
       CASE WHEN r.approved = 1 THEN ISNULL(php_archive.utc(r.updated_at), @now) END, NULL, 0,
       ISNULL(php_archive.utc(r.created_at), @now), ISNULL(php_archive.utc(r.updated_at), @now), php_archive.nz(r.reply)
FROM php_archive.ecomm_review r
JOIN php_archive._map_customer m ON m.php_id = r.customer_id
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.ProductReviews x WHERE x.Id = php_archive.g('ecomm_review', r.id));

/* ---- Wishlists --------------------------------------------------------------------------------- */
INSERT dbo.Wishlists (Id, CustomerId, Deleted, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('wishlist', CONVERT(nvarchar(36), m.customer_id)), m.customer_id, 0,
       ISNULL(php_archive.utc(MIN(w.created_at)), @now), ISNULL(php_archive.utc(MAX(w.updated_at)), @now)
FROM php_archive.ecomm_wishlist w
JOIN php_archive._map_customer m ON m.php_id = w.customer_id
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = w.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.Wishlists x WHERE x.CustomerId = m.customer_id AND x.Deleted = 0)
GROUP BY m.customer_id;

INSERT dbo.WishlistItems (Id, WishlistId, ProductId, ProductVariantId, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_wishlist', MIN(w.id)), wl.Id, php_archive.g('ecomm_product', w.product_id), NULL,
       ISNULL(php_archive.utc(MIN(w.created_at)), @now), @now
FROM php_archive.ecomm_wishlist w
JOIN php_archive._map_customer m ON m.php_id = w.customer_id
CROSS APPLY (SELECT TOP 1 Id FROM dbo.Wishlists x WHERE x.CustomerId = m.customer_id AND x.Deleted = 0 ORDER BY CreatedOnUtc) wl
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = w.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.WishlistItems i WHERE i.WishlistId = wl.Id AND i.ProductId = php_archive.g('ecomm_product', w.product_id))
GROUP BY wl.Id, w.product_id;

/* ---- Back-in-stock sign-ups -------------------------------------------------------------------- */
INSERT dbo.StockNotifications (Id, ProductId, CustomerId, SignedUpOnUtc, SentOnUtc, Status, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_stock_notification', s.id), php_archive.g('ecomm_product', s.product_id), m.customer_id,
       COALESCE(php_archive.unix(s.sign_date), php_archive.utc(s.created_at), @now), php_archive.unix(s.sent_date),
       CASE s.status WHEN 0 THEN N'Pending' WHEN 1 THEN N'Queued' WHEN 2 THEN N'Sent' ELSE CONVERT(nvarchar(20), s.status) END,
       ISNULL(php_archive.utc(s.created_at), @now), ISNULL(php_archive.utc(s.updated_at), @now)
FROM php_archive.ecomm_stock_notification s
LEFT JOIN php_archive._map_customer m ON m.php_id = s.customer_id
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = s.product_id)
  AND NOT EXISTS (SELECT 1 FROM dbo.StockNotifications x WHERE x.Id = php_archive.g('ecomm_stock_notification', s.id));

/* ---- Newsletter sign-ups ----------------------------------------------------------------------- */
INSERT dbo.CMSNewsletterSubscriptions (Id, Email, Status, ConfirmedOnUtc, UnsubscribedOnUtc, Source, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('emailz_direct_data', MIN(e.id)), LEFT(LOWER(LTRIM(RTRIM(e.email_address))), 256), 1, NULL, NULL, N'php-emailz',
       ISNULL(php_archive.utc(MIN(e.created_at)), @now), ISNULL(php_archive.utc(MAX(e.updated_at)), @now)
FROM php_archive.emailz_direct_data e
WHERE php_archive.nz(e.email_address) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.CMSNewsletterSubscriptions x WHERE x.Email = LEFT(LOWER(LTRIM(RTRIM(e.email_address))), 256))
GROUP BY LEFT(LOWER(LTRIM(RTRIM(e.email_address))), 256);

/* ---- Follow-up emails -------------------------------------------------------------------------- */
-- PHP template files become the Followup Emails templates. The review rule never sent on the PHP site (its 8-day delay was
-- outside its 36-hour look-back), so it arrives switched off. Coupons and log orders are linked in M08 (after M07 / orders).
INSERT dbo.FollowUpRules (Id, Name, IsActive, Type, StartDateUtc, EndDateUtc, SendDays, SendHours, SendMinutes, TemplateKey,
                          CopyEmail, SenderName, SenderEmail, Subject, CouponPrefix, CancelOnNewerOrder, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_followup_rule', r.id), r.name,
       CASE WHEN r.status = 1 AND LOWER(r.type) <> N'review' THEN 1 ELSE 0 END,
       CASE LOWER(LTRIM(RTRIM(ISNULL(r.type, N'')))) WHEN N'review' THEN N'review' WHEN N'followup' THEN N'followup' ELSE N'abandoned' END,
       php_archive.unix(NULLIF(r.start_date, 0)), php_archive.unix(NULLIF(r.end_date, 0)),
       ISNULL(r.send_days, 0), ISNULL(r.send_hours, 0), ISNULL(r.send_minutes, 0),
       CASE php_archive.nz(r.template_file) WHEN N'followUp' THEN N'followup.order' WHEN N'review' THEN N'followup.review'
            WHEN N'abandonedCart' THEN N'followup.abandoned-cart'
            ELSE CASE LOWER(r.type) WHEN N'review' THEN N'followup.review' WHEN N'followup' THEN N'followup.order' ELSE N'followup.abandoned-cart' END END,
       LEFT(REPLACE(php_archive.nz(r.copy_email), N' ', N''), 255),
       LEFT(php_archive.nz(r.sender_name), 200), LEFT(php_archive.nz(r.sender_email), 256), LEFT(php_archive.nz(r.sender_subject), 500),
       LEFT(php_archive.nz(r.coupon_prefix), 20),
       CASE WHEN r.order_cancels = 1 THEN 1 ELSE 0 END, ISNULL(php_archive.utc(r.created_at), @now), ISNULL(php_archive.utc(r.updated_at), @now)
FROM php_archive.ecomm_followup_rule r
WHERE NOT EXISTS (SELECT 1 FROM dbo.FollowUpRules x WHERE x.Id = php_archive.g('ecomm_followup_rule', r.id));

INSERT dbo.FollowUpLog (Id, RuleId, SentOnUtc, Type, Email, CartReference)
SELECT php_archive.g('ecomm_followup_log', l.id), php_archive.g('ecomm_followup_rule', l.rule_id),
       COALESCE(php_archive.unix(l.sent), php_archive.utc(l.created_at), @now),
       CASE LOWER(LTRIM(RTRIM(ISNULL(l.type, r0.type)))) WHEN N'review' THEN N'review' WHEN N'followup' THEN N'followup' ELSE N'abandoned' END, LEFT(ISNULL(php_archive.nz(l.email), N''), 256),
       LEFT(php_archive.nz(l.quote_id), 100)
FROM php_archive.ecomm_followup_log l
JOIN php_archive.ecomm_followup_rule r0 ON r0.id = l.rule_id
WHERE 1 = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.FollowUpLog x WHERE x.Id = php_archive.g('ecomm_followup_log', l.id));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2), @n nvarchar(400);
SELECT @n = CONCAT((SELECT COUNT(*) FROM php_archive.ecomm_review), N' PHP rows; the rest are for deleted products');
SELECT @a = COUNT(*) FROM php_archive.ecomm_review r WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = r.product_id);
SELECT @b = COUNT(*) FROM dbo.ProductReviews WHERE Id IN (SELECT php_archive.g('ecomm_review', id) FROM php_archive.ecomm_review);
EXEC php_archive.check_add 'M06', N'Reviews (live products)', @a, @b, @n;

SELECT @a = COUNT(DISTINCT CONCAT(m.customer_id, ':', w.product_id)) FROM php_archive.ecomm_wishlist w JOIN php_archive._map_customer m ON m.php_id = w.customer_id
WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = w.product_id);
SELECT @b = COUNT(*) FROM dbo.WishlistItems i JOIN dbo.Wishlists w ON w.Id = i.WishlistId WHERE w.CustomerId IN (SELECT customer_id FROM php_archive._map_customer);
SELECT @n = CONCAT((SELECT COUNT(*) FROM php_archive.ecomm_wishlist), N' PHP rows; the rest are deleted products/customers or duplicates');
EXEC php_archive.check_add 'M06', N'Wishlist items', @a, @b, @n;

SELECT @a = COUNT(*) FROM php_archive.ecomm_stock_notification s WHERE EXISTS (SELECT 1 FROM php_archive.ecomm_product p WHERE p.id = s.product_id);
SELECT @b = COUNT(*) FROM dbo.StockNotifications WHERE Id IN (SELECT php_archive.g('ecomm_stock_notification', id) FROM php_archive.ecomm_stock_notification);
SELECT @n = CONCAT((SELECT COUNT(*) FROM php_archive.ecomm_stock_notification), N' PHP rows; the rest are for deleted products');
EXEC php_archive.check_add 'M06', N'Back-in-stock sign-ups (live products)', @a, @b, @n;

SELECT @a = COUNT(DISTINCT LOWER(LTRIM(RTRIM(email_address)))) FROM php_archive.emailz_direct_data WHERE php_archive.nz(email_address) IS NOT NULL;
SELECT @b = COUNT(*) FROM dbo.CMSNewsletterSubscriptions WHERE Source = N'php-emailz';
EXEC php_archive.check_add 'M06', N'Newsletter sign-ups (distinct emails)', @a, @b;

SELECT @a = COUNT(*) FROM php_archive.ecomm_followup_rule; SELECT @b = COUNT(*) FROM dbo.FollowUpRules;
EXEC php_archive.check_add 'M06', N'Follow-up rules', @a, @b, N'Sent by Followup Emails (FollowupEmailWorker); the PHP review rule is imported switched off';
SELECT @a = COUNT(*) FROM php_archive.ecomm_followup_log; SELECT @b = COUNT(*) FROM dbo.FollowUpLog;
EXEC php_archive.check_add 'M06', N'Follow-up email log', @a, @b;

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M06' ORDER BY item;
GO
