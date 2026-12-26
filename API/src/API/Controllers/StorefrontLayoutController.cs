using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.CmsBlocks;
using HKPartsEcommerce.Application.Features.CmsComponents;
using HKPartsEcommerce.Application.Features.CmsCtas;
using HKPartsEcommerce.Application.Features.CmsMarketingPanels;
using HKPartsEcommerce.Application.Features.CmsWidgets;
using HKPartsEcommerce.Application.Features.Overlays;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Public storefront read API for the Layout content: blocks, marketing panels, CTAs, component entries,
/// page widgets and overlay campaigns (plus overlay view/conversion tracking). Only active, in-window
/// content is returned.
/// </summary>
[Route("api/storefront/layout")]
[AllowAnonymous]
public class StorefrontLayoutController : ApiControllerBase
{
    /// <summary>Active blocks by alias: <c>?aliases=footer-about,header-promo</c>.</summary>
    [HttpGet("blocks")]
    public async Task<ActionResult<IReadOnlyList<CmsBlockPublicDto>>> Blocks([FromQuery] string? aliases = null)
        => Ok(await Mediator.Send(new GetPublicCmsBlocksQuery((aliases ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))));

    [HttpGet("marketing-panels")]
    public async Task<ActionResult<IReadOnlyList<CmsMarketingPanelDto>>> MarketingPanels([FromQuery] int limit = 50)
        => Ok(await Mediator.Send(new GetPublicCmsMarketingPanelsQuery(limit)));

    [HttpGet("ctas")]
    public async Task<ActionResult<IReadOnlyList<CmsCtaPublicDto>>> Ctas([FromQuery] string? pageSlug = null, [FromQuery] string? location = null)
        => Ok(await Mediator.Send(new GetPublicCmsCtasQuery(pageSlug, location)));

    /// <summary>Live entries of a component, e.g. <c>/components/testimonials/entries?featuredOnly=true</c>.</summary>
    [HttpGet("components/{alias}/entries")]
    public async Task<ActionResult<IReadOnlyList<CmsComponentEntryPublicDto>>> ComponentEntries(string alias,
        [FromQuery] string? categorySlug = null, [FromQuery] bool? featuredOnly = null, [FromQuery] string? pageSlug = null,
        [FromQuery] Guid? productCategoryId = null, [FromQuery] int limit = 50, [FromQuery] Guid? parentEntryId = null,
        [FromQuery] Guid? productId = null)
        => Ok(await Mediator.Send(new GetPublicCmsComponentEntriesQuery(alias, categorySlug, featuredOnly, pageSlug, productCategoryId, limit, ParentEntryId: parentEntryId, ProductId: productId)));

    /// <summary>One live entry by slug, e.g. a Media Center article: <c>/components/media/entries/by-slug/{slug}</c>.</summary>
    [HttpGet("components/{alias}/entries/by-slug/{slug}")]
    public async Task<ActionResult<CmsComponentEntryPublicDto>> ComponentEntry(string alias, string slug)
        => Ok(await Mediator.Send(new GetPublicCmsComponentEntryQuery(alias, slug)));

    /// <summary>Approved comments of an entry (components with comments switched on, e.g. Media articles).</summary>
    [HttpGet("components/{alias}/entries/by-slug/{slug}/comments")]
    public async Task<ActionResult<IReadOnlyList<CmsCommentPublicDto>>> EntryComments(string alias, string slug)
        => Ok(await Mediator.Send(new GetPublicEntryCommentsQuery(alias, slug)));

    /// <summary>Posts a visitor comment; it shows once an admin approves it.</summary>
    [HttpPost("components/{alias}/entries/by-slug/{slug}/comments")]
    public async Task<IActionResult> PostEntryComment(string alias, string slug, [FromBody] PostEntryCommentRequest body)
    {
        await Mediator.Send(new PostPublicEntryCommentCommand(alias, slug, body.Author, body.Comment, body.Email,
            HttpContext.Connection.RemoteIpAddress?.ToString(), body.RecaptchaToken));
        return NoContent();
    }

    /// <summary>Active categories of a component (Media Center category nav).</summary>
    [HttpGet("components/{alias}/categories")]
    public async Task<ActionResult<IReadOnlyList<CmsComponentCategoryPublicDto>>> ComponentCategories(string alias)
        => Ok(await Mediator.Send(new GetPublicCmsComponentCategoriesQuery(alias)));

    [HttpGet("widgets")]
    public async Task<ActionResult<IReadOnlyList<CmsWidgetPublicDto>>> Widgets([FromQuery] string pageSlug)
        => Ok(await Mediator.Send(new GetPublicCmsWidgetsQuery(pageSlug)));

    /// <summary>The first active widget with this template (category pages: testimonials / features). 204 when none.</summary>
    [HttpGet("widgets/by-template/{template}")]
    public async Task<IActionResult> WidgetByTemplate(string template)
    {
        var widget = await Mediator.Send(new GetPublicCmsWidgetByTemplateQuery(template));
        return widget is null ? NoContent() : Ok(widget);
    }

    /// <summary>Overlay campaigns for the current page. Signed-in state comes from the shopper's token, if any.</summary>
    [HttpGet("overlays")]
    public async Task<ActionResult<IReadOnlyList<OverlayCampaignPublicDto>>> Overlays([FromQuery] string? path = null,
        [FromQuery] string? pageSlug = null, [FromQuery] string? flags = null)
        => Ok(await Mediator.Send(new GetPublicOverlaysQuery(path, pageSlug, flags, User.Identity?.IsAuthenticated == true)));

    [HttpPost("overlays/{overlayId:guid}/view")]
    public async Task<IActionResult> TrackView(Guid overlayId)
    {
        await Mediator.Send(new TrackOverlayEventCommand(overlayId, Conversion: false));
        return NoContent();
    }

    [HttpPost("overlays/{overlayId:guid}/conversion")]
    public async Task<IActionResult> TrackConversion(Guid overlayId)
    {
        await Mediator.Send(new TrackOverlayEventCommand(overlayId, Conversion: true));
        return NoContent();
    }
}

public record PostEntryCommentRequest(string Author, string Comment, string? Email = null, string? RecaptchaToken = null);
