using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.Shipping;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>One choice for the Carrier dropdown on the admin order's Create shipment / Add tracking dialogs.</summary>
/// <param name="Value">What is stored on the shipment (the existing shipment carrier strings).</param>
public record ShipmentCarrierOptionDto(string Value, string Label);

/// <summary>
/// The carriers an admin can put on a shipment: only the active ones, i.e. switched on under Shipping →
/// Configuration AND with an active credential under Integrations → Shipping. Manual (custom methods) is not a
/// carrier, so it is never listed. Read from the Orders API so an order user needs no Shipping module access.
/// </summary>
public record ListShipmentCarriersQuery : IRequest<List<ShipmentCarrierOptionDto>>;

public class ListShipmentCarriersQueryHandler : IRequestHandler<ListShipmentCarriersQuery, List<ShipmentCarrierOptionDto>>
{
    private readonly IApplicationDbContext _db;

    public ListShipmentCarriersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ShipmentCarrierOptionDto>> Handle(ListShipmentCarriersQuery request, CancellationToken ct)
    {
        var config = await new GetShippingConfigurationQueryHandler(_db).Handle(new GetShippingConfigurationQuery(), ct);
        return config.Carriers
            .Where(c => c.RequiresCredentials && c.IsEnabled && c.HasCredentials)
            .Select(c => ShipmentValueOf(c.Carrier) is { } value ? new ShipmentCarrierOptionDto(value, LabelOf(c.Carrier)) : null)
            .OfType<ShipmentCarrierOptionDto>()
            .ToList();
    }

    /// <summary>The carrier string shipments already store (kept so existing shipments still match).</summary>
    public static string? ShipmentValueOf(ShippingCarrierType carrier) => carrier switch
    {
        ShippingCarrierType.UPS => "UPS",
        ShippingCarrierType.USPS => "USPS",
        ShippingCarrierType.FedEx => "FedEx",
        ShippingCarrierType.DHLExpress => "DHL Express",
        ShippingCarrierType.Freightview => "Freightview",
        _ => null,
    };

    private static string LabelOf(ShippingCarrierType carrier) => carrier switch
    {
        ShippingCarrierType.Freightview => "Freightview (LTL)",
        _ => ShipmentValueOf(carrier) ?? carrier.ToString(),
    };
}
