using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.FollowupEmails;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Links in Followup Emails: restore an abandoned cart, and review the items of an order (signed tokens, no sign-in).</summary>
[Route("api/storefront/followup")]
[AllowAnonymous]
public class StorefrontFollowupController : ApiControllerBase
{
    [HttpPost("cart-restore")]
    public async Task<ActionResult<RestoreFollowupCartResult>> RestoreCart([FromBody] TokenRequest body, CancellationToken ct)
        => Ok(await Mediator.Send(new RestoreFollowupCartCommand(body.Token), ct));

    [HttpGet("review")]
    public async Task<ActionResult<FollowupReviewOrderDto>> ReviewOrder([FromQuery] string? token, CancellationToken ct)
        => Ok(await Mediator.Send(new GetFollowupReviewOrderQuery(token), ct));

    [HttpPost("review")]
    public async Task<ActionResult<SubmitReviewsResult>> SubmitReviews([FromBody] SubmitFollowupReviewsCommand command, CancellationToken ct)
        => Ok(new SubmitReviewsResult(await Mediator.Send(command, ct)));

    public record TokenRequest(string? Token);
    public record SubmitReviewsResult(int Saved);
}
