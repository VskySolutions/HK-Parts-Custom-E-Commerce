using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>AI-provider credentials (OpenAI, used by the SEO "Generate" button).</summary>
[Route("api/integration-credentials")]
[RequireModule(Modules.Credentials)]
public class AiCredentialsController : ApiControllerBase
{
    [HttpGet("openai")]
    public async Task<ActionResult<IReadOnlyList<IntegrationCredentialListItemDto>>> ListOpenAi()
        => Ok(await Mediator.Send(new ListOpenAiCredentialsQuery()));

    [HttpGet("openai/{id:guid}")]
    public async Task<ActionResult<OpenAiCredentialDto>> GetOpenAi(Guid id)
        => Ok(await Mediator.Send(new GetOpenAiCredentialQuery(id)));

    [HttpPost("openai")]
    public async Task<ActionResult<OpenAiCredentialDto>> CreateOpenAi([FromBody] SaveOpenAiCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("openai/{id:guid}")]
    public async Task<ActionResult<OpenAiCredentialDto>> UpdateOpenAi(Guid id, [FromBody] SaveOpenAiCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("openai/{id:guid}")]
    public async Task<IActionResult> DeleteOpenAi(Guid id)
    {
        await Mediator.Send(new DeleteOpenAiCredentialCommand(id));
        return NoContent();
    }
}
