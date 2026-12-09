using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsPages;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Manage CMS content pages (SEO metadata, grouping, publish lifecycle). System pages are
/// protected from deletion.</summary>
[Route("api/admin/cms-pages")]
[RequireModule(Modules.Cms)]
public class AdminCmsPagesController : ApiControllerBase
{
    /// <summary>List CMS pages (paged), optionally filtered by status, group and a title/slug search.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedList<CmsPageDto>>> List(
        [FromQuery] CmsContentStatus? status = null,
        [FromQuery] Guid? pageGroupId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListCmsPagesQuery(status, pageGroupId, search, page, pageSize, sortBy, sortDescending)));

    /// <summary>Get a single CMS page by id.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CmsPageDto>> Get(Guid id)
        => Ok(await Mediator.Send(new GetCmsPageQuery(id)));

    /// <summary>Create a new CMS page.</summary>
    [HttpPost]
    public async Task<ActionResult<CmsPageDto>> Create([FromBody] CreateCmsPageCommand command)
        => Ok(await Mediator.Send(command));

    /// <summary>Update an existing CMS page (route id wins over any id in the body).</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CmsPageDto>> Update(Guid id, [FromBody] UpdateCmsPageCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    /// <summary>Publish / unpublish / archive a CMS page.</summary>
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<CmsPageDto>> SetStatus(Guid id, [FromBody] SetCmsPageStatusCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    // ---- Page attributes (PHP echo/pages-attributes) ----

    /// <summary>Global page attribute configuration (attribute slots + tabs) and the slot catalog.</summary>
    [HttpGet("attributes")]
    public async Task<ActionResult<CmsPageAttributeSettingsDto>> GetAttributes()
        => Ok(await Mediator.Send(new GetCmsPageAttributesQuery()));

    [HttpPut("attributes")]
    public async Task<ActionResult<CmsPageAttributeSettingsDto>> SaveAttributes([FromBody] SaveCmsPageAttributesCommand command)
        => Ok(await Mediator.Send(command));

    // ---- Duplicate / sort ----

    /// <summary>Copy a page under a new name and URL (PHP Duplicate Page).</summary>
    [HttpPost("{id:guid}/duplicate")]
    public async Task<ActionResult<CmsPageDto>> Duplicate(Guid id, [FromBody] DuplicateCmsPageCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    /// <summary>Set the order of the pages under one parent (null = top level).</summary>
    [HttpPut("order")]
    public async Task<IActionResult> Reorder([FromBody] ReorderCmsPagesCommand command)
    {
        await Mediator.Send(command);
        return NoContent();
    }

    // ---- Drafts ----

    [HttpGet("{id:guid}/drafts")]
    public async Task<ActionResult<List<CmsPageDraftDto>>> Drafts(Guid id)
        => Ok(await Mediator.Send(new ListCmsPageDraftsQuery(id)));

    /// <summary>Save a draft or restore point (content omitted = a copy of the live content).</summary>
    [HttpPost("{id:guid}/drafts")]
    public async Task<ActionResult<CmsPageDraftDto>> SaveDraft(Guid id, [FromBody] SaveCmsPageDraftCommand command)
        => Ok(await Mediator.Send(command with { PageId = id }));

    /// <summary>Publish a draft onto the page; the live content becomes a restore point first.</summary>
    [HttpPost("{id:guid}/drafts/{draftId:guid}/publish")]
    public async Task<ActionResult<CmsPageDto>> PublishDraft(Guid id, Guid draftId)
        => Ok(await Mediator.Send(new PublishCmsPageDraftCommand(id, draftId)));

    /// <summary>Edit a draft's name and content (the live page is not touched).</summary>
    [HttpPut("{id:guid}/drafts/{draftId:guid}")]
    public async Task<ActionResult<CmsPageDraftDto>> UpdateDraft(Guid id, Guid draftId, [FromBody] UpdateCmsPageDraftCommand command)
        => Ok(await Mediator.Send(command with { PageId = id, DraftId = draftId }));

    [HttpDelete("{id:guid}/drafts/{draftId:guid}")]
    public async Task<IActionResult> DeleteDraft(Guid id, Guid draftId)
    {
        await Mediator.Send(new DeleteCmsPageDraftCommand(id, draftId));
        return NoContent();
    }

    // ---- Widgets on the page ----

    [HttpGet("{id:guid}/widgets")]
    public async Task<ActionResult<List<CmsPageWidgetDto>>> Widgets(Guid id)
        => Ok(await Mediator.Send(new ListCmsPageWidgetsQuery(id)));

    [HttpPost("{id:guid}/widgets")]
    public async Task<ActionResult<List<CmsPageWidgetDto>>> AddWidget(Guid id, [FromBody] AddCmsPageWidgetCommand command)
        => Ok(await Mediator.Send(command with { PageId = id }));

    [HttpPut("{id:guid}/widgets/order")]
    public async Task<ActionResult<List<CmsPageWidgetDto>>> ReorderWidgets(Guid id, [FromBody] ReorderCmsPageWidgetsCommand command)
        => Ok(await Mediator.Send(command with { PageId = id }));

    [HttpPut("{id:guid}/widgets/{placementId:guid}")]
    public async Task<ActionResult<List<CmsPageWidgetDto>>> UpdateWidget(Guid id, Guid placementId, [FromBody] UpdateCmsPageWidgetCommand command)
        => Ok(await Mediator.Send(command with { PageId = id, PlacementId = placementId }));

    [HttpDelete("{id:guid}/widgets/{placementId:guid}")]
    public async Task<ActionResult<List<CmsPageWidgetDto>>> DeleteWidget(Guid id, Guid placementId)
        => Ok(await Mediator.Send(new DeleteCmsPageWidgetCommand(id, placementId)));

    /// <summary>Delete (soft) a CMS page. Returns 409 for protected system pages.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteCmsPageCommand(id));
        return NoContent();
    }
}
