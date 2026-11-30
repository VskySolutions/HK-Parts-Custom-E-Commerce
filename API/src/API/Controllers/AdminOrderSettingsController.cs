using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Features.Orders;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Order Settings (PHP parity): order number prefix/length, next number, new-order emails, customer dashboard window.</summary>
[Route("api/admin/order-settings")]
[RequireModule(Modules.Orders)]
public class AdminOrderSettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<OrderSettingsDto>> Get(CancellationToken ct)
        => Ok(await Mediator.Send(new GetOrderSettingsQuery(), ct));

    [HttpPut]
    public async Task<ActionResult<OrderSettingsDto>> Update([FromBody] UpdateOrderSettingsCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command, ct));
}

/// <summary>Country Settings (PHP parity): which countries buyers may bill to and ship to.</summary>
[Route("api/admin/country-settings")]
[RequireModule(Modules.Orders)]
public class AdminCountrySettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CountrySettingsDto>> Get(CancellationToken ct)
        => Ok(await Mediator.Send(new GetCountrySettingsQuery(), ct));

    [HttpPut]
    public async Task<ActionResult<CountrySettingsDto>> Update([FromBody] UpdateCountrySettingsCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command, ct));
}

/// <summary>Order Attributes (PHP parity): extra checkout questions and their dropdown choices.</summary>
[Route("api/admin/order-attributes")]
[RequireModule(Modules.Orders)]
public class AdminOrderAttributesController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<OrderAttributeDto>>> List(CancellationToken ct)
        => Ok(await Mediator.Send(new ListOrderAttributesQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderAttributeDto>> Get(Guid id, CancellationToken ct)
        => Ok(await Mediator.Send(new GetOrderAttributeQuery(id), ct));

    [HttpPost]
    public async Task<ActionResult<OrderAttributeDto>> Create([FromBody] SaveOrderAttributeCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = null }, ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<OrderAttributeDto>> Update(Guid id, [FromBody] SaveOrderAttributeCommand command, CancellationToken ct)
        => Ok(await Mediator.Send(command with { Id = id }, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await Mediator.Send(new DeleteOrderAttributeCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/choices")]
    public async Task<ActionResult<OrderAttributeDto>> AddChoice(Guid id, [FromBody] ChoiceBody body, CancellationToken ct)
        => Ok(await Mediator.Send(new SaveOrderAttributeChoiceCommand(id, null, body.Value), ct));

    [HttpPut("{id:guid}/choices/{choiceId:guid}")]
    public async Task<ActionResult<OrderAttributeDto>> UpdateChoice(Guid id, Guid choiceId, [FromBody] ChoiceBody body, CancellationToken ct)
        => Ok(await Mediator.Send(new SaveOrderAttributeChoiceCommand(id, choiceId, body.Value), ct));

    [HttpDelete("{id:guid}/choices/{choiceId:guid}")]
    public async Task<ActionResult<OrderAttributeDto>> DeleteChoice(Guid id, Guid choiceId, CancellationToken ct)
        => Ok(await Mediator.Send(new DeleteOrderAttributeChoiceCommand(id, choiceId), ct));

    [HttpPut("{id:guid}/choices/order")]
    public async Task<ActionResult<OrderAttributeDto>> ReorderChoices(Guid id, [FromBody] List<Guid> choiceIds, CancellationToken ct)
        => Ok(await Mediator.Send(new ReorderOrderAttributeChoicesCommand(id, choiceIds), ct));

    public record ChoiceBody(string Value);
}
