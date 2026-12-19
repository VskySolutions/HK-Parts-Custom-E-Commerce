using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Common.Validation;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Checkout;

/// <summary>
/// Pure (no-DB) tests for the order-confirmation spam guard: links and markup are refused in the name / address /
/// PO fields that are echoed into outgoing emails, while ordinary names and street addresses still pass.
/// </summary>
public class NoLinkRulesTests
{
    [Theory]
    [InlineData("Please review your order https://is.gd/uAfr5M")] // the live PHP spam order
    [InlineData("PO-https://is.gd/uAfr5M")]
    [InlineData("http://example.org")]
    [InlineData("hxxps://evil.example")]
    [InlineData("visit www.example")]
    [InlineData("is.gd/uAfr5M")]
    [InlineData("bit.ly/abc")]
    [InlineData("Claim at evil.com now")]
    [InlineData("WIN.XYZ")]
    public void Links_are_detected(string value) => Assert.True(NoLinkRules.ContainsLink(value));

    [Theory]
    [InlineData("John")]
    [InlineData("Mary-Ann O'Neil")]
    [InlineData("1 Main St.")]
    [InlineData("St.Paul")]
    [InlineData("Ft.Myers")]
    [InlineData("Mt.Vernon")]
    [InlineData("Apt. 4B, P.O. Box 12")]
    [InlineData("J.R.R. Tolkien")]
    [InlineData("PO-2026-0042")]
    [InlineData("(610) 555-1212 ext. 3")]
    [InlineData("c/o Smith & Sons, Inc.")]
    [InlineData("")]
    [InlineData(null)]
    public void Ordinary_values_pass(string? value) => Assert.False(NoLinkRules.ContainsLink(value));

    [Fact]
    public void Markup_is_detected() => Assert.True(NoLinkRules.ContainsMarkup("<a href=x>John</a>"));

    private static CheckoutAddress Address(string first = "John", string last = "Smith", string line1 = "1 Main St") =>
        new(first, last, "john@example.com", line1, null, "Allentown", "PA", "18104", "US");

    private static PlaceCheckoutCommand Place(CheckoutAddress shipTo, CheckoutAddress? billTo = null, string? po = null) =>
        new(new PlaceCheckoutRequest(null, "s1", shipTo, "std", PaymentMethodType.CashOnDelivery, null, null,
            BillTo: billTo, PoNumber: po));

    [Fact]
    public void Checkout_with_clean_details_passes()
    {
        var result = new PlaceCheckoutCommandValidator().Validate(Place(Address(), Address(), "PO-1234"));
        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void Checkout_rejects_link_in_ship_to_name()
    {
        var result = new PlaceCheckoutCommandValidator().Validate(Place(Address(first: "Please review your order https://is.gd/uAfr5M")));
        Assert.Contains(result.Errors, e => e.PropertyName.EndsWith("ShipTo.FirstName"));
    }

    [Fact]
    public void Checkout_rejects_link_in_bill_to_and_po_number()
    {
        var result = new PlaceCheckoutCommandValidator().Validate(
            Place(Address(), Address(last: "bit.ly/x"), po: "PO-https://is.gd/uAfr5M"));
        Assert.Contains(result.Errors, e => e.PropertyName.EndsWith("BillTo.LastName"));
        Assert.Contains(result.Errors, e => e.PropertyName.EndsWith("PoNumber") && e.ErrorMessage.StartsWith("PO number"));
    }

    [Fact]
    public void Inquiry_rejects_link_in_contact_name()
    {
        var cmd = new SubmitInquiryCommand(new SubmitInquiryRequest(null, "s1",
            Address(first: "www.spam.example") with { PhoneNumber = "6105551212" }, null, null, null, null));
        var result = new SubmitInquiryCommandValidator().Validate(cmd);
        Assert.Contains(result.Errors, e => e.PropertyName.EndsWith("Contact.FirstName"));
    }
}
