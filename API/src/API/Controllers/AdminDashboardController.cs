using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Features.Reports;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Admin home dashboard (PHP /echo/dashboard): sales tiles, recent orders and the last 7 days' sales.</summary>
[Route("api/admin/dashboard")]
[RequireModule(Modules.Dashboard)]
public class AdminDashboardController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get()
        => Ok(await Mediator.Send(new GetDashboardQuery()));
}
