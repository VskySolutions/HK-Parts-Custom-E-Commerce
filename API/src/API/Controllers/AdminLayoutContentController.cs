using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsBlocks;
using HKPartsEcommerce.Application.Features.CmsCtas;
using HKPartsEcommerce.Application.Features.CmsMarketingPanels;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Order request body shared by the Layout reorder endpoints.</summary>
public record LayoutReorderRequest(List<Guid> OrderedIds, Guid? PageId = null, Guid? CategoryId = null);

/// <summary>Layout → Blocks: reusable HTML snippets fetched by alias.</summary>
[Route("api/admin/layout/blocks")]
[RequireModule(Modules.Cms)]
public class AdminLayoutBlocksController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsBlockDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] bool? isActive = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListCmsBlocksQuery(page, pageSize, search, isActive, sortBy, sortDescending)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsBlockDto>> Get(Guid id) => Ok(await Mediator.Send(new GetCmsBlockQuery(id)));

    [HttpPost]
    public async Task<ActionResult<CmsBlockDto>> Create([FromBody] SaveCmsBlockCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsBlockDto>> Update(Guid id, [FromBody] SaveCmsBlockCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsBlockCommand(id));
        return NoContent();
    }
}

/// <summary>Layout → Marketing Panels: scheduled promo panels.</summary>
[Route("api/admin/layout/marketing-panels")]
[RequireModule(Modules.Cms)]
public class AdminLayoutMarketingPanelsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsMarketingPanelDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] bool? isActive = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListCmsMarketingPanelsQuery(page, pageSize, search, isActive, sortBy, sortDescending)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsMarketingPanelDto>> Get(Guid id) => Ok(await Mediator.Send(new GetCmsMarketingPanelQuery(id)));

    [HttpPost]
    public async Task<ActionResult<CmsMarketingPanelDto>> Create([FromBody] SaveCmsMarketingPanelCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsMarketingPanelDto>> Update(Guid id, [FromBody] SaveCmsMarketingPanelCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] LayoutReorderRequest body)
    {
        await Mediator.Send(new ReorderCmsMarketingPanelsCommand(body.OrderedIds));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsMarketingPanelCommand(id));
        return NoContent();
    }
}

/// <summary>Layout → CTAs: call-to-action boxes placed on CMS pages, with per-page order.</summary>
[Route("api/admin/layout/ctas")]
[RequireModule(Modules.Cms)]
public class AdminLayoutCtasController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsCtaDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false,[FromQuery] bool? isActive = null, [FromQuery] string? location = null, [FromQuery] Guid? pageId = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListCmsCtasQuery(page, pageSize, search, sortBy, sortDescending, isActive, location, pageId, sortBy, sortDescending)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsCtaDto>> Get(Guid id) => Ok(await Mediator.Send(new GetCmsCtaQuery(id)));

    [HttpPost]
    public async Task<ActionResult<CmsCtaDto>> Create([FromBody] SaveCmsCtaCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsCtaDto>> Update(Guid id, [FromBody] SaveCmsCtaCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    /// <summary>Global order, or with <c>pageId</c> the order on that page.</summary>
    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] LayoutReorderRequest body)
    {
        await Mediator.Send(new ReorderCmsCtasCommand(body.OrderedIds, body.PageId));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsCtaCommand(id));
        return NoContent();
    }
}

/// <summary>
/// Field labels, helper text and hide switches for the Pages, Marketing Panels and CTAs editors, from
/// Settings → System (codes <c>page_*</c>, <c>panels_*</c>, <c>ctas_*</c>). Blank values are left out.
/// </summary>
[Route("api/admin/layout/editor-field-settings")]
[RequireModule(Modules.Cms)]
public class AdminEditorFieldSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyDictionary<string, string?>>> Get([FromQuery] Guid? storeId = null)
        => Ok(await Mediator.Send(new HKPartsEcommerce.Application.Features.SystemSettings.GetEditorFieldSettingsQuery(storeId)));
}
