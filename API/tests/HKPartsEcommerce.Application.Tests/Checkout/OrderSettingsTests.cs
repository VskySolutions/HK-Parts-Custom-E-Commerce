using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Application.Tests.GiftCertificates;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Checkout;

/// <summary>
/// PHP parity for Settings → Orders (order number prefix + length), Settings → Country (allow billing /
/// shipping) and Orders → Order Attributes, end to end through checkout placement on the SQL Server test DB.
/// </summary>
public class OrderSettingsTests : GiftCertificateTestBase
{
    private static string Session() => "s-" + Guid.NewGuid().ToString("N");

    private async Task Set(string key, string value)
    {
        await using var db = NewContext();
        await Settings(db).SetAsync(key, value);
    }

    private async Task<CheckoutResult> PlaceAs(string session, CheckoutAddress? shipTo = null, List<OrderAttributeAnswer>? answers = null)
    {
        await using var db = NewContext();
        return await Orchestrator(db).PlaceAsync(new PlaceCheckoutRequest(
            null, session, shipTo ?? ShipTo, null, PaymentMethodType.Stripe, "tok_test", null,
            TermsAccepted: true, OrderAttributes: answers), default);
    }

    private Guid SeedAttribute(string name, OrderAttributeType type, bool required, params string[] choices)
    {
        using var db = NewContext();
        var a = new OrderAttribute { Name = name, Code = "c" + Guid.NewGuid().ToString("N")[..8], Type = type, IsRequired = required };
        var sort = 1;
        foreach (var c in choices)
            a.Choices.Add(new OrderAttributeChoice { Value = c, SortOrder = sort++ });
        db.OrderAttributes.Add(a);
        db.SaveChanges();
        return a.Id;
    }

    [Fact]
    public async Task Order_number_is_prefix_plus_zero_padded_running_number()
    {
        await Set(OrderSettingsStore.PrefixKey, "HK");
        await Set(OrderSettingsStore.LengthKey, "6");
        long next;
        await using (var db = NewContext())
            next = await OrderSettingsStore.PeekNextAsync(db, default);

        var session = Session();
        await AddToCart(session, SeedSellable(20m));
        var result = await PlaceAs(session);

        Assert.Equal("HK" + next.ToString("D6"), result.OrderNumber);
    }

    [Fact]
    public async Task A_number_already_used_is_skipped()
    {
        long next;
        await using (var db = NewContext())
        {
            next = await OrderSettingsStore.PeekNextAsync(db, default);
            db.Orders.Add(new Order { OrderNumber = next.ToString("D8"), PlacedOnUtc = Now });
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
            Assert.Equal((next + 1).ToString("D8"), await OrderSettingsStore.NextOrderNumberAsync(db, Settings(db), default));
    }

    [Fact]
    public async Task Switched_off_shipping_country_is_refused_at_placement()
    {
        await Set(CountrySettingsStore.ShippingDisallowedKey, "[\"US\"]");
        var session = Session();
        await AddToCart(session, SeedSellable(20m));

        var ex = await Assert.ThrowsAsync<ConflictException>(() => PlaceAs(session));

        Assert.Equal(CheckoutErrorCodes.CountryNotAllowed, ex.Extensions?["code"]);
        Assert.Empty(Payments.Authorizations);
        await Set(CountrySettingsStore.ShippingDisallowedKey, "[]");
    }

    [Fact]
    public async Task Switched_off_billing_country_is_refused_even_when_shipping_is_allowed()
    {
        await Set(CountrySettingsStore.BillingDisallowedKey, "[\"US\"]");
        var session = Session();
        await AddToCart(session, SeedSellable(20m));

        var ex = await Assert.ThrowsAsync<ConflictException>(() => PlaceAs(session));

        Assert.Equal(CheckoutErrorCodes.CountryNotAllowed, ex.Extensions?["code"]);
        await Set(CountrySettingsStore.BillingDisallowedKey, "[]");
    }

    [Fact]
    public async Task Required_attribute_must_be_answered_and_a_dropdown_answer_must_be_a_choice()
    {
        var finish = SeedAttribute("Finish", OrderAttributeType.Dropdown, required: true, "Black", "FDE");
        var note = SeedAttribute("Gift note", OrderAttributeType.TextArea, required: false);
        try
        {
            var session = Session();
            await AddToCart(session, SeedSellable(20m));

            await Assert.ThrowsAsync<ValidationException>(() => PlaceAs(session));
            await Assert.ThrowsAsync<ValidationException>(() => PlaceAs(session, answers: new() { new(finish, "Pink") }));
            Assert.Empty(Payments.Authorizations);

            var result = await PlaceAs(session, answers: new() { new(finish, "fde"), new(note, "  Happy birthday  ") });
            await using var db = NewContext();
            var values = await db.OrderAttributeValues.Where(v => v.OrderId == result.OrderId).OrderBy(v => v.Name).ToListAsync();
            Assert.Equal(new[] { ("Finish", "FDE"), ("Gift note", "Happy birthday") }, values.Select(v => (v.Name, v.Value)));
        }
        finally
        {
            await using var db = NewContext();
            await db.OrderAttributeValues.ExecuteDeleteAsync();
            await db.OrderAttributeChoices.ExecuteDeleteAsync();
            await db.OrderAttributes.ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Deleting_an_attribute_clears_its_answers_and_choice_delete_renumbers()
    {
        var finish = SeedAttribute("Finish", OrderAttributeType.Dropdown, required: false, "A", "B", "C");
        var session = Session();
        await AddToCart(session, SeedSellable(20m));
        var result = await PlaceAs(session, answers: new() { new(finish, "B") });

        await using (var db = NewContext())
        {
            var mediatorless = new DeleteOrderAttributeChoiceCommandHandler(db, new InlineMediator(db));
            var b = await db.OrderAttributeChoices.SingleAsync(c => c.OrderAttributeId == finish && c.Value == "B");
            var dto = await mediatorless.Handle(new DeleteOrderAttributeChoiceCommand(finish, b.Id), default);
            Assert.Equal(new[] { ("A", 1), ("C", 2) }, dto.Choices.Select(c => (c.Value, c.SortOrder)));
        }

        await using (var db = NewContext())
            await new DeleteOrderAttributeCommandHandler(db).Handle(new DeleteOrderAttributeCommand(finish), default);

        await using (var db = NewContext())
        {
            Assert.False(await db.OrderAttributeValues.AnyAsync(v => v.OrderId == result.OrderId));
            Assert.False(await db.OrderAttributes.AnyAsync(a => a.Id == finish));
        }
    }

    /// <summary>Just enough IMediator for the handlers that re-read the attribute after a change.</summary>
    private sealed class InlineMediator : MediatR.IMediator
    {
        private readonly Infrastructure.Persistence.AppDbContext _db;
        public InlineMediator(Infrastructure.Persistence.AppDbContext db) => _db = db;

        public Task<TResponse> Send<TResponse>(MediatR.IRequest<TResponse> request, CancellationToken ct = default) =>
            request is GetOrderAttributeQuery q
                ? (Task<TResponse>)(object)new GetOrderAttributeQueryHandler(_db).Handle(q, ct)
                : throw new NotSupportedException();

        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : MediatR.IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(MediatR.IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task Publish(object notification, CancellationToken ct = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken ct = default) where TNotification : MediatR.INotification => Task.CompletedTask;
    }
}
