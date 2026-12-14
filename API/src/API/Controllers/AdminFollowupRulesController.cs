using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.FollowupEmails;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Followup Emails (PHP Marketing → Followup Emails, <c>/echo/followup</c>): automatic abandoned-cart, after-order and
/// review-request emails, their test send and the log of what was sent. Same access as Email Templates.
/// </summary>
[Route("api/admin/followup-rules")]
[RequireModule(Modules.EmailTemplates)]
public class AdminFollowupRulesController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FollowupRuleDto>>> List(CancellationToken ct)
        => Ok(await Mediator.Send(new ListFollowupRulesQuery(), ct));

    /// <summary>Choices for the rule form: email templates (Marketing, followup.* first) and coupon promotions.</summary>
    [HttpGet("options")]
    public async Task<ActionResult<FollowupRuleOptionsDto>> Options(CancellationToken ct)
        => Ok(await Mediator.Send(new GetFollowupRuleOptionsQuery(), ct));

    /// <summary>Sent emails, newest first; filter by rule and email / coupon text.</summary>
    [HttpGet("logs")]
    public async Task<ActionResult<PaginatedList<FollowupLogDto>>> Logs([FromQuery] Guid? ruleId, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await Mediator.Send(new ListFollowupLogsQuery(ruleId, search, page, pageSize), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FollowupRuleDto>> Get(Guid id, CancellationToken ct)
        => Ok(await Mediator.Send(new GetFollowupRuleQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<FollowupRuleDto>> Create([FromBody] SaveFollowupRuleCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = null }, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FollowupRuleDto>> Update(Guid id, [FromBody] SaveFollowupRuleCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new DeleteFollowupRuleCommand(id), ct);
        return NoContent();
    }

    /// <summary>PHP "Test": send the rule's email to an address with sample content.</summary>
    [HttpPost("{id:guid}/test")]
    public async Task<IActionResult> Test(Guid id, [FromBody] TestRequest body, CancellationToken ct)
    {
        await Mediator.Send(new SendFollowupTestCommand(id, body.Email ?? string.Empty), ct);
        return NoContent();
    }

    /// <summary>Run every active rule now (instead of waiting for the next five-minute pass).</summary>
    [HttpPost("run")]
    public async Task<ActionResult<FollowupRunResult>> Run(CancellationToken ct)
        => Ok(await Mediator.Send(new RunFollowupEmailsCommand(), ct));

    public record TestRequest(string? Email);
}
