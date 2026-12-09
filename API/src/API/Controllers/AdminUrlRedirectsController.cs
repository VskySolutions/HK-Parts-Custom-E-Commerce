using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.UrlRedirects;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// CMS → SEO → URL Redirects: old site paths (PHP slug redirects) that send visitors to a new URL.
/// Gated by <see cref="Modules.Cms"/>, like the rest of the SEO screens.
/// </summary>
[Route("api/admin/seo/redirects")]
[RequireModule(Modules.Cms)]
public class AdminUrlRedirectsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<UrlRedirectDto>>> List([FromQuery] ListUrlRedirectsQuery query)
        => Ok(await Mediator.Send(query));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UrlRedirectDto>> Get(Guid id)
        => Ok(await Mediator.Send(new GetUrlRedirectQuery(id)));

    [HttpPost]
    public async Task<ActionResult<UrlRedirectDto>> Create([FromBody] SaveUrlRedirectCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UrlRedirectDto>> Update(Guid id, [FromBody] SaveUrlRedirectCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteUrlRedirectCommand(id));
        return NoContent();
    }

    /// <summary>Where a path would send a visitor right now (redirects, then page/category/product/brand slugs).</summary>
    [HttpGet("test")]
    public async Task<ActionResult<ResolvedPathDto>> Test([FromQuery] string path)
    {
        var result = await Mediator.Send(new ResolveStorefrontPathQuery(path));
        return result is null ? NotFound() : Ok(result);
    }
}
