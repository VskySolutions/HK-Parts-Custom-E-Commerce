using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Features.SystemSettings;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// System Settings (PHP Settings → System). Reading and saving values needs the Settings module; adding,
/// editing, deleting and copying setting definitions is SuperAdmin only, as on the old site (role 1).
/// <c>storeId</c> omitted = the "all stores" defaults.
/// </summary>
[Route("api/admin/system-settings")]
[RequireModule(Modules.Settings)]
public class AdminSystemSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> List([FromQuery] Guid? storeId)
        => Ok(await Mediator.Send(new GetSystemSettingsQuery(storeId)));

    /// <summary>Save values by code: <c>{ "values": { "code": "value" } }</c>.</summary>
    [HttpPut("values")]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> SaveValues([FromQuery] Guid? storeId, [FromBody] SaveValuesRequest body)
        => Ok(await Mediator.Send(new SaveSystemSettingValuesCommand(storeId, body.Values ?? new Dictionary<string, string?>())));

    /// <summary>Drop a store's override of one code so the "all stores" value applies again.</summary>
    [HttpDelete("values/{code}")]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> ResetValue(string code, [FromQuery] Guid storeId)
        => Ok(await Mediator.Send(new ResetSystemSettingValueCommand(storeId, code)));

    [HttpPost]
    [Authorize(Policy = Policies.SuperAdmin)]
    public async Task<ActionResult<SystemSettingDto>> Create([FromBody] CreateSystemSettingCommand command)
        => Ok(await Mediator.Send(command with { Scope = Domain.Entities.SystemSettingScopes.System }));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Policies.SuperAdmin)]
    public async Task<ActionResult<SystemSettingDto>> Update(Guid id, [FromBody] UpdateSystemSettingCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Policies.SuperAdmin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await Mediator.Send(new DeleteSystemSettingCommand(id));
        return NoContent();
    }

    /// <summary>Copy the "all stores" settings missing from a store into it. Returns how many were added.</summary>
    [HttpPost("copy-to-store/{storeId:guid}")]
    [Authorize(Policy = Policies.SuperAdmin)]
    public async Task<ActionResult<object>> CopyToStore(Guid storeId)
        => Ok(new { added = await Mediator.Send(new CopySystemSettingsToStoreCommand(storeId)) });

    public record SaveValuesRequest(IReadOnlyDictionary<string, string?>? Values);
}
