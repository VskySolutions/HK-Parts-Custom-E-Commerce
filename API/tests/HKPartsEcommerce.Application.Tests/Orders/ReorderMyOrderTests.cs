using MediatR;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Features.Cart;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Infrastructure.Persistence;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Orders;

/// <summary>Customer order history "Reorder": lines go back into the buyer's cart; unbuyable lines are reported.</summary>
public class ReorderMyOrderTests : GiftCertificateTestBase
{
    /// <summary>Routes the two requests the reorder handler sends to their real handlers.</summary>
    private sealed class CartSender : ISender
    {
        private readonly AppDbContext _db;
        private readonly FakeCurrentUser _user;
        private readonly ReorderMyOrderTests _t;

        public CartSender(AppDbContext db, FakeCurrentUser user, ReorderMyOrderTests t) { _db = db; _user = user; _t = t; }

        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
        {
            object result = request switch
            {
                AddItemCommand add => await new AddItemCommandHandler(_db, _user, _t.Groups(_db), new FakeCommerce(), _t.Settings(_db)).Handle(add, ct),
                GetCartQuery get => await new GetCartQueryHandler(_db, _user, _t.Groups(_db), new FakeCommerce()).Handle(get, ct),
                _ => throw new NotSupportedException(request.GetType().Name),
            };
            return (TResponse)result;
        }

        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private (Guid UserId, Guid CustomerId) SeedCustomer()
    {
        using var db = NewContext();
        var user = new User
        {
            Username = $"u{Guid.NewGuid():N}", Email = $"{Guid.NewGuid():N}@test.local", PasswordHash = "x",
            Customer = new Customer { FirstName = "Re", LastName = "Order" },
        };
        db.Users.Add(user);
        db.SaveChanges();
        return (user.Id, user.Customer!.Id);
    }

    private Guid SeedOrder(Guid customerId, params (Guid ProductId, string Name, int Qty)[] lines)
    {
        using var db = NewContext();
        var order = new Order { OrderNumber = "R-" + Guid.NewGuid().ToString("N")[..8], CustomerId = customerId, CurrencyCode = "USD" };
        foreach (var l in lines)
            order.Lines.Add(new OrderLineItem { ProductId = l.ProductId, ProductName = l.Name, Quantity = l.Qty, UnitPrice = 10m, LineTotal = 10m * l.Qty });
        db.Orders.Add(order);
        db.SaveChanges();
        return order.Id;
    }

    private async Task<ReorderResultDto> Reorder(Guid userId, Guid orderId)
    {
        await using var db = NewContext();
        var user = new FakeCurrentUser { UserId = userId };
        return await new ReorderMyOrderCommandHandler(db, user, new CartSender(db, user, this))
            .Handle(new ReorderMyOrderCommand(orderId), default);
    }

    [Fact]
    public async Task Puts_the_order_lines_in_the_cart_and_reports_the_ones_that_cannot_be_bought()
    {
        var (userId, customerId) = SeedCustomer();
        var pads = SeedSellable(20m, "Brake pads");
        var gone = SeedSellable(30m, "Old grip");
        using (var db = NewContext())
        {
            db.Products.Single(p => p.Id == gone).IsPublished = false;
            db.SaveChanges();
        }
        var orderId = SeedOrder(customerId, (pads, "Brake pads", 2), (gone, "Old grip", 1));

        var result = await Reorder(userId, orderId);

        Assert.Equal(1, result.AddedCount);
        var skipped = Assert.Single(result.Skipped);
        Assert.Equal("Old grip", skipped.ProductName);
        Assert.Contains("not available", skipped.Reason);
        var line = Assert.Single(result.Cart.Items);
        Assert.Equal(pads, line.ProductId);
        Assert.Equal(2, line.Quantity);
    }

    [Fact]
    public async Task Another_customers_order_is_not_found()
    {
        var (_, ownerId) = SeedCustomer();
        var (otherUserId, _) = SeedCustomer();
        var orderId = SeedOrder(ownerId, (SeedSellable(20m), "Brake pads", 1));

        await Assert.ThrowsAsync<NotFoundException>(() => Reorder(otherUserId, orderId));
    }
}
