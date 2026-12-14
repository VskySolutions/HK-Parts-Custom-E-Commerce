using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using HKPartsEcommerce.Application.Features.Commerce;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Application.Features.Payments;
using HKPartsEcommerce.Domain.Enums;
using HKPartsEcommerce.Application.Features.Recaptcha;
using HKPartsEcommerce.Application.Features.Orders;

namespace HKPartsEcommerce.API.Controllers;

/// <summary>Public storefront configuration endpoints consumed by the client app (WO-106/108).</summary>
[Route("api/storefront/config")]
[AllowAnonymous]
public class StorefrontConfigController : ApiControllerBase
{
    /// <summary>Public commerce config: the tenant's mode (Standard | InquiryOnly) and inquiry copy.</summary>
    [HttpGet("commerce")]
    public async Task<ActionResult<PublicCommerceConfigDto>> Commerce(CancellationToken cancellationToken)
        => Ok(await Mediator.Send(new GetPublicCommerceConfigQuery(), cancellationToken));

    /// <summary>Public reCAPTCHA config (Site Key, version, per-form flags) — never the Secret Key.</summary>
    [HttpGet("recaptcha")]
    public async Task<ActionResult<PublicRecaptchaConfigDto>> Recaptcha()
        => Ok(await Mediator.Send(new GetPublicRecaptchaConfigQuery()));

    /// <summary>Public Square Web Payments SDK config (Application Id, Location Id, environment) — never secrets.</summary>
    [HttpGet("square")]
    public async Task<ActionResult<PublicSquareConfigDto>> Square()
        => Ok(await Mediator.Send(new GetPublicSquareConfigQuery()));

    /// <summary>CardPointe hosted card field (tokenizer URL). No secrets.</summary>
    [HttpGet("cardpointe")]
    public async Task<ActionResult<PublicHostedCardConfigDto>> CardPointe()
        => Ok(await Mediator.Send(new GetPublicHostedCardConfigQuery(PaymentMethodType.CardPointe)));

    /// <summary>Hosted PCI card frame (site id, location, card types). No secrets.</summary>
    [HttpGet("hostedpci")]
    public async Task<ActionResult<PublicHostedCardConfigDto>> HostedPci()
        => Ok(await Mediator.Send(new GetPublicHostedCardConfigQuery(PaymentMethodType.HostedPci)));

    /// <summary>Country Settings: the countries buyers may not bill to / ship to (ISO codes).</summary>
    [HttpGet("countries")]
    public async Task<ActionResult<CountrySettingsDto>> Countries(CancellationToken ct)
        => Ok(await Mediator.Send(new GetCountrySettingsQuery(), ct));

    /// <summary>Order Attributes: the active extra questions the checkout asks, with dropdown choices.</summary>
    [HttpGet("order-attributes")]
    public async Task<ActionResult<List<OrderAttributeDto>>> OrderAttributes(CancellationToken ct)
        => Ok(await Mediator.Send(new ListCheckoutOrderAttributesQuery(), ct));

    /// <summary>Public Authorize.Net Accept.js config (API Login ID, Public Client Key, environment) — never secrets.</summary>
    [HttpGet("authorizenet")]
    public async Task<ActionResult<PublicAuthorizeNetConfigDto>> AuthorizeNet()
        => Ok(await Mediator.Send(new GetPublicAuthorizeNetConfigQuery()));

    /// <summary>Settings → Global for every page: title suffix, default meta, og:site_name, GA and head/footer scripts.</summary>
    [HttpGet("global")]
    public async Task<ActionResult<Application.Features.SystemSettings.PublicGlobalConfigDto>> Global(CancellationToken ct)
        => Ok(await Mediator.Send(new Application.Features.SystemSettings.GetPublicGlobalConfigQuery(), ct));

    /// <summary>Order confirmation tracking: "Order Confirmation Scripts" filled in + GA purchase data (orders placed in the last day).</summary>
    [HttpGet("global/order-tracking/{orderId:guid}")]
    public async Task<ActionResult<Application.Features.SystemSettings.OrderConfirmationTrackingDto>> OrderTracking(Guid orderId, CancellationToken ct)
        => Ok(await Mediator.Send(new Application.Features.SystemSettings.GetOrderConfirmationTrackingQuery(orderId), ct));
}
