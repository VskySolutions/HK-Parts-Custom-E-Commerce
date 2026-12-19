using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Features.Stores;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// PHP "Store Information" (single-store) page: the primary store plus the multi-store switch. The store itself
/// is saved through <c>PUT /api/admin/stores/{id}</c>.
/// </summary>
[Route("api/admin/store-information")]
[RequireModule(Modules.Stores)]
public class AdminStoreInformationController : ApiControllerBase
{
    /// <summary>The store mode and the primary store (null when no store exists yet).</summary>
    [HttpGet]
    public async Task<ActionResult<StoreInformationDto>> Get()
        => Ok(await Mediator.Send(new GetStoreInformationQuery()));

    /// <summary>Turn multi-store mode on or off (admin screens and order routing only; no store data changes).</summary>
    [HttpPut("multi-store")]
    public async Task<ActionResult<StoreInformationDto>> SetMultiStore([FromBody] SetMultiStoreModeCommand command)
        => Ok(await Mediator.Send(command));
}

/// <summary>Store mode for any signed-in admin page (store pickers are hidden in single-store mode).</summary>
[Route("api/admin/store-mode")]
[Authorize]
public class AdminStoreModeController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StoreModeDto>> Get()
        => Ok(await Mediator.Send(new GetStoreModeQuery()));
}
