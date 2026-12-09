using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.Referrals;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Public side of Referral -> Programs: the storefront's <c>/{slug}</c> and <c>/r/{slug}</c> pages post here, then
/// send the visitor to the returned <c>redirectTo</c>. Unknown or inactive programs answer 404.
/// </summary>
[Route("api/storefront/referrals")]
[AllowAnonymous]
public class StorefrontReferralsController : ApiControllerBase
{
    public record VisitBody(string VisitorId, string? SessionId);

    [HttpPost("{slug}/visit")]
    public async Task<ActionResult<ReferralVisitResult>> Visit(string slug, [FromBody] VisitBody body)
    {
        // A miss is routine (the SPA probes every /{slug} here first), so answer 404 without throwing.
        var result = await Mediator.Send(new TrackReferralVisitCommand(slug, body.VisitorId, body.SessionId));
        return result is null ? NotFound() : Ok(result);
    }
}
