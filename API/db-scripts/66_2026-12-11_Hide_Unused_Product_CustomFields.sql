/* =====================================================================================
   Hide unused product custom fields                                      (safe to re-run)

   Client call 2026-12-10 (requirement R4): product detail is pasted from the manufacturer's
   site, so these PHP "custom product information" fields are not needed:
       Dimensions, Safety, Steel, Sights, Manufacturer, Magazine, Capacity, Type, Caliber
   (codes from 2_2026-10-30_Seed_PhpProductAttributes.sql).

   Deactivating a field removes it from the admin product form (General tab -> "Custom product
   information") and from the storefront Specifications tab. Existing values are KEPT
   (ProductCustomFieldValues untouched; saving a product no longer clears values of inactive
   fields). To bring a field back, set IsActive = 1 or toggle it under Catalog -> Custom fields.
   ===================================================================================== */

SET NOCOUNT ON;

UPDATE dbo.ProductCustomFields
SET    IsActive = 0,
       UpdatedOnUtc = SYSUTCDATETIME()
WHERE  Code IN (N'dimensions', N'safety', N'steel', N'sights', N'manufacturer',
                N'magazine', N'capacity', N'type', N'caliber')
  AND  IsActive = 1
  AND  Deleted = 0;

SELECT Code, Name, IsActive
FROM   dbo.ProductCustomFields
WHERE  Deleted = 0
ORDER BY DisplayOrder;
