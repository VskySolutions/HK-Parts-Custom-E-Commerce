using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.StockNotifications;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>"Notify Me" requests of the signed-in customer for out-of-stock products.</summary>
[Route("api/customer/stock-notifications")]
[Authorize]
public class CustomerStockNotificationsController : ApiControllerBase
{
    /// <summary>Email me once when this product (or variant) is back in stock. Safe to repeat.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RequestStockNotificationCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }
}
