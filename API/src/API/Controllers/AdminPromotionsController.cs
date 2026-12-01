using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.PriceRules;
using HKPartsEcommerce.Application.Features.Promotions;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Promotions = the PHP site's coupons (admin "Coupons", /echo/coupons): one form holding the coupon code, its
/// limits and its conditions (customer groups, categories, brands, products). The category tree for the form is
/// <c>GET /api/admin/categories/tree</c>; products are searched with <c>GET /api/admin/products?search=</c>.
/// </summary>
[Route("api/admin/promotions")]
[RequireModule(Modules.Promotions)]
public class AdminPromotionsController : ApiControllerBase
{
    /// <summary>Paged list (name ascending), searched by name or code.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedList<PromotionListItemDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListPromotionsQuery(page, pageSize, search, isActive, sortBy, sortDescending)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PromotionDto>> Get(Guid id)
        => Ok(await Mediator.Send(new GetPromotionQuery(id)));

    [HttpPost]
    public async Task<ActionResult<PromotionDto>> Create([FromBody] CreatePromotionCommand command)
        => Ok(await Mediator.Send(command));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PromotionDto>> Update(Guid id, [FromBody] UpdatePromotionCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeletePromotionCommand(id));
        return NoContent();
    }

    /// <summary>Customer groups for the form, Retail (guests / no group, id 0000…) first.</summary>
    [HttpGet("customer-groups")]
    public async Task<ActionResult<List<PriceRuleGroupOptionDto>>> CustomerGroups()
        => Ok(await Mediator.Send(new ListPriceRuleGroupOptionsQuery()));

    /// <summary>Brands for the form.</summary>
    [HttpGet("brands")]
    public async Task<ActionResult<List<PromotionBrandOptionDto>>> Brands()
        => Ok(await Mediator.Send(new ListPromotionBrandsQuery()));
}
