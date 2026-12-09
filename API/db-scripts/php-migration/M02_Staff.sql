/* =====================================================================================
 PHP data migration - M02 Staff and security. Needs 00_Prepare. Safe to re-run.

 admin_user -> Users (bcrypt hash kept; the API upgrades it on first login), admin_role -> Roles,
 admin_user_role -> UserRoles, firewall + two_factor_ip_address -> TrustedLoginIps, api_key -> ApiKeys.
 PHP roles 1 (Admin) and 1000 (Admin User) are full access (app/Http/Middleware/RoleAuth.php), so they
 map to the built-in SuperAdmin and TenantAdmin roles. Other PHP roles become .NET roles with the
 matching modules. The PHP API key keeps working: .NET stores SHA-256 of the same key.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;

DECLARE @now datetime2(7) = (SELECT RunUtc FROM php_archive._ctx);

/* ---- Roles ------------------------------------------------------------------------------------ */
DECLARE @role TABLE (php_id int, name nvarchar(100), modules nvarchar(max));
INSERT @role VALUES
 (1, N'SuperAdmin', NULL), (1000, N'TenantAdmin', NULL),
 (200, N'Orders', N'["Orders","Inquiries"]'), (300, N'Catalog', N'["Catalog","Inventory"]'),
 (400, N'Shipping', N'["Shipping"]'), (500, N'Payments', N'["Payments"]'), (600, N'Customers', N'["Customers"]'),
 (700, N'Taxes', N'["Tax"]'), (800, N'Promotions', N'["Promotions"]'), (900, N'Follow Up Emails', N'["EmailTemplates"]'),
 (1100, N'Reports', N'["Dashboard"]'), (1200, N'Data', N'["Catalog"]'), (1300, N'Cache', N'["Settings"]'),
 (1400, N'Exports', N'["Orders","Catalog","Customers"]'), (1500, N'Redirects', N'["Cms"]'),
 (1600, N'Gift Certificates', N'["GiftCertificates"]'), (1700, N'Search Terms', N'["Catalog"]'),
 (1800, N'Emails', N'["EmailTemplates","EmailLog"]'), (1900, N'Layout', N'["Cms"]');

INSERT dbo.Roles (Id, Name, NormalizedName, Description, IsSystemRole, CreatedOnUtc, UpdatedOnUtc, AccessibleModules)
SELECT php_archive.g('admin_role', r.id), m.name, UPPER(m.name), N'Migrated from the PHP admin role "' + r.role + N'"', 0,
       @now, @now, m.modules
FROM php_archive.admin_role r
JOIN @role m ON m.php_id = r.id
WHERE m.modules IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Roles x WHERE x.NormalizedName = UPPER(m.name));

IF OBJECT_ID(N'php_archive._map_role') IS NOT NULL DROP TABLE php_archive._map_role;
SELECT r.id AS php_id, x.Id AS net_id
INTO php_archive._map_role
FROM php_archive.admin_role r
JOIN @role m ON m.php_id = r.id
JOIN dbo.Roles x ON x.NormalizedName = UPPER(m.name);

/* ---- Staff users ------------------------------------------------------------------------------ */
IF OBJECT_ID(N'php_archive._map_admin') IS NOT NULL DROP TABLE php_archive._map_admin;
CREATE TABLE php_archive._map_admin (php_id int NOT NULL PRIMARY KEY, net_id uniqueidentifier NOT NULL);

INSERT php_archive._map_admin (php_id, net_id)
SELECT a.id, ISNULL(u.Id, php_archive.g('admin_user', a.id))
FROM php_archive.admin_user a
OUTER APPLY (SELECT TOP 1 Id FROM dbo.Users WHERE Email = a.email AND Deleted = 0) u;

INSERT dbo.Users (Id, Username, Email, PasswordHash, EmailVerified, IsActive, LastLoginOnUtc, Deleted, CreatedOnUtc, UpdatedOnUtc, FirstName, LastName)
SELECT m.net_id, LOWER(a.email), LOWER(a.email), a.password, 1, CASE WHEN a.status = 1 THEN 1 ELSE 0 END, NULL, 0,
       ISNULL(php_archive.utc(a.created_at), @now), @now, php_archive.nz(a.first_name), php_archive.nz(a.last_name)
FROM php_archive.admin_user a
JOIN php_archive._map_admin m ON m.php_id = a.id
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Id = m.net_id);

-- Users that already existed (same email): fill the name only.
UPDATE u SET FirstName = ISNULL(u.FirstName, php_archive.nz(a.first_name)), LastName = ISNULL(u.LastName, php_archive.nz(a.last_name))
FROM dbo.Users u JOIN php_archive._map_admin m ON m.net_id = u.Id JOIN php_archive.admin_user a ON a.id = m.php_id;

INSERT dbo.UserRoles (UserId, RoleId, AssignedOnUtc)
SELECT DISTINCT ma.net_id, mr.net_id, ISNULL(php_archive.utc(MIN(ur.created_at)), @now)
FROM php_archive.admin_user_role ur
JOIN php_archive._map_admin ma ON ma.php_id = ur.user_id
JOIN php_archive._map_role mr ON mr.php_id = ur.role_id
WHERE NOT EXISTS (SELECT 1 FROM dbo.UserRoles x WHERE x.UserId = ma.net_id AND x.RoleId = mr.net_id)
GROUP BY ma.net_id, mr.net_id;

/* ---- Trusted login IPs (PHP firewall whitelist + remembered 2FA IPs) -------------------------- */
INSERT dbo.TrustedLoginIps (Id, IpAddress, ValidUntilUtc, AuthenticatedUserId, Note, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.gs('trusted_ip', ip), ip, NULL, NULL, LEFT(note, 200), created, @now
FROM (
    SELECT f.ip_address AS ip, ISNULL(php_archive.nz(f.name), N'PHP firewall whitelist') AS note, ISNULL(php_archive.utc(f.created_at), @now) AS created
    FROM php_archive.firewall f WHERE f.whitelisted = 1
    UNION
    SELECT t.ip_address, N'PHP 2FA remembered IP', ISNULL(php_archive.utc(t.created_at), @now)
    FROM php_archive.two_factor_ip_address t
    WHERE NOT EXISTS (SELECT 1 FROM php_archive.firewall f WHERE f.ip_address = t.ip_address)
) x
WHERE NOT EXISTS (SELECT 1 FROM dbo.TrustedLoginIps z WHERE z.IpAddress = x.ip);

/* ---- API key ---------------------------------------------------------------------------------- */
INSERT dbo.ApiKeys (Id, Name, KeyHash, Prefix, Scopes, IsActive, ExpiresAtUtc, Deleted, CreatedOnUtc, UpdatedOnUtc)
SELECT php_archive.g('api_key', k.id), k.name,
       CAST(N'' AS xml).value('xs:base64Binary(sql:column("h.hash"))', 'varchar(128)'),
       LEFT(k.[key], 8), N'[]', CASE WHEN k.active = 1 THEN 1 ELSE 0 END, NULL, 0, ISNULL(php_archive.utc(k.created_at), @now), @now
FROM php_archive.api_key k
CROSS APPLY (SELECT HASHBYTES('SHA2_256', CONVERT(varchar(400), k.[key])) AS hash) h
WHERE NOT EXISTS (SELECT 1 FROM dbo.ApiKeys a WHERE a.Id = php_archive.g('api_key', k.id));

/* ---- Report ----------------------------------------------------------------------------------- */
DECLARE @a decimal(19,2), @b decimal(19,2);
SELECT @a = COUNT(*) FROM php_archive.admin_user; SELECT @b = COUNT(*) FROM dbo.Users u JOIN php_archive._map_admin m ON m.net_id = u.Id;
EXEC php_archive.check_add 'M02', N'Staff users', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.admin_user_role ur WHERE EXISTS (SELECT 1 FROM php_archive._map_role r WHERE r.php_id = ur.role_id) AND EXISTS (SELECT 1 FROM php_archive.admin_user u WHERE u.id = ur.user_id);
SELECT @b = COUNT(*) FROM dbo.UserRoles x JOIN php_archive._map_admin m ON m.net_id = x.UserId WHERE x.RoleId IN (SELECT net_id FROM php_archive._map_role);
EXEC php_archive.check_add 'M02', N'Staff role assignments', @a, @b, N'PHP row for deleted user 4 skipped';
SELECT @a = COUNT(*) FROM php_archive.admin_role; SELECT @b = COUNT(*) FROM php_archive._map_role;
EXEC php_archive.check_add 'M02', N'Roles mapped', @a, @b;
SELECT @a = COUNT(DISTINCT ip) FROM (SELECT ip_address AS ip FROM php_archive.firewall WHERE whitelisted = 1 UNION SELECT ip_address FROM php_archive.two_factor_ip_address) x;
SELECT @b = COUNT(*) FROM dbo.TrustedLoginIps;
EXEC php_archive.check_add 'M02', N'Trusted login IPs', @a, @b;
SELECT @a = COUNT(*) FROM php_archive.api_key; SELECT @b = COUNT(*) FROM dbo.ApiKeys WHERE Id IN (SELECT php_archive.g('api_key', id) FROM php_archive.api_key);
EXEC php_archive.check_add 'M02', N'API keys', @a, @b, N'Old PHP key still works; set scopes in admin';

COMMIT;
SELECT module, item, php_count, net_count, note FROM php_archive._check WHERE module = 'M02' ORDER BY item;
GO
