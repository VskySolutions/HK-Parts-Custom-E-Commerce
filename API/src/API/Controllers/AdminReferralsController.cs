using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Referrals;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Referral -> Programs (PHP edreamz/referral, admin /echo/referral-link): referral URLs with visit, unique-visit
/// and conversion counts, optional coupon, and a per-program Conversions report with CSV / Excel export.
/// </summary>
[Route("api/admin/referrals")]
[RequireModule(Modules.Referrals)]
public class AdminReferralsController : ApiControllerBase
{
    /// <summary>Paged list (program name ascending by default), searched by name, URL or redirect.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedList<ReferralLinkDto>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] string? linkType = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false)
        => Ok(await Mediator.Send(new ListReferralLinksQuery(page, pageSize, search, linkType, isActive, sortBy, sortDescending)));

    /// <summary>Program Type choices and assignable coupons for the form.</summary>
    [HttpGet("options")]
    public async Task<ActionResult<ReferralOptionsDto>> Options()
        => Ok(await Mediator.Send(new GetReferralOptionsQuery()));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReferralLinkDto>> Get(Guid id)
        => Ok(await Mediator.Send(new GetReferralLinkQuery(id)));

    [HttpPost]
    public async Task<ActionResult<ReferralLinkDto>> Create([FromBody] SaveReferralLinkCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ReferralLinkDto>> Update(Guid id, [FromBody] SaveReferralLinkCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteReferralLinkCommand(id));
        return NoContent();
    }

    /// <summary>Zero the program's counters and clear its visit log.</summary>
    [HttpPost("{id:guid}/reset-stats")]
    public async Task<ActionResult<ReferralLinkDto>> ResetStats(Guid id)
        => Ok(await Mediator.Send(new ResetReferralStatsCommand(id)));

    /// <summary>Orders placed through the program between two dates (default: this month to date).</summary>
    [HttpGet("{id:guid}/conversions")]
    public async Task<ActionResult<ReferralConversionReportDto>> Conversions(
        Guid id, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        => Ok(await Mediator.Send(new GetReferralConversionsQuery(id, startDate, endDate)));

    /// <summary>The Conversions report as <c>format=csv</c> (default) or <c>format=xlsx</c>.</summary>
    [HttpGet("{id:guid}/conversions/export")]
    public async Task<IActionResult> ExportConversions(
        Guid id, [FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null,
        [FromQuery] ReferralExportFormat format = ReferralExportFormat.Csv)
    {
        var file = await Mediator.Send(new ExportReferralConversionsQuery(id, startDate, endDate, format));
        return File(file.Content, file.ContentType, file.FileName);
    }
}
