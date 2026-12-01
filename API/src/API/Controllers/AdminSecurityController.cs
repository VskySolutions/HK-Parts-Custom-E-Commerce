using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Features.Security;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Security (PHP <c>/echo/firewall</c>): admin two-factor settings and the trusted IP list.
/// </summary>
[Route("api/admin/security")]
[RequireModule(Modules.Settings)]
public class AdminSecurityController : ApiControllerBase
{
    [HttpGet("settings")]
    public async Task<ActionResult<SecuritySettingsDto>> GetSettings()
        => Ok(await Mediator.Send(new GetSecuritySettingsQuery()));

    [HttpPut("settings")]
    public async Task<ActionResult<SecuritySettingsDto>> UpdateSettings([FromBody] UpdateSecuritySettingsCommand command)
        => Ok(await Mediator.Send(command));

    [HttpGet("trusted-ips")]
    public async Task<ActionResult<IReadOnlyList<TrustedIpDto>>> ListTrustedIps()
        => Ok(await Mediator.Send(new ListTrustedIpsQuery()));

    [HttpPost("trusted-ips")]
    public async Task<ActionResult<TrustedIpDto>> AddTrustedIp([FromBody] AddTrustedIpCommand command)
        => Ok(await Mediator.Send(command));

    [HttpDelete("trusted-ips/{id:guid}")]
    public async Task<IActionResult> DeleteTrustedIp(Guid id)
    {
        await Mediator.Send(new DeleteTrustedIpCommand(id));
        return NoContent();
    }

    /// <summary>The caller's IP as the API sees it, so an admin can trust their own address before enabling 2FA.</summary>
    [HttpGet("my-ip")]
    public ActionResult<object> MyIp()
        => Ok(new { ipAddress = HKPartsEcommerce.Infrastructure.Security.TwoFactorLoginService.NormalizeIp(
            HttpContext.Connection.RemoteIpAddress?.ToString()) });
}
