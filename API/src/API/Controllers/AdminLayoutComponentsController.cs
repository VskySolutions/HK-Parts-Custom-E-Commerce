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
    public async Task<ActionResult<PaginatedList<CmsComponentDto>>> List([FromQuery] bool activeOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListCmsComponentsQuery(activeOnly, page, pageSize, search, sortBy, sortDescending)));

    /// <summary>Active components for the admin Layout menu.</summary>
    [HttpGet("menu")]
    public async Task<ActionResult<IReadOnlyList<CmsComponentMenuItemDto>>> Menu()
        => Ok(await Mediator.Send(new GetCmsComponentMenuQuery()));

    /// <summary>The field catalog (keys + default labels) used by the component editor.</summary>
    [HttpGet("field-catalog")]
    public ActionResult<IEnumerable<CmsComponentFieldDto>> FieldCatalog()
        => Ok(CmsComponentFields.Catalog.Select(c => new CmsComponentFieldDto { Key = c.Key, Label = c.Label }));

    /// <summary>Extra Fields / Extra Category Fields slots (key, type, default label) for the Manage Components tabs.</summary>
    [HttpGet("extra-field-catalog")]
    public ActionResult<object> ExtraFieldCatalog() => Ok(new
    {
        Entry = CmsExtraFields.EntryCatalog.Select(c => new { c.Key, c.Type, c.Label }),
        Category = CmsExtraFields.CategoryCatalog.Select(c => new { c.Key, c.Type, c.Label }),
    });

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

    /// <summary>PHP category "Relations": pages, other categories and related components' entries (Associations → Category relations).</summary>
    [HttpGet("{componentId:guid}/categories/{id:guid}/relations")]
    public async Task<ActionResult<CmsCategoryRelationsDto>> GetCategoryRelations(Guid componentId, Guid id)
        => Ok(await Mediator.Send(new GetCmsCategoryRelationsQuery(componentId, id)));

    [HttpPut("{componentId:guid}/categories/{id:guid}/relations")]
    public async Task<ActionResult<CmsCategoryRelationsDto>> SaveCategoryRelations(Guid componentId, Guid id, [FromBody] SaveCmsCategoryRelationsCommand command)
        => Ok(await Mediator.Send(command with { ComponentId = componentId, CategoryId = id }));

    // ---- Entries ----------------------------------------------------------------------------------

    [HttpGet("{componentId:guid}/entries")]
    public async Task<ActionResult<PaginatedList<CmsComponentEntryDto>>> ListEntries(Guid componentId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null, [FromQuery] Guid? categoryId = null,
        [FromQuery] bool? isActive = null, [FromQuery] bool? isFeatured = null, [FromQuery] Guid? pageId = null, [FromQuery] Guid? parentEntryId = null,
        [FromQuery] bool categoryOrder = false)
        => Ok(await Mediator.Send(new ListCmsComponentEntriesQuery(componentId, page, pageSize, search, categoryId, isActive, isFeatured, pageId, parentEntryId, categoryOrder)));

    /// <summary>PHP "Upload Multiple" (has_multi_upload): one new entry per uploaded media file. Returns the count created.</summary>
    [HttpPost("{componentId:guid}/entries/multi-upload")]
    public async Task<ActionResult<int>> MultiUploadEntries(Guid componentId, [FromBody] MultiUploadCmsComponentEntriesCommand command)
        => Ok(await Mediator.Send(command with { ComponentId = componentId }));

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
        await Mediator.Send(new ReorderCmsComponentEntriesCommand(componentId, body.OrderedIds, body.PageId, body.CategoryId));
        return NoContent();
    }

    [HttpDelete("{componentId:guid}/entries/{id:guid}")]
    public async Task<IActionResult> DeleteEntry(Guid componentId, Guid id)
    {
        await Mediator.Send(new DeleteCmsComponentEntryCommand(id));
        return NoContent();
    }

    /// <summary>PHP listing "Select Action…" on the ticked entries: delete | active | inactive.</summary>
    [HttpPost("{componentId:guid}/entries/bulk")]
    public async Task<ActionResult<int>> BulkEntries(Guid componentId, [FromBody] BulkCmsComponentEntriesCommand command)
        => Ok(await Mediator.Send(command with { ComponentId = componentId }));

    /// <summary>Columns the Export screen offers for this component.</summary>
    [HttpGet("{componentId:guid}/export-fields")]
    public async Task<ActionResult<IReadOnlyList<CmsExportFieldDto>>> ExportFields(Guid componentId)
        => Ok(await Mediator.Send(new GetCmsComponentExportFieldsQuery(componentId)));

    /// <summary>
    /// Entries as CSV (PHP components/export). <c>fullUrls</c> turns the page URL and media paths into absolute links:
    /// the page URL against the calling SPA's origin (the storefront is served by the same SPA), media against this API.
    /// </summary>
    [HttpGet("{componentId:guid}/entries/export.csv")]
    public async Task<IActionResult> ExportEntries(Guid componentId, [FromQuery] List<string>? fields = null, [FromQuery] bool fullUrls = false)
    {
        var origin = Request.Headers.Origin.ToString();
        var apiBase = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var file = await Mediator.Send(new ExportCmsComponentEntriesQuery(componentId, fields ?? new List<string>(), fullUrls,
            string.IsNullOrWhiteSpace(origin) ? apiBase : origin, apiBase));
        return File(file.Content, "text/csv", file.FileName);
    }

    // ---- Comments (PHP components comments / all-comments) -------------------------------------------

    [HttpGet("{componentId:guid}/comments")]
    public async Task<ActionResult<PaginatedList<CmsComponentCommentDto>>> ListComments(Guid componentId,
        [FromQuery] Guid? entryId = null, [FromQuery] bool? isApproved = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
        => Ok(await Mediator.Send(new ListCmsComponentCommentsQuery(componentId, entryId, isApproved, page, pageSize)));

    [HttpPut("{componentId:guid}/comments/{id:guid}/approval")]
    public async Task<IActionResult> SetCommentApproval(Guid componentId, Guid id, [FromBody] CommentApprovalRequest body)
    {
        await Mediator.Send(new SetCmsComponentCommentApprovedCommand(id, body.IsApproved));
        return NoContent();
    }

    [HttpPost("{componentId:guid}/comments/{id:guid}/reply")]
    public async Task<ActionResult<Guid>> ReplyToComment(Guid componentId, Guid id, [FromBody] CommentReplyRequest body)
        => Ok(await Mediator.Send(new ReplyCmsComponentCommentCommand(id, body.Author, body.Comment)));

    [HttpDelete("{componentId:guid}/comments/{id:guid}")]
    public async Task<IActionResult> DeleteComment(Guid componentId, Guid id)
    {
        await Mediator.Send(new DeleteCmsComponentCommentCommand(id));
        return NoContent();
    }
}

public record CommentApprovalRequest(bool IsApproved);
public record CommentReplyRequest(string Author, string Comment);

/// <summary>Layout → Widgets: page sections that render a component's entries with a template.</summary>
[Route("api/admin/layout/widgets")]
[RequireModule(Modules.Cms)]
public class AdminLayoutWidgetsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsWidgetDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false, [FromQuery] bool? isActive = null, [FromQuery] Guid? pageId = null, [FromQuery] Guid? componentId = null)
        => Ok(await Mediator.Send(new ListCmsWidgetsQuery(page, pageSize, search, sortBy, sortDescending, isActive, pageId, componentId)));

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
