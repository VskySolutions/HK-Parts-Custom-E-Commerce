using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Features.SystemSettings;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// Global Settings (PHP Settings → Global, <c>settings_global</c>): default SEO, contact emails, global scripts,
/// Google Analytics, image size, robots.txt and social URLs. Same engine as System Settings (scope "global"):
/// values need the Settings module, Restricted values only a SuperAdmin; adding, editing and deleting setting
/// definitions is SuperAdmin only, as on the old site. <c>storeId</c> omitted = the "all stores" values.
/// </summary>
[Route("api/admin/global-settings")]
[RequireModule(Modules.Settings)]
public class AdminGlobalSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> List([FromQuery] Guid? storeId)
        => Ok(await Mediator.Send(new GetSystemSettingsQuery(storeId, SystemSettingScopes.Global)));

    /// <summary>Save values by code: <c>{ "values": { "code": "value" } }</c>.</summary>
    [HttpPut("values")]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> SaveValues([FromQuery] Guid? storeId, [FromBody] AdminSystemSettingsController.SaveValuesRequest body)
        => Ok(await Mediator.Send(new SaveSystemSettingValuesCommand(storeId, body.Values ?? new Dictionary<string, string?>(), SystemSettingScopes.Global)));

    /// <summary>Drop a store's override of one code so the "all stores" value applies again.</summary>
    [HttpDelete("values/{code}")]
    public async Task<ActionResult<IReadOnlyList<SystemSettingDto>>> ResetValue(string code, [FromQuery] Guid storeId)
        => Ok(await Mediator.Send(new ResetSystemSettingValueCommand(storeId, code)));

    [HttpPost]
    [Authorize(Policy = Policies.SuperAdmin)]
    public async Task<ActionResult<SystemSettingDto>> Create([FromBody] CreateSystemSettingCommand command)
        => Ok(await Mediator.Send(command with { Scope = SystemSettingScopes.Global }));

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
}
