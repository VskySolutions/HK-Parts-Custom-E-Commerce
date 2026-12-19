using FluentValidation;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Common.Validation;

namespace HKPartsEcommerce.Application.Features.Checkout;

/// <summary>
/// Rejects links and markup in every free-text field of a checkout / inquiry address (see <see cref="NoLinkRules"/>).
/// These values are echoed into the order confirmation, invoice and admin notification emails, which is exactly what
/// order-confirmation spam relies on. Used as a child validator by <see cref="PlaceCheckoutCommandValidator"/> (ship-to
/// and bill-to) and <see cref="SubmitInquiryCommandValidator"/> (contact).
/// </summary>
public class CheckoutAddressNoLinksValidator : AbstractValidator<CheckoutAddress>
{
    public CheckoutAddressNoLinksValidator()
    {
        RuleFor(x => x.FirstName).NoLinks();
        RuleFor(x => x.LastName).NoLinks();
        RuleFor(x => x.Line1).NoLinks();
        RuleFor(x => x.Line2).NoLinks();
        RuleFor(x => x.City).NoLinks();
        RuleFor(x => x.Region).NoLinks();
        RuleFor(x => x.PostalCode).NoLinks();
        RuleFor(x => x.Landmark).NoLinks();
        RuleFor(x => x.PhoneNumber).NoLinks();
    }
}
