/* =====================================================================================
 PHP data migration - 00 Prepare. Run after load-dump.js, before M01..M10. Safe to re-run.

 Creates the helpers every module script uses:
   php_archive.g(table, id)  - the fixed GUID a PHP row gets (MD5 of 'php:<table>:<id>'), so every
                               run gives the same IDs and scripts can find rows other modules made.
   php_archive.utc(dt)       - PHP stores local New York time (config/app.php); .NET stores UTC.
   php_archive.nz(s)         - NULL for '' / whitespace, else the trimmed value.
   php_archive._ctx          - the store, tax category and run time the scripts share.
   php_archive._check        - one row per check, filled by every module's report section.
===================================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

IF SCHEMA_ID(N'php_archive') IS NULL OR OBJECT_ID(N'php_archive._load_report') IS NULL
    THROW 50000, 'php_archive is missing: run load-dump.js first.', 1;
GO

CREATE OR ALTER FUNCTION php_archive.g (@table varchar(64), @id bigint)
RETURNS uniqueidentifier
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE WHEN @id IS NULL THEN NULL
                ELSE CONVERT(uniqueidentifier, HASHBYTES('MD5', CONCAT('php:', @table, ':', @id))) END;
END;
GO

CREATE OR ALTER FUNCTION php_archive.gs (@table varchar(64), @key nvarchar(400))
RETURNS uniqueidentifier
WITH SCHEMABINDING
AS
BEGIN
    -- Same idea for rows keyed by text (e.g. one Wishlist per customer, one Guest per email).
    RETURN CASE WHEN @key IS NULL THEN NULL
                ELSE CONVERT(uniqueidentifier, HASHBYTES('MD5', CONCAT('php:', @table, ':', LOWER(@key)))) END;
END;
GO

CREATE OR ALTER FUNCTION php_archive.utc (@local datetime2(0))
RETURNS datetime2(7)
AS
BEGIN
    RETURN CASE WHEN @local IS NULL THEN NULL
                ELSE CONVERT(datetime2(7), (@local AT TIME ZONE 'Eastern Standard Time') AT TIME ZONE 'UTC') END;
END;
GO

CREATE OR ALTER FUNCTION php_archive.nz (@s nvarchar(max))
RETURNS nvarchar(max)
WITH SCHEMABINDING
AS
BEGIN
    RETURN NULLIF(LTRIM(RTRIM(@s)), N'');
END;
GO

-- Unix seconds (already UTC) -> datetime2; 0 / negative = no date.
CREATE OR ALTER FUNCTION php_archive.unix (@t bigint)
RETURNS datetime2(7)
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE WHEN @t > 0 THEN DATEADD(SECOND, @t, CONVERT(datetime2(7), '1970-01-01')) END;
END;
GO

IF OBJECT_ID(N'php_archive._check') IS NULL
    CREATE TABLE php_archive._check (
        module      varchar(10)   NOT NULL,
        item        nvarchar(200) NOT NULL,
        php_count   decimal(19,2) NULL,
        net_count   decimal(19,2) NULL,
        note        nvarchar(1000) NULL,
        checked_utc datetime2(0)  NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_php_check PRIMARY KEY (module, item)
    );
GO

CREATE OR ALTER PROCEDURE php_archive.check_add
    @module varchar(10), @item nvarchar(200), @php decimal(19,2), @net decimal(19,2), @note nvarchar(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    MERGE php_archive._check AS d
    USING (SELECT @module AS module, @item AS item) AS s ON d.module = s.module AND d.item = s.item
    WHEN MATCHED THEN UPDATE SET php_count = @php, net_count = @net, note = @note, checked_utc = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (module, item, php_count, net_count, note) VALUES (@module, @item, @php, @net, @note);
END;
GO

/* ---- Shared context: the single store and the default tax category ---------------------------- */
IF OBJECT_ID(N'php_archive._ctx') IS NULL
    CREATE TABLE php_archive._ctx (Id int NOT NULL PRIMARY KEY CHECK (Id = 1), StoreId uniqueidentifier NOT NULL,
                                   TaxCategoryId uniqueidentifier NOT NULL, RunUtc datetime2(7) NOT NULL);
GO

DECLARE @now datetime2(7) = SYSUTCDATETIME();
DECLARE @store uniqueidentifier = php_archive.g('ecomm_store', (SELECT MIN(id) FROM php_archive.ecomm_store));

-- The PHP site has one store (ecomm_store id 1). Reuse an existing .NET store if the database already has one.
IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE Id = @store)
   AND EXISTS (SELECT 1 FROM dbo.Stores WHERE Deleted = 0)
    SELECT TOP 1 @store = Id FROM dbo.Stores WHERE Deleted = 0 ORDER BY CreatedOnUtc;

DECLARE @tax uniqueidentifier = (SELECT TOP 1 Id FROM dbo.TaxCategories WHERE Deleted = 0 ORDER BY DisplayOrder, CreatedOnUtc);
IF @tax IS NULL
BEGIN
    SET @tax = php_archive.gs('tax_category', N'default');
    INSERT dbo.TaxCategories (Id, Name, Description, DefaultRatePercent, DisplayOrder, IsActive, Deleted, CreatedOnUtc, UpdatedOnUtc)
    VALUES (@tax, N'Taxable', N'Default tax category', NULL, 0, 1, 0, @now, @now);
END;

MERGE php_archive._ctx AS d USING (SELECT 1 AS Id) AS s ON d.Id = s.Id
WHEN MATCHED THEN UPDATE SET StoreId = @store, TaxCategoryId = @tax, RunUtc = @now
WHEN NOT MATCHED THEN INSERT (Id, StoreId, TaxCategoryId, RunUtc) VALUES (1, @store, @tax, @now);

SELECT StoreId, TaxCategoryId, RunUtc FROM php_archive._ctx;
GO
