using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Checkout;

/// <summary>Placing an order through checkout takes the ordered quantity off the product's stock.</summary>
public class OrderStockDecrementTests : GiftCertificateTestBase
{
    private int StockOf(Guid productId)
    {
        using var db = NewContext();
        return db.InventoryLevels.Where(l => l.ProductId == productId).Sum(l => l.StockQuantity);
    }

    [Theory]
    [InlineData(PaymentMethodType.Stripe)]
    [InlineData(PaymentMethodType.BankTransfer)]
    public async Task Placed_order_decrements_stock(PaymentMethodType method)
    {
        var session = "s-" + Guid.NewGuid().ToString("N");
        var product = SeedSellable(20m);
        await AddToCart(session, product, 3);

        await using var db = NewContext();
        var result = await Orchestrator(db).PlaceAsync(new PlaceCheckoutRequest(
            null, session, ShipTo, "std", method, "tok_test", null, TermsAccepted: true), default);

        Assert.True(result.Success, result.Error);
        Assert.Equal(97, StockOf(product));
    }
}
