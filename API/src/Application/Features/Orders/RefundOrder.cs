using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Payments;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// Issues a refund against an order — by selected line items, by explicit amount, or in full — through the
/// order's originating captured payment (AC-ORD-002.3/002.4). Delegates the gateway call and cumulative
/// accounting to <see cref="RefundPaymentCommand"/>.
/// </summary>
/// <param name="Manual">The money was already given back outside the gateway: record it (the reason is required).</param>
public record RefundOrderCommand(
    Guid OrderId,
    List<Guid>? OrderLineItemIds = null,
    decimal? Amount = null,
    string? Reason = null,
    bool NotifyCustomer = true,
    bool RestockItems = true,
    bool Manual = false) : IRequest<PaymentDto>;

public class RefundOrderCommandHandler : IRequestHandler<RefundOrderCommand, PaymentDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IEmailTemplateSender _templates;
    private readonly IInventoryService _inventory;
    private readonly IRewardPointsService _points;
    private readonly ITaxCalculationService? _tax;
    private readonly IDateTimeProvider? _clock;
    private readonly ICurrentUserService? _current;

    public RefundOrderCommandHandler(IApplicationDbContext db, ISender mediator, IEmailTemplateSender templates, IInventoryService inventory,
        IRewardPointsService points, ITaxCalculationService? tax = null,
        IDateTimeProvider? clock = null, ICurrentUserService? current = null)
    {
        _db = db;
        _mediator = mediator;
        _templates = templates;
        _inventory = inventory;
        _points = points;
        _tax = tax;
        _clock = clock;
        _current = current;
    }

    public Task<PaymentDto> Handle(RefundOrderCommand request, CancellationToken cancellationToken)
        => OrderRefundLock.RunAsync(request.OrderId, () => RefundAsync(request, cancellationToken), cancellationToken);

    private async Task<PaymentDto> RefundAsync(RefundOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        if (request.Manual && string.IsNullOrWhiteSpace(request.Reason))
            throw new ConflictException("Enter how the manual refund was made.");

        // Card / gateway first, then a gift certificate; the larger balance first.
        var payments = await Rma.RmaSupport.RefundablePaymentsAsync(_db, order.Id, cancellationToken);
        if (payments.Count == 0)
            throw new ConflictException(OrderRefundState.IsRefunded(order)
                ? "This order has already been refunded in full."
                : "This order has no captured payment available to refund.");

        // Lines already given back, by an earlier refund or by a refunded return.
        var refundedByReturn = (await _db.RmaLineItems.AsNoTracking()
            .Where(l => l.Rma!.OrderId == order.Id && l.Rma.RefundedOnUtc != null && l.QuantityAccepted > 0)
            .Select(l => l.OrderLineItemId)
            .ToListAsync(cancellationToken)).ToHashSet();
        if (request.OrderLineItemIds is { Count: > 0 } requestedIds)
        {
            foreach (var id in requestedIds.Distinct())
            {
                var line = order.Lines.FirstOrDefault(l => l.Id == id)
                    ?? throw new NotFoundException(nameof(OrderLineItem), id);
                if (OrderRefundState.IsLineRefunded(line) || refundedByReturn.Contains(id))
                    throw new ConflictException($"'{line.ProductName}' has already been refunded.");
            }
        }

        var amount = request.Amount;
        var lineTax = 0m;
        if (amount is null && request.OrderLineItemIds is { Count: > 0 } lineIds)
        {
            var ids = lineIds.ToHashSet();
            var lineValue = order.Lines.Where(l => ids.Contains(l.Id)).Sum(l => l.LineTotal);
            if (lineValue <= 0)
                throw new ConflictException("The selected lines have no refundable amount.");
            // PHP parity (EcommOrder::applyCredit): the tax charged on the refunded lines goes back with them.
            lineTax = OrderRefundTax.ForLines(order, lineValue);
            amount = lineValue + lineTax;
        }

        // RefundPaymentCommand validates the amount against the remaining refundable balance, calls the
        // originating gateway, and records the cumulative refund + payment status. A full refund gives back every
        // payment of a split tender; if a later part fails, what did go through is booked before the error is raised.
        var isFull = request.Amount is null && request.OrderLineItemIds is not { Count: > 0 };
        var refunded = 0m;
        PaymentDto? result = null;
        ConflictException? failure = null;
        foreach (var p in isFull ? payments : payments.Take(1))
        {
            var refundedBefore = p.RefundedAmount;
            try
            {
                var part = await _mediator.Send(new RefundPaymentCommand(p.Id, amount, request.Reason,
                    request.Manual && p.Method != PaymentMethodType.GiftCertificate), cancellationToken);
                refunded += part.RefundedAmount - refundedBefore;
                result ??= part;
            }
            catch (ConflictException ex) when (result is not null)
            {
                failure = ex;
                break;
            }
        }

        // Mark what was given back, so it is never refunded, restocked or shipped again.
        var now = _clock?.UtcNow ?? DateTime.UtcNow;
        var linesBack = new List<OrderLineItem>();
        if (isFull && failure is null)
            linesBack = order.Lines.Where(l => !OrderRefundState.IsLineRefunded(l)).ToList();
        else if (request.Amount is null && request.OrderLineItemIds is { Count: > 0 } chosen)
            linesBack = order.Lines.Where(l => chosen.Contains(l.Id)).ToList();
        foreach (var line in linesBack)
            line.RefundedOnUtc = now;

        var refundNote = $"Refund of {order.CurrencyCode} {refunded:0.00}{(request.Manual ? " (manual)" : string.Empty)}." +
                         (string.IsNullOrWhiteSpace(request.Reason) ? string.Empty : $" {request.Reason.Trim()}");
        if (order.Lines.Count > 0 && order.Lines.All(OrderRefundState.IsLineRefunded))
            OrderRefundState.MarkRefunded(_db, order, now, _current?.UserId, refundNote);
        else if (order.Status != OrderStatus.Refunded)
            OrderRefundState.AddNote(_db, order, order.Status, now, _current?.UserId, "Partial refund. " + refundNote);
        await _db.SaveChangesAsync(cancellationToken);

        // Record the tax given back (net tax on the Tax Report) and report the return to Avalara when the sale was
        // committed there. A line refund carries its lines' tax; a full or amount refund carries the order's tax in
        // proportion to the money refunded (the remaining tax for a full refund).
        var refundedLines = request.OrderLineItemIds is { Count: > 0 } && request.Amount is null
            ? request.OrderLineItemIds.ToHashSet()
            : null;
        var taxRefunded = refundedLines is not null ? lineTax : OrderRefundTax.ForAmount(order, refunded, full: isFull && failure is null);
        if (taxRefunded > 0m)
        {
            order.TaxRefundedTotal += taxRefunded;
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (_tax is not null && refunded > 0m)
        {
            var returnRequest = refundedLines is not null
                ? OrderRefundTax.LinesReturn(order, refundedLines, taxRefunded, request.Reason ?? "Refund")
                : OrderRefundTax.ProportionalReturn(order, refunded, taxRefunded, request.Reason ?? "Refund");
            await _tax.ReturnTransactionAsync(returnRequest, cancellationToken);
        }

        // Claw back the loyalty points this order earned (WO-27, AC-PRP-004.4). No-op when loyalty is off or
        // the order has no customer; the service clamps so it never drives the balance negative.
        if (order.CustomerId is Guid pointsCustomerId)
            await _points.DeductForRefundAsync(pointsCustomerId, order.Id, cancellationToken);

        // Return the refunded units to stock (AC-CAT-011.5), the single restock path shared with cancellation.
        // A line-item refund restocks exactly those lines; a full refund (no amount and no line filter)
        // restocks the whole order; an amount-only partial refund can't be mapped to units, so it doesn't
        // restock. RMA-driven refunds pass RestockItems: false — the return flow already restocked the
        // received units via MarkAsReceivedAsync — so stock is never restored twice.
        if (request.RestockItems)
        {
            // Units of a refunded return were restocked when they were received.
            var restock = linesBack.Where(l => !refundedByReturn.Contains(l.Id)).Select(l => l.Id).ToList();
            if (restock.Count > 0)
                await _inventory.RestoreForOrderAsync(order, restock, cancellationToken);
        }

        // Notify the customer their refund was issued, via the admin-editable template. Callers that already
        // message the customer (e.g. an RMA resolution) pass NotifyCustomer: false to avoid a duplicate.
        if (request.NotifyCustomer)
        {
            await _templates.SendAsync("order.refunded", order.ContactEmail ?? string.Empty, order.ContactName,
                new Dictionary<string, string>
                {
                    ["customerName"] = string.IsNullOrWhiteSpace(order.ContactName) ? "there" : order.ContactName!,
                    ["orderNumber"] = order.OrderNumber,
                    ["refundAmount"] = refunded > 0m ? $"{order.CurrencyCode} {refunded:0.00}" : "the refunded amount",
                }, cancellationToken);
        }

        if (failure is not null)
            throw failure;
        return result!;
    }
}
