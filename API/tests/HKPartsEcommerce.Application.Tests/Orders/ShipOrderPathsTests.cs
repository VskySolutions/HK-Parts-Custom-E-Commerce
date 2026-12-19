using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Application.Features.Shipments;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Infrastructure.Inventory;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Orders;

/// <summary>"Mark as Shipped" and "Create shipment" end in the same place: a shipment record, Shipped status, the shipping email.</summary>
public class ShipOrderPathsTests : CatalogTestBase
{
    private Guid SeedOrder(int qtyA, int qtyB)
    {
        var a = SeedProduct();
        var b = SeedProduct();
        using var db = NewContext();
        var order = new Order
        {
            OrderNumber = "SHIP-" + Guid.NewGuid().ToString("N")[..8],
            Status = OrderStatus.Processing,
            PaymentStatus = PaymentStatus.Authorized,
            CurrencyCode = "USD",
            PlacedOnUtc = DateTime.UtcNow,
            ShippingAddress = new Address { FirstName = "Buyer", LastName = "One", AddressLine1 = "1 Main", City = "Town", PostalCode = "12345", CountryCode = "US", Email = "buyer@test.com" },
        };
        order.Lines.Add(new OrderLineItem { ProductId = a, ProductName = "A", Quantity = qtyA, UnitPrice = 10m, LineTotal = 10m * qtyA });
        order.Lines.Add(new OrderLineItem { ProductId = b, ProductName = "B", Quantity = qtyB, UnitPrice = 5m, LineTotal = 5m * qtyB });
        db.Orders.Add(order);
        db.SaveChanges();
        return order.Id;
    }

    [Fact]
    public async Task Mark_as_shipped_records_a_shipment_of_everything_left()
    {
        var orderId = SeedOrder(2, 3);
        using (var db = NewContext())
        {
            // One unit of A already went out in an earlier shipment.
            var line = await db.OrderLineItems.FirstAsync(l => l.OrderId == orderId && l.ProductName == "A");
            await new CreateShipmentCommandHandler(db, new FakeCurrentUser(), new FakeEmailEnqueuer(), new FixedClock(DateTime.UtcNow))
                .Handle(new CreateShipmentCommand(orderId, new() { new(line.Id, 1) }, "UPS"), default);
        }

        var templates = new FakeEmailTemplateSender();
        using (var db = NewContext())
        {
            var order = await new AdvanceOrderStatusCommandHandler(db, templates, new FakeCurrentUser(), new FixedClock(DateTime.UtcNow),
                    new FakePaymentRouter(), new InventoryService(db, new FakeAdminAlertService(), new FakeNoopPublisher()))
                .Handle(new AdvanceOrderStatusCommand(orderId, "Shipped", "1Z999", "UPS"), default);
            Assert.Equal("Shipped", order.Status.ToString());
        }
        Assert.Equal("order.shipped", templates.LastTemplateKey);

        using (var db = NewContext())
        {
            var shipments = await db.Shipments.Include(s => s.Lines).Where(s => s.OrderId == orderId).OrderBy(s => s.ShipmentNumber).ToListAsync();
            Assert.Equal(2, shipments.Count);
            var last = shipments[1];
            Assert.Equal("1Z999", last.TrackingNumber);
            Assert.Equal(new[] { ("A", 1), ("B", 3) }, last.Lines.OrderBy(l => l.ProductName).Select(l => (l.ProductName, l.Quantity)));
            Assert.All(await db.OrderLineItems.Where(l => l.OrderId == orderId).ToListAsync(), l => Assert.Equal(l.Quantity, l.QuantityShipped));
        }
    }

    [Fact]
    public async Task The_shipment_that_completes_the_order_sends_the_shipping_template()
    {
        var orderId = SeedOrder(1, 1);
        var templates = new FakeEmailTemplateSender();
        var plain = new FakeEmailEnqueuer();
        using var db = NewContext();
        var lines = await db.OrderLineItems.Where(l => l.OrderId == orderId).OrderBy(l => l.ProductName).ToListAsync();
        var handler = new CreateShipmentCommandHandler(db, new FakeCurrentUser(), plain, new FixedClock(DateTime.UtcNow), new FakePaymentRouter(), templates);

        await handler.Handle(new CreateShipmentCommand(orderId, new() { new(lines[0].Id, 1) }, "UPS", "T1"), default);
        Assert.Equal(0, templates.SentCount); // partial: the short note
        Assert.Equal(1, plain.SentCount);

        await handler.Handle(new CreateShipmentCommand(orderId, new() { new(lines[1].Id, 1) }, "UPS", "T2"), default);
        Assert.Equal("order.shipped", templates.LastTemplateKey); // completes the order: the branded email
        Assert.Equal(1, plain.SentCount);
        Assert.Equal(OrderStatus.Shipped, (await db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId)).Status);
    }
}
