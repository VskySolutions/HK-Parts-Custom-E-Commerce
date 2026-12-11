using HKPartsEcommerce.Application.Features.Products;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Products;

/// <summary>Saving a product's custom fields from the admin form (which sends only the active fields).</summary>
public class ProductCustomFieldValuesTests : CatalogTestBase
{
    private Guid SeedField(string code, bool active)
    {
        using var db = NewContext();
        var field = new ProductCustomField { Code = code + Guid.NewGuid().ToString("N")[..6], Name = code, IsActive = active };
        db.ProductCustomFields.Add(field);
        db.SaveChanges();
        return field.Id;
    }

    [Fact]
    public async Task Saving_the_active_fields_keeps_the_values_of_switched_off_fields()
    {
        var product = SeedProduct(p => p.Name = "Grip");
        var model = SeedField("model", active: true);
        var caliber = SeedField("caliber", active: false);
        using (var db = NewContext())
        {
            db.ProductCustomFieldValues.Add(new ProductCustomFieldValue { ProductId = product, ProductCustomFieldId = model, Value = "416" });
            db.ProductCustomFieldValues.Add(new ProductCustomFieldValue { ProductId = product, ProductCustomFieldId = caliber, Value = "5.56" });
            db.SaveChanges();
        }

        await using (var db = NewContext())
            await new SetProductCustomFieldValuesCommandHandler(db).Handle(
                new SetProductCustomFieldValuesCommand(product, new List<ProductCustomFieldValueInput> { new(model, null) }), default);

        using var check = NewContext();
        var values = check.ProductCustomFieldValues.Where(v => v.ProductId == product).ToList();
        Assert.DoesNotContain(values, v => v.ProductCustomFieldId == model);          // active field cleared
        Assert.Equal("5.56", Assert.Single(values, v => v.ProductCustomFieldId == caliber).Value); // inactive kept
    }
}
