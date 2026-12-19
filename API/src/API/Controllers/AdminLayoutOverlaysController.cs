using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Overlays;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Layout → Overlay Manager: popup campaigns and their overlays.</summary>
[Route("api/admin/layout/overlay-campaigns")]
[RequireModule(Modules.Cms)]
public class AdminLayoutOverlaysController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<OverlayCampaignDto>>> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? sortBy = null, [FromQuery] bool sortDescending = false, [FromQuery] bool? isActive = null, [FromQuery] string? type = null)
        => Ok(await Mediator.Send(new ListOverlayCampaignsQuery(page, pageSize, search, sortBy, sortDescending, isActive, type)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OverlayCampaignDto>> Get(Guid id) => Ok(await Mediator.Send(new GetOverlayCampaignQuery(id)));

    [HttpPost]
    public async Task<ActionResult<OverlayCampaignDto>> Create([FromBody] SaveOverlayCampaignCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<OverlayCampaignDto>> Update(Guid id, [FromBody] SaveOverlayCampaignCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteOverlayCampaignCommand(id));
        return NoContent();
    }

    // ---- Overlays inside a campaign ---------------------------------------------------------------

    [HttpGet("{campaignId:guid}/overlays")]
    public async Task<ActionResult<IReadOnlyList<OverlayDto>>> ListOverlays(Guid campaignId)
        => Ok(await Mediator.Send(new ListOverlaysQuery(campaignId)));

    [HttpGet("{campaignId:guid}/overlays/{id:guid}")]
    public async Task<ActionResult<OverlayDto>> GetOverlay(Guid campaignId, Guid id)
        => Ok(await Mediator.Send(new GetOverlayQuery(id)));

    [HttpPost("{campaignId:guid}/overlays")]
    public async Task<ActionResult<OverlayDto>> CreateOverlay(Guid campaignId, [FromBody] SaveOverlayCommand command)
        => Ok(await Mediator.Send(command with { Id = null, CampaignId = campaignId }));

    [HttpPut("{campaignId:guid}/overlays/{id:guid}")]
    public async Task<ActionResult<OverlayDto>> UpdateOverlay(Guid campaignId, Guid id, [FromBody] SaveOverlayCommand command)
        => Ok(await Mediator.Send(command with { Id = id, CampaignId = campaignId }));

    [HttpPost("{campaignId:guid}/overlays/{id:guid}/reset-stats")]
    public async Task<ActionResult<OverlayDto>> ResetStats(Guid campaignId, Guid id)
        => Ok(await Mediator.Send(new ResetOverlayStatsCommand(id)));

    [HttpDelete("{campaignId:guid}/overlays/{id:guid}")]
    public async Task<IActionResult> DeleteOverlay(Guid campaignId, Guid id)
    {
        await Mediator.Send(new DeleteOverlayCommand(id));
        return NoContent();
    }
}
