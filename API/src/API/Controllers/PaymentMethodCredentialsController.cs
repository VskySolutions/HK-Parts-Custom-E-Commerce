using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.API.Authorization;
using HKPartsEcommerce.Application.Common.Authorization;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>
/// The PHP payment methods PO, Affirm, Hosted PCI, FortisPay and CardPointe: their credentials and method settings.
/// Secrets are write-only (returned masked).
/// </summary>
[Route("api/integration-credentials")]
[RequireModule(Modules.Credentials)]
public class PaymentMethodCredentialsController : ApiControllerBase
{
    private const string Keys = "purchaseorder|affirm|hostedpci|fortispay|cardpointe";

    private static PaymentMethodType MethodOf(string provider) => provider.ToLowerInvariant() switch
    {
        "purchaseorder" => PaymentMethodType.PurchaseOrder,
        "affirm" => PaymentMethodType.Affirm,
        "hostedpci" => PaymentMethodType.HostedPci,
        "fortispay" => PaymentMethodType.FortisPay,
        _ => PaymentMethodType.CardPointe,
    };

    [HttpGet("{provider:regex(^(" + Keys + ")$)}")]
    public async Task<ActionResult<IReadOnlyList<IntegrationCredentialListItemDto>>> List(string provider)
        => Ok(await Mediator.Send(new ListPaymentMethodCredentialsQuery(MethodOf(provider))));

    // object: the concrete provider DTO is what must be serialized.
    [HttpGet("{provider:regex(^(" + Keys + ")$)}/{id:guid}")]
    public async Task<ActionResult<object>> Get(string provider, Guid id)
        => Ok((object)await Mediator.Send(new GetPaymentMethodCredentialQuery(MethodOf(provider), id)));

    [HttpDelete("{provider:regex(^(" + Keys + ")$)}/{id:guid}")]
    public async Task<IActionResult> Delete(string provider, Guid id)
    {
        await Mediator.Send(new DeletePaymentMethodCredentialCommand(MethodOf(provider), id));
        return NoContent();
    }

    [HttpPost("purchaseorder")]
    public async Task<ActionResult<PurchaseOrderCredentialDto>> CreatePurchaseOrder([FromBody] SavePurchaseOrderCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("purchaseorder/{id:guid}")]
    public async Task<ActionResult<PurchaseOrderCredentialDto>> UpdatePurchaseOrder(Guid id, [FromBody] SavePurchaseOrderCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPost("affirm")]
    public async Task<ActionResult<AffirmCredentialDto>> CreateAffirm([FromBody] SaveAffirmCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("affirm/{id:guid}")]
    public async Task<ActionResult<AffirmCredentialDto>> UpdateAffirm(Guid id, [FromBody] SaveAffirmCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPost("hostedpci")]
    public async Task<ActionResult<HostedPciCredentialDto>> CreateHostedPci([FromBody] SaveHostedPciCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("hostedpci/{id:guid}")]
    public async Task<ActionResult<HostedPciCredentialDto>> UpdateHostedPci(Guid id, [FromBody] SaveHostedPciCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPost("fortispay")]
    public async Task<ActionResult<FortisPayCredentialDto>> CreateFortisPay([FromBody] SaveFortisPayCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("fortispay/{id:guid}")]
    public async Task<ActionResult<FortisPayCredentialDto>> UpdateFortisPay(Guid id, [FromBody] SaveFortisPayCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    [HttpPost("cardpointe")]
    public async Task<ActionResult<CardPointeCredentialDto>> CreateCardPointe([FromBody] SaveCardPointeCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = null }));

    [HttpPut("cardpointe/{id:guid}")]
    public async Task<ActionResult<CardPointeCredentialDto>> UpdateCardPointe(Guid id, [FromBody] SaveCardPointeCredentialCommand command)
        => Ok(await Mediator.Send(command with { Id = id }));

    /// <summary>PHP "Test Credentials": inquireMerchant.</summary>
    [HttpPost("cardpointe/{id:guid}/test")]
    public async Task<ActionResult<GatewayTestResult>> TestCardPointe(Guid id)
        => Ok(await Mediator.Send(new TestCardPointeCredentialCommand(id)));
}
