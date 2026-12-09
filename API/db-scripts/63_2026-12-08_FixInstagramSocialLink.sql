/* =====================================================================================
 Footer Instagram link -> the HK Parts Pro profile. Data only (no EF migration). Safe to re-run.

 Data : TenantBrandings.SocialLinksJson held an Instagram "link in bio" redirect
        (https://l.instagram.com/?u=https%3A%2F%2Fhkpartspro.com%2F...&fbclid=...), which sends visitors
        back to hkpartspro.com (and expires) instead of opening the Instagram profile.
        The PHP site uses https://www.instagram.com/hkpartspro/ (Settings -> Global -> Social -> Instagram URL).
        Only the "instagram" key changes; any other social links are kept. Same as admin -> Branding -> Instagram.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @instagram nvarchar(500) = N'https://www.instagram.com/hkpartspro/';

BEGIN TRANSACTION;

UPDATE [TenantBrandings]
SET [SocialLinksJson] = CASE
        WHEN ISJSON([SocialLinksJson]) = 1 THEN JSON_MODIFY([SocialLinksJson], '$.instagram', @instagram)
        ELSE N'{"instagram":"' + STRING_ESCAPE(@instagram, 'json') + N'"}'
    END,
    [UpdatedOnUtc] = SYSUTCDATETIME()
WHERE ISJSON([SocialLinksJson]) = 0
   OR ISNULL(JSON_VALUE([SocialLinksJson], '$.instagram'), N'') <> @instagram;

SELECT @@ROWCOUNT AS [BrandingRowsUpdated];

COMMIT;
GO

SELECT JSON_VALUE([SocialLinksJson], '$.instagram') AS [InstagramUrl], [SocialLinksJson] FROM [TenantBrandings];
GO
