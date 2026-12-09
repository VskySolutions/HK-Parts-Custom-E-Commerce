using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Cart;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Cart;

/// <summary>
/// An out-of-stock item is refused at add-to-cart (and a quantity raised past the stock), with a message to show,
/// using the same rule as checkout: backorders and Settings → Checkout "Use inventory" off let it in.
/// </summary>
public class CartStockGuardTests : GiftCertificateTestBase
{
    private static string Session() => "s-" + Guid.NewGuid().ToString("N");

    private void SetStock(Guid productId, int qty)
    {
        using var db = NewContext();
        db.InventoryLevels.Where(l => l.ProductId == productId).ExecuteUpdate(s => s.SetProperty(l => l.StockQuantity, qty));
    }

    private async Task<CartDto> Add(string session, Guid productId, int qty = 1)
    {
        await using var db = NewContext();
        var handler = new AddItemCommandHandler(db, new FakeCurrentUser(), Groups(db), new FakeCommerce(), Settings(db));
        return await handler.Handle(new AddItemCommand(productId, null, qty, session), default);
    }

    private async Task<CartDto> SetQty(string session, Guid itemId, int qty)
    {
        await using var db = NewContext();
        var handler = new UpdateItemQuantityCommandHandler(db, new FakeCurrentUser(), Groups(db), new FakeCommerce(), Settings(db));
        return await handler.Handle(new UpdateItemQuantityCommand(itemId, qty, session), default);
    }

    [Fact]
    public async Task Out_of_stock_item_is_not_added_and_the_message_names_it()
    {
        var product = SeedSellable(20m, "Sear spring");
        SetStock(product, 0);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => Add(Session(), product));

        Assert.Equal("Sorry, Sear spring is out of stock.", ex.Message);
        Assert.Equal(CheckoutErrorCodes.OutOfStock, ex.Extensions!["code"]);
    }

    [Fact]
    public async Task More_than_the_stock_is_refused_counting_what_is_already_in_the_cart()
    {
        var product = SeedSellable(20m, "Sear spring");
        SetStock(product, 3);
        var session = Session();
        await Add(session, product, 2);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => Add(session, product, 2));
        Assert.Equal("Sorry, only 3 of Sear spring are in stock.", ex.Message);

        var cart = await Add(session, product, 1); // exactly the stock is fine
        Assert.Equal(3, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task Raising_the_quantity_past_the_stock_is_refused_but_lowering_is_not()
    {
        var product = SeedSellable(20m, "Sear spring");
        SetStock(product, 2);
        var session = Session();
        var item = Assert.Single((await Add(session, product, 2)).Items);

        await Assert.ThrowsAsync<ConflictException>(() => SetQty(session, item.Id, 3));

        SetStock(product, 0); // sold out since: the shopper can still reduce it
        Assert.Equal(1, Assert.Single((await SetQty(session, item.Id, 1)).Items).Quantity);
    }

    [Fact]
    public async Task Backorder_or_use_inventory_off_lets_it_in()
    {
        var backordered = SeedSellable(20m, "Backordered");
        SetStock(backordered, 0);
        await using (var db = NewContext())
            await db.Products.Where(p => p.Id == backordered).ExecuteUpdateAsync(s => s.SetProperty(p => p.AllowBackorder, true));
        Assert.Single((await Add(Session(), backordered)).Items);

        var plain = SeedSellable(20m, "Plain");
        SetStock(plain, 0);
        await using (var db = NewContext())
            await Settings(db).SetAsync(CheckoutSettingsStore.UseInventoryKey, "false");
        Assert.Single((await Add(Session(), plain)).Items);
    }
}
