using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.UrlRedirects;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Resolves an old (PHP-era) site path for the storefront: the SPA calls this for any URL it has no route for,
/// then moves the visitor to the returned URL. Unknown paths answer 404.
/// </summary>
[Route("api/storefront/redirects")]
[AllowAnonymous]
public class StorefrontRedirectsController : ApiControllerBase
{
    [HttpGet("resolve")]
    public async Task<ActionResult<ResolvedPathDto>> Resolve([FromQuery] string? path)
    {
        // A miss is routine (every unknown URL is probed here), so answer 404 without throwing.
        var result = await Mediator.Send(new ResolveStorefrontPathQuery(path ?? string.Empty));
        return result is null ? NotFound() : Ok(result);
    }
}
