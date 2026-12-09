/* =====================================================================================
 PHP data migration - M05 Customers. Needs 00_Prepare, M01, M02, files.js manifest. Safe to re-run.

 ecomm_customer -> Users (login: email + bcrypt hash, upgraded on first login) + Customers (profile)
                   + UserRoles (Customer). 12 emails appear on two PHP accounts: each pair becomes one
                   login (the most recently updated account wins); both PHP ids point at it, so their
                   orders and addresses all land on the same customer. A customer whose email is
                   already a staff login is attached to that login.
 ecomm_customer_address -> Addresses + CustomerAddresses (default billing / shipping flags); the 1,436
                   addresses with no customer are kept as Addresses.
 ecomm_customer_custom_attribute(+_choice) -> CustomerAttributes(+Choices); the two values sit in
                   Customers.AllowRestrictedCapacityPurchases and Customers.LongText.
 customer_documents -> CustomerDocuments (private files copied by "files.js copy").
 customer_blacklist(+_log) -> CustomerBlacklist / CustomerBlacklistEvents; suppression_list ->
 MarketingSuppressions; event_tracking (contact-form submissions) -> ContactUsEnquiries.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);
DECLARE @defaultGroup uniqueidentifier = (SELECT TOP 1 Id FROM dbo.CustomerGroups WHERE IsDefault = 1 AND Deleted = 0);
DECLARE @customerRole uniqueidentifier = (SELECT Id FROM dbo.Roles WHERE NormalizedName = N'CUSTOMER');

/* ---- Customer id map --------------------------------------------------------------------------- */
IF OBJECT_ID(N'php_archive._map_customer') IS NOT NULL DROP TABLE php_archive._map_customer;
CREATE TABLE php_archive._map_customer (php_id int NOT NULL PRIMARY KEY, survivor_php_id int NOT NULL,
    customer_id uniqueidentifier NOT NULL, user_id uniqueidentifier NOT NULL, email nvarchar(256) NOT NULL, merged bit NOT NULL);

WITH ranked AS (
    SELECT c.id, LOWER(LTRIM(RTRIM(c.email))) AS email,
           FIRST_VALUE(c.id) OVER (PARTITION BY LOWER(LTRIM(RTRIM(c.email))) ORDER BY ISNULL(c.updated_at, c.created_at) DESC, c.id DESC) AS survivor,
           COUNT(*) OVER (PARTITION BY LOWER(LTRIM(RTRIM(c.email)))) AS n
    FROM php_archive.ecomm_customer c
)
INSERT php_archive._map_customer (php_id, survivor_php_id, customer_id, user_id, email, merged)
SELECT r.id, r.survivor, php_archive.g('ecomm_customer', r.survivor),
       ISNULL(u.Id, php_archive.g('ecomm_customer_user', r.survivor)), r.email, CASE WHEN r.n > 1 THEN 1 ELSE 0 END
FROM ranked r
OUTER APPLY (SELECT TOP 1 Id FROM dbo.Users WHERE Email = r.email AND Deleted = 0
             AND Id <> php_archive.g('ecomm_customer_user', r.survivor)) u;

/* ---- Users (logins) ---------------------------------------------------------------------------- */
INSERT dbo.Users (Id, Username, Email, PasswordHash, EmailVerified, IsActive, LastLoginOnUtc, Deleted, CreatedOnUtc, UpdatedOnUtc, FirstName, LastName)
SELECT m.user_id, m.email, m.email, c.hash, 1, CASE WHEN c.status = 1 THEN 1 ELSE 0 END, NULL, 0,
       ISNULL(php_archive.utc(c.created_at), @now), ISNULL(php_archive.utc(c.updated_at), @now),
       LEFT(php_archive.nz(c.first_name), 100), LEFT(php_archive.nz(c.last_name), 100)
FROM php_archive._map_customer m
JOIN php_archive.ecomm_customer c ON c.id = m.php_id
WHERE m.php_id = m.survivor_php_id
  AND NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Id = m.user_id);

INSERT dbo.UserRoles (UserId, RoleId, AssignedOnUtc)
SELECT DISTINCT m.user_id, @customerRole, @now
FROM php_archive._map_customer m
WHERE @customerRole IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.UserRoles x WHERE x.UserId = m.user_id AND x.RoleId = @customerRole);

/* ---- Customers (profiles) ---------------------------------------------------------------------- */
INSERT dbo.Customers (Id, UserId, FirstName, LastName, PhoneNumber, IsTaxExempt, TaxExemptionCertificate, VatId, WhatsAppOptIn,
                      Deleted, CreatedOnUtc, UpdatedOnUtc, CustomerGroupId, AllowRestrictedCapacityPurchases, LongText,
                      IsShippingRestrictionExempt, IsBlacklisted, TaxExemptReason)
SELECT m.customer_id, m.user_id, LEFT(ISNULL(php_archive.nz(c.first_name), N''), 200), LEFT(ISNULL(php_archive.nz(c.last_name), N''), 200),
       NULL, CASE WHEN php_archive.nz(c.tax_exempt_reason) IS NOT NULL THEN 1 ELSE 0 END, NULL, LEFT(php_archive.nz(c.tax_vat_number), 64), 0,
       0, ISNULL(php_archive.utc(c.created_at), @now), ISNULL(php_archive.utc(c.updated_at), @now),
       ISNULL(g.net_id, @defaultGroup), CASE WHEN c.custom_varchar_1 = N'Yes' THEN 1 ELSE 0 END, LEFT(php_archive.nz(c.custom_longtext_1), 4000),
       0, 0, LEFT(php_archive.nz(c.tax_exempt_reason), 500)
FROM php_archive._map_customer m
JOIN php_archive.ecomm_customer c ON c.id = m.php_id
LEFT JOIN php_archive._map_group g ON g.php_id = c.group_id
WHERE m.php_id = m.survivor_php_id
  AND NOT EXISTS (SELECT 1 FROM dbo.Customers x WHERE x.Id = m.customer_id);

/* ---- Customer attribute definitions ------------------------------------------------------------ */
INSERT dbo.CustomerAttributes (Id, Name, Code, Type, IsRequired, IsActive, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('ecomm_customer_custom_attribute', a.id), a.name, a.code,
       CASE a.type WHEN N'dropdown' THEN 0 WHEN N'textfield' THEN 1 WHEN N'textarea' THEN 2 ELSE 3 END,
       CASE WHEN a.required = 1 THEN 1 ELSE 0 END, CASE WHEN a.active = 1 THEN 1 ELSE 0 END,
       ISNULL(php_archive.utc(a.created_at), @now), @now
FROM php_archive.ecomm_customer_custom_attribute a
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerAttributes x WHERE x.Code = a.code);

INSERT dbo.CustomerAttributeChoices (Id, CustomerAttributeId, Value, SortOrder)
SELECT php_archive.g('ecomm_customer_custom_attribute_choice', ch.id), x.Id, ch.value, ch.id
FROM php_archive.ecomm_customer_custom_attribute_choice ch
JOIN php_archive.ecomm_customer_custom_attribute a ON a.id = ch.attribute_id
JOIN dbo.CustomerAttributes x ON x.Code = a.code
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerAttributeChoices y WHERE y.CustomerAttributeId = x.Id AND y.Value = ch.value);

/* ---- Addresses --------------------------------------------------------------------------------- */
INSERT dbo.Addresses (Id, FirstName, LastName, Company, AddressLine1, AddressLine2, City, StateProvince, PostalCode, CountryCode,
                      PhoneNumber, Deleted, CreatedOnUtc, UpdatedOnUtc, Email)
SELECT php_archive.g('ecomm_customer_address', a.id), LEFT(php_archive.nz(a.first_name), 200), LEFT(php_archive.nz(a.last_name), 200),
       LEFT(php_archive.nz(a.company), 200), LEFT(ISNULL(php_archive.nz(a.address), N''), 255), LEFT(php_archive.nz(a.address2), 255),
       LEFT(ISNULL(php_archive.nz(a.city), N''), 120), LEFT(php_archive.nz(a.state), 120), LEFT(ISNULL(php_archive.nz(a.zip), N''), 20),
       LEFT(ISNULL(php_archive.nz(a.country), N'US'), 2), LEFT(php_archive.nz(a.phone), 50), 0,
       ISNULL(php_archive.utc(a.created_at), @now), ISNULL(php_archive.utc(a.updated_at), @now), NULL
FROM php_archive.ecomm_customer_address a
WHERE NOT EXISTS (SELECT 1 FROM dbo.Addresses x WHERE x.Id = php_archive.g('ecomm_customer_address', a.id));

-- Address book links: default billing -> Billing row, default shipping -> Shipping row, neither -> Shipping row.
-- .NET allows one default per customer and type, so when PHP marks several (or two accounts were merged) the newest wins.
IF OBJECT_ID(N'tempdb..#ca') IS NOT NULL DROP TABLE #ca;
SELECT php_archive.gs('customer_address', CONCAT(a.id, ':', t.addr_type)) AS id, m.customer_id, php_archive.g('ecomm_customer_address', a.id) AS address_id,
       t.addr_type, t.is_default, ISNULL(php_archive.utc(a.created_at), @now) AS created, ISNULL(php_archive.utc(a.updated_at), @now) AS updated, a.id AS php_id
INTO #ca
FROM php_archive.ecomm_customer_address a
JOIN php_archive._map_customer m ON m.php_id = a.customer_id
CROSS APPLY (
    SELECT 1 AS addr_type, 1 AS is_default WHERE a.default_billing = 1
    UNION ALL SELECT 0, 1 WHERE a.default_shipping = 1
    UNION ALL SELECT 0, 0 WHERE ISNULL(a.default_billing, 0) = 0 AND ISNULL(a.default_shipping, 0) = 0
) t;

INSERT dbo.CustomerAddresses (Id, CustomerId, AddressId, AddressType, IsDefault, Deleted, CreatedOnUtc, UpdatedOnUtc)
SELECT c.id, c.customer_id, c.address_id, c.addr_type,
       CASE WHEN c.is_default = 1
             AND ROW_NUMBER() OVER (PARTITION BY c.customer_id, c.addr_type, c.is_default ORDER BY c.updated DESC, c.php_id DESC) = 1
             AND NOT EXISTS (SELECT 1 FROM dbo.CustomerAddresses d WHERE d.CustomerId = c.customer_id AND d.AddressType = c.addr_type AND d.IsDefault = 1 AND d.Deleted = 0)
            THEN 1 ELSE 0 END,
       0, c.created, c.updated
FROM #ca c
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerAddresses x WHERE x.Id = c.id);

-- Phone on the profile = default billing phone.
UPDATE c SET PhoneNumber = x.phone
FROM dbo.Customers c
CROSS APPLY (SELECT TOP 1 ad.PhoneNumber AS phone FROM dbo.CustomerAddresses ca JOIN dbo.Addresses ad ON ad.Id = ca.AddressId
             WHERE ca.CustomerId = c.Id AND ca.AddressType = 1 AND ca.IsDefault = 1 AND ad.PhoneNumber IS NOT NULL) x
WHERE c.PhoneNumber IS NULL AND c.Id IN (SELECT customer_id FROM php_archive._map_customer);

/* ---- Customer documents (private) -------------------------------------------------------------- */
IF OBJECT_ID(N'php_archive._map_customer_document') IS NOT NULL DROP TABLE php_archive._map_customer_document;
SELECT d.id AS php_id, d.file_path AS php_source,
       N'customer-documents/' + LOWER(REPLACE(CONVERT(nvarchar(36), m.customer_id), N'-', N'')) + N'/' + d.stored_name AS StorageKey,
       f.mime, f.size_bytes
INTO php_archive._map_customer_document
FROM php_archive.customer_documents d
JOIN php_archive._map_customer m ON m.php_id = d.customer_id
JOIN php_archive._files f ON f.folder = N'customer_documents' AND N'customer_documents/' + f.name = d.file_path;

INSERT dbo.CustomerDocuments (Id, CustomerId, DocumentType, OriginalFileName, StorageKey, MimeType, FileSizeBytes, Note, Deleted,
                              DeletedById, CreatedById, CreatedOnUtc, UpdatedById, UpdatedOnUtc, DeletedOnUtc)
SELECT php_archive.g('customer_documents', d.id), m.customer_id,
       CASE d.document_name WHEN N'Firearm License / Permit' THEN 1 WHEN N'Military ID' THEN 2 WHEN N'Law Enforcement ID' THEN 3
            WHEN N'Drivers License' THEN 4 WHEN N'Government Issued Photo ID' THEN 5 WHEN N'Firearm Training Certificate' THEN 6
            WHEN N'License Copy' THEN 7 WHEN N'Address Proof' THEN 8 ELSE 9 END,
       LEFT(ISNULL(php_archive.nz(d.original_name), d.stored_name), 255), md.StorageKey, md.mime, ISNULL(md.size_bytes, d.file_size),
       LEFT(php_archive.nz(d.note), 2000), CASE WHEN d.deleted_at IS NOT NULL THEN 1 ELSE 0 END,
       (SELECT net_id FROM php_archive._map_admin WHERE php_id = d.deleted_by),
       (SELECT net_id FROM php_archive._map_admin WHERE php_id = d.created_by), ISNULL(php_archive.utc(d.created_at), @now),
       (SELECT net_id FROM php_archive._map_admin WHERE php_id = d.updated_by), ISNULL(php_archive.utc(d.updated_at), @now),
       php_archive.utc(d.deleted_at)
FROM php_archive.customer_documents d
JOIN php_archive._map_customer m ON m.php_id = d.customer_id
JOIN php_archive._map_customer_document md ON md.php_id = d.id
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerDocuments x WHERE x.Id = php_archive.g('customer_documents', d.id));

/* ---- Blacklist --------------------------------------------------------------------------------- */
INSERT dbo.CustomerBlacklist (Id, FirstName, LastName, Email, Reason, Status, CreatedOnUtc, UpdatedOnUtc, CustomerId, Source, Notes)
SELECT php_archive.g('customer_blacklist', b.id), LEFT(php_archive.nz(b.first_name), 100), LEFT(php_archive.nz(b.last_name), 100),
       LEFT(LOWER(php_archive.nz(b.email)), 256), LEFT(php_archive.nz(b.reason), 1000),
       CASE WHEN b.status = N'blocked' AND b.deleted_at IS NULL THEN 0 ELSE 1 END,
       ISNULL(php_archive.utc(b.created_at), @now), ISNULL(php_archive.utc(b.updated_at), @now),
       (SELECT TOP 1 customer_id FROM php_archive._map_customer WHERE email = LOWER(LTRIM(RTRIM(b.email)))), N'php', php_archive.nz(b.notes)
FROM php_archive.customer_blacklist b
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerBlacklist x WHERE x.Id = php_archive.g('customer_blacklist', b.id));

INSERT dbo.CustomerBlacklistEvents (Id, SubjectKey, BlacklistEntryId, CustomerId, FirstName, LastName, Email, Action, Reason, AtUtc,
                                    CreatedById, CreatedOnUtc, UpdatedOnUtc, ActorName, IpAddress, Note)
SELECT php_archive.g('customer_blacklist_log', l.id),
       LEFT(COALESCE(LOWER(php_archive.nz(l.email)), N'name:' + LOWER(LTRIM(RTRIM(CONCAT(l.first_name, N' ', l.last_name))))), 300),
       CASE WHEN EXISTS (SELECT 1 FROM php_archive.customer_blacklist b WHERE b.id = l.blacklist_id) THEN php_archive.g('customer_blacklist', l.blacklist_id) END,
       (SELECT TOP 1 customer_id FROM php_archive._map_customer WHERE email = LOWER(LTRIM(RTRIM(l.email)))),
       LEFT(php_archive.nz(l.first_name), 100), LEFT(php_archive.nz(l.last_name), 100), LEFT(LOWER(php_archive.nz(l.email)), 256),
       CASE WHEN l.action = N'unblocked' THEN 1 ELSE 0 END, LEFT(php_archive.nz(l.reason), 1000), ISNULL(php_archive.utc(l.created_at), @now),
       (SELECT net_id FROM php_archive._map_admin WHERE php_id = l.admin_user_id), ISNULL(php_archive.utc(l.created_at), @now), @now,
       LEFT(php_archive.nz(l.admin_name), 200), LEFT(php_archive.nz(l.ip_address), 45), LEFT(php_archive.nz(l.note), 2000)
FROM php_archive.customer_blacklist_log l
WHERE NOT EXISTS (SELECT 1 FROM dbo.CustomerBlacklistEvents x WHERE x.Id = php_archive.g('customer_blacklist_log', l.id));

UPDATE c SET IsBlacklisted = 1
FROM dbo.Customers c
WHERE c.IsBlacklisted = 0 AND EXISTS (SELECT 1 FROM dbo.CustomerBlacklist b WHERE b.CustomerId = c.Id AND b.Status = 0);

/* ---- Email suppressions, contact-form submissions ----------------------------------------------- */
INSERT dbo.MarketingSuppressions (Id, RecipientEmail, SuppressedOnUtc, Source)
SELECT php_archive.g('suppression_list', MIN(s.id)), LOWER(LTRIM(RTRIM(s.email))), ISNULL(php_archive.utc(MIN(s.created_at)), @now), N'php-import'
FROM php_archive.suppression_list s
WHERE php_archive.nz(s.email) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.MarketingSuppressions x WHERE x.RecipientEmail = LOWER(LTRIM(RTRIM(s.email))))
GROUP BY LOWER(LTRIM(RTRIM(s.email)));

INSERT dbo.ContactUsEnquiries (Id, FirstName, LastName, Email, PhoneNumber, Comments, Deleted, CreatedOnUtc, UpdatedOnUtc, IpAddress, SourceUrl)
SELECT php_archive.g('event_tracking', e.id),
       LEFT(CASE WHEN CHARINDEX(N' ', LTRIM(e.reference)) > 0 THEN LEFT(LTRIM(e.reference), CHARINDEX(N' ', LTRIM(e.reference)) - 1) ELSE ISNULL(LTRIM(e.reference), N'') END, 200),
       LEFT(CASE WHEN CHARINDEX(N' ', LTRIM(e.reference)) > 0 THEN LTRIM(SUBSTRING(LTRIM(e.reference), CHARINDEX(N' ', LTRIM(e.reference)) + 1, 400)) ELSE N'' END, 200),
       LEFT(ISNULL(php_archive.nz(e.value), N''), 256), NULL, NULL, 0,
       ISNULL(php_archive.utc(e.created_at), @now), ISNULL(php_archive.utc(e.updated_at), @now), LEFT(php_archive.nz(e.ip_address), 45), LEFT(php_archive.nz(e.url), 2000)
FROM php_archive.event_tracking e
WHERE NOT EXISTS (SELECT 1 FROM dbo.ContactUsEnquiries x WHERE x.Id = php_archive.g('event_tracking', e.id));

/* ---- Report ------------------------------------------------------------------------------------ */
DECLARE @a decimal(19,2), @b decimal(19,2), @n nvarchar(1000);
SELECT @a = COUNT(*) FROM php_archive.ecomm_customer; SELECT @b = COUNT(DISTINCT customer_id) FROM php_archive._map_customer m WHERE EXISTS (SELECT 1 FROM dbo.Customers c WHERE c.Id = m.customer_id);
SELECT @n = CONCAT(COUNT(*) - COUNT(DISTINCT customer_id), N' duplicate-email accounts merged into the matching login') FROM php_archive._map_customer;
EXEC php_archive.check_add 'M05', N'Customers', @a, @b, @n;
SELECT @a = COUNT(*) FROM php_archive.ecomm_customer_address; SELECT @b = COUNT(*) FROM dbo.Addresses WHERE Id IN (SELECT php_archive.g('ecomm_customer_address', id) FROM php_archive.ecomm_customer_address);
EXEC php_archive.check_add 'M05', N'Addresses', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.ecomm_customer_address a WHERE EXISTS (SELECT 1 FROM php_archive._map_customer m WHERE m.php_id = a.customer_id);
SELECT @b = COUNT(DISTINCT AddressId) FROM dbo.CustomerAddresses WHERE CustomerId IN (SELECT customer_id FROM php_archive._map_customer);
EXEC php_archive.check_add 'M05', N'Addresses linked to a customer', @a, @b, N'The rest have no customer in PHP (kept as Addresses)';
SELECT @a = COUNT(*) FROM php_archive.customer_documents; SELECT @b = COUNT(*) FROM dbo.CustomerDocuments WHERE Id IN (SELECT php_archive.g('customer_documents', id) FROM php_archive.customer_documents);
EXEC php_archive.check_add 'M05', N'Customer documents', @a, @b, N'Missing = rows whose file is not in PHP storage (doc 1 was deleted in PHP); files with no row go to php-unreferenced';
SELECT @a = COUNT(*) FROM php_archive.customer_blacklist; SELECT @b = COUNT(*) FROM dbo.CustomerBlacklist WHERE Source = N'php';
EXEC php_archive.check_add 'M05', N'Blacklist entries', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.customer_blacklist_log; SELECT @b = COUNT(*) FROM dbo.CustomerBlacklistEvents WHERE Id IN (SELECT php_archive.g('customer_blacklist_log', id) FROM php_archive.customer_blacklist_log);
EXEC php_archive.check_add 'M05', N'Blacklist history', @a, @b;
SELECT @a = COUNT(DISTINCT LOWER(LTRIM(RTRIM(email)))) FROM php_archive.suppression_list WHERE php_archive.nz(email) IS NOT NULL; SELECT @b = COUNT(*) FROM dbo.MarketingSuppressions WHERE Source = N'php-import';
EXEC php_archive.check_add 'M05', N'Email suppressions (distinct emails)', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.event_tracking; SELECT @b = COUNT(*) FROM dbo.ContactUsEnquiries WHERE Id IN (SELECT php_archive.g('event_tracking', id) FROM php_archive.event_tracking);
EXEC php_archive.check_add 'M05', N'Contact-form submissions', @a, @b;

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M05' ORDER BY item;
GO
