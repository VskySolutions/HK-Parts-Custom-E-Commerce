using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsWidgets;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Layout components (Media, Features, Testimonials, Product Blocks, Category Banners …): definitions,
/// their categories and entries.
/// </summary>
[Route("api/admin/layout/components")]
[RequireModule(Modules.Cms)]
public class AdminLayoutComponentsController : ApiControllerBase
{
    // ---- Definitions ------------------------------------------------------------------------------

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CmsComponentDto>>> List([FromQuery] bool activeOnly = false)
        => Ok(await Mediator.Send(new ListCmsComponentsQuery(activeOnly)));

    /// <summary>Active components for the admin Layout menu.</summary>
    [HttpGet("menu")]
    public async Task<ActionResult<IReadOnlyList<CmsComponentMenuItemDto>>> Menu()
        => Ok(await Mediator.Send(new GetCmsComponentMenuQuery()));

    /// <summary>The field catalog (keys + default labels) used by the component editor.</summary>
    [HttpGet("field-catalog")]
    public ActionResult<IEnumerable<CmsComponentFieldDto>> FieldCatalog()
        => Ok(CmsComponentFields.Catalog.Select(c => new CmsComponentFieldDto { Key = c.Key, Label = c.Label }));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsComponentDto>> Get(Guid id) => Ok(await Mediator.Send(new GetCmsComponentQuery(Id: id)));

    [HttpGet("by-alias/{alias}")]
    public async Task<ActionResult<CmsComponentDto>> GetByAlias(string alias) => Ok(await Mediator.Send(new GetCmsComponentQuery(Alias: alias)));

    [HttpPost]
    public async Task<ActionResult<CmsComponentDto>> Create([FromBody] SaveCmsComponentCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsComponentDto>> Update(Guid id, [FromBody] SaveCmsComponentCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] LayoutReorderRequest body)
    {
        await Mediator.Send(new ReorderCmsComponentsCommand(body.OrderedIds));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsComponentCommand(id));
        return NoContent();
    }

    // ---- Categories -------------------------------------------------------------------------------

    [HttpGet("{componentId:guid}/categories")]
    public async Task<ActionResult<IReadOnlyList<CmsComponentCategoryDto>>> ListCategories(Guid componentId)
        => Ok(await Mediator.Send(new ListCmsComponentCategoriesQuery(componentId)));

    [HttpPost("{componentId:guid}/categories")]
    public async Task<ActionResult<CmsComponentCategoryDto>> CreateCategory(Guid componentId, [FromBody] SaveCmsComponentCategoryCommand command)
        => Ok(await Mediator.Send(command with { Id = null, ComponentId = componentId }));

    [HttpPut("{componentId:guid}/categories/{id:guid}")]
    public async Task<ActionResult<CmsComponentCategoryDto>> UpdateCategory(Guid componentId, Guid id, [FromBody] SaveCmsComponentCategoryCommand command)
        => Ok(await Mediator.Send(command with { Id = id, ComponentId = componentId }));

    [HttpDelete("{componentId:guid}/categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid componentId, Guid id)
    {
        await Mediator.Send(new DeleteCmsComponentCategoryCommand(id));
        return NoContent();
    }

    // ---- Entries ----------------------------------------------------------------------------------

    [HttpGet("{componentId:guid}/entries")]
    public async Task<ActionResult<PaginatedList<CmsComponentEntryDto>>> ListEntries(Guid componentId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] Guid? categoryId = null,
        [FromQuery] bool? isActive = null, [FromQuery] bool? isFeatured = null, [FromQuery] Guid? pageId = null)
        => Ok(await Mediator.Send(new ListCmsComponentEntriesQuery(componentId, page, pageSize, search, categoryId, isActive, isFeatured, pageId)));

    [HttpGet("{componentId:guid}/entries/{id:guid}")]
    public async Task<ActionResult<CmsComponentEntryDto>> GetEntry(Guid componentId, Guid id)
        => Ok(await Mediator.Send(new GetCmsComponentEntryQuery(id)));

    [HttpPost("{componentId:guid}/entries")]
    public async Task<ActionResult<CmsComponentEntryDto>> CreateEntry(Guid componentId, [FromBody] SaveCmsComponentEntryCommand command)
        => Ok(await Mediator.Send(command with { Id = null, ComponentId = componentId }));

    [HttpPut("{componentId:guid}/entries/{id:guid}")]
    public async Task<ActionResult<CmsComponentEntryDto>> UpdateEntry(Guid componentId, Guid id, [FromBody] SaveCmsComponentEntryCommand command)
        => Ok(await Mediator.Send(command with { Id = id, ComponentId = componentId }));

    [HttpPost("{componentId:guid}/entries/{id:guid}/duplicate")]
    public async Task<ActionResult<CmsComponentEntryDto>> DuplicateEntry(Guid componentId, Guid id)
        => Ok(await Mediator.Send(new DuplicateCmsComponentEntryCommand(id)));

    /// <summary>Entry order in the component, or with <c>pageId</c> their order on that page.</summary>
    [HttpPut("{componentId:guid}/entries/reorder")]
    public async Task<IActionResult> ReorderEntries(Guid componentId, [FromBody] LayoutReorderRequest body)
    {
        await Mediator.Send(new ReorderCmsComponentEntriesCommand(componentId, body.OrderedIds, body.PageId));
        return NoContent();
    }

    [HttpDelete("{componentId:guid}/entries/{id:guid}")]
    public async Task<IActionResult> DeleteEntry(Guid componentId, Guid id)
    {
        await Mediator.Send(new DeleteCmsComponentEntryCommand(id));
        return NoContent();
    }
}

/// <summary>Layout → Widgets: page sections that render a component's entries with a template.</summary>
[Route("api/admin/layout/widgets")]
[RequireModule(Modules.Cms)]
public class AdminLayoutWidgetsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsWidgetDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] bool? isActive = null, [FromQuery] Guid? pageId = null, [FromQuery] Guid? componentId = null)
        => Ok(await Mediator.Send(new ListCmsWidgetsQuery(page, pageSize, search, isActive, pageId, componentId)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsWidgetDto>> Get(Guid id) => Ok(await Mediator.Send(new GetCmsWidgetQuery(id)));

    [HttpPost]
    public async Task<ActionResult<CmsWidgetDto>> Create([FromBody] SaveCmsWidgetCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsWidgetDto>> Update(Guid id, [FromBody] SaveCmsWidgetCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    /// <summary>Global order, or with <c>pageId</c> the order on that page.</summary>
    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] LayoutReorderRequest body)
    {
        await Mediator.Send(new ReorderCmsWidgetsCommand(body.OrderedIds, body.PageId));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsWidgetCommand(id));
        return NoContent();
    }
}
