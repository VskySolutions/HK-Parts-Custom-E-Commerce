using System.Collections.Concurrent;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// What a refund means for an order: a fully refunded order is terminal (<see cref="OrderStatus.Refunded"/>) and
/// never continues through processing / shipping / delivery. A partly refunded order keeps its status, so the
/// remaining lines can still be fulfilled, but its refunded lines are neither shipped nor refunded again.
/// </summary>
public static class OrderRefundState
{
    /// <summary>The line was refunded (Refund), or every unit was credited off it (Apply credit).</summary>
    public static bool IsLineRefunded(OrderLineItem line)
        => line.RefundedOnUtc is not null || (line.Quantity <= 0 && line.QuantityRefunded > 0);

    /// <summary>True when nothing on the order is left to fulfil because it was refunded. Lines must be loaded.</summary>
    public static bool IsRefunded(Order order)
        => order.Status == OrderStatus.Refunded
           || order.PaymentStatus == PaymentStatus.Refunded
           || (order.Lines.Count > 0 && order.Lines.All(IsLineRefunded));

    /// <summary>Rejects moving a refunded order (lines loaded) along the fulfilment workflow.</summary>
    public static void EnsureNotRefunded(Order order)
    {
        if (IsRefunded(order))
            throw new ConflictException(
                $"Order {order.OrderNumber} has been refunded, so it cannot continue through the order workflow.");
    }

    /// <summary>Moves the order to Refunded and logs the transition. A cancelled order stays cancelled. The caller saves.</summary>
    public static void MarkRefunded(IApplicationDbContext db, Order order, DateTime nowUtc, Guid? byUserId, string note)
    {
        if (order.Status is OrderStatus.Refunded or OrderStatus.Cancelled)
            return;
        AddNote(db, order, OrderStatus.Refunded, nowUtc, byUserId, note);
        order.Status = OrderStatus.Refunded;
    }

    /// <summary>Appends a history row from the order's current status. The caller saves.</summary>
    public static void AddNote(IApplicationDbContext db, Order order, OrderStatus to, DateTime nowUtc, Guid? byUserId, string note)
        => db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = order.Status,
            ToStatus = to,
            ChangedById = byUserId,
            ChangedOnUtc = nowUtc,
            Note = note.Length <= 1000 ? note : note[..1000],
        });
}

/// <summary>
/// Runs one refund at a time per order, so a double click or two admins cannot both pass the "still refundable"
/// check before the first gateway call returns. Re-entrant: an order refund that calls the payment refund already
/// holds it. Everything that decides the refund must be read inside the action. Covers a single API process.
/// </summary>
public static class OrderRefundLock
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> Locks = new();
    private static readonly AsyncLocal<Guid?> Held = new();

    public static async Task<T> RunAsync<T>(Guid orderId, Func<Task<T>> action, CancellationToken ct)
    {
        if (Held.Value == orderId)
            return await action();

        var gate = Locks.GetOrAdd(orderId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        var previous = Held.Value;
        Held.Value = orderId;
        try
        {
            return await action();
        }
        finally
        {
            Held.Value = previous;
            gate.Release();
        }
    }
}
