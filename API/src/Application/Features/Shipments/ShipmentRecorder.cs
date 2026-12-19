using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Shipments;

/// <summary>Records shipments against an order's lines (shared by Create shipment and Mark as Shipped).</summary>
public static class ShipmentRecorder
{
    /// <summary>
    /// Adds (unsaved) one shipment holding every unit still unshipped on the order's non-refunded lines, and marks those
    /// units shipped. Returns null when nothing is left to ship. The order's lines must be loaded.
    /// </summary>
    public static async Task<Shipment?> ShipRemainingAsync(IApplicationDbContext db, Order order, string carrier,
        string? trackingNumber, string? serviceName, DateTime now, CancellationToken ct)
    {
        var lines = order.Lines.Where(l => !OrderRefundState.IsLineRefunded(l) && l.Quantity > l.QuantityShipped).ToList();
        if (lines.Count == 0) return null;

        var shipment = await NewShipmentAsync(db, order, carrier, trackingNumber, serviceName, now, ct);
        foreach (var line in lines)
            AddLine(shipment, line, line.Quantity - line.QuantityShipped);
        db.Shipments.Add(shipment);
        return shipment;
    }

    internal static async Task<Shipment> NewShipmentAsync(IApplicationDbContext db, Order order, string carrier,
        string? trackingNumber, string? serviceName, DateTime now, CancellationToken ct)
    {
        var count = await db.Shipments.CountAsync(s => s.OrderId == order.Id, ct);
        return new Shipment
        {
            OrderId = order.Id,
            ShipmentNumber = $"{order.OrderNumber}-S{count + 1}",
            Carrier = carrier,
            ServiceName = serviceName,
            TrackingNumber = trackingNumber,
            Status = ShipmentStatus.Shipped,
            ShippedOnUtc = now,
        };
    }

    internal static void AddLine(Shipment shipment, OrderLineItem line, int quantity)
    {
        line.QuantityShipped += quantity;
        shipment.Lines.Add(new ShipmentLineItem
        {
            OrderLineItemId = line.Id,
            ProductId = line.ProductId,
            ProductVariantId = line.ProductVariantId,
            ProductName = line.ProductName,
            Sku = line.Sku,
            Quantity = quantity,
        });
    }
}
