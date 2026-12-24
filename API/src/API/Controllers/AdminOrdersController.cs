using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Orders;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Admin oversight of orders: list, inspect and manually reroute (WO-52).</summary>
[Route("api/admin/orders")]
[RequireModule(Modules.Stores)]
public class AdminOrdersController : ApiControllerBase
{
    /// <summary>List all orders (paged), newest first, optionally filtered by status.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedList<OrderSummaryDto>>> List(
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? customerType = null, [FromQuery] Guid? customerGroupId = null, [FromQuery] bool? hasFflItems = null, [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null)
        => Ok(await Mediator.Send(new ListOrdersQuery(status, page, pageSize, search, CustomerType: customerType, CustomerGroupId: customerGroupId, HasFflItems: hasFflItems, DateFrom: dateFrom, DateTo: dateTo)));

    /// <summary>Active carriers for the Create shipment / Add tracking Carrier dropdown.</summary>
    [HttpGet("shipment-carriers")]
    public async Task<ActionResult<List<ShipmentCarrierOptionDto>>> ShipmentCarriers()
        => Ok(await Mediator.Send(new ListShipmentCarriersQuery()));

    /// <summary>Get a single order including its line items.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDto>> Get(Guid id)
        => Ok(await Mediator.Send(new GetOrderQuery(id)));

    /// <summary>Manually reroute an order (route id wins over any id in the body).</summary>
    [HttpPut("{id:guid}/reroute")]
    public async Task<ActionResult<OrderDto>> Reroute(Guid id, [FromBody] RerouteOrderCommand command)
        => Ok(await Mediator.Send(command with { OrderId = id }));

    /// <summary>Guest checkout A-22: fix a guest order's email and optionally resend the confirmation (logged in the order history).</summary>
    [HttpPatch("{id:guid}/email")]
    public async Task<ActionResult<OrderDto>> UpdateGuestEmail(Guid id, [FromBody] UpdateGuestOrderEmailCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));
}
