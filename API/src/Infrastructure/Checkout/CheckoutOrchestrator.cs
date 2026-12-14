using System.Globalization;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Checkout;
using HKPartsEcommerce.Application.Features.Customers;
using HKPartsEcommerce.Application.Features.Ffl;
using HKPartsEcommerce.Application.Features.GiftCertificates;
using HKPartsEcommerce.Application.Features.IntegrationCredentials;
using HKPartsEcommerce.Application.Features.Inventory;
using HKPartsEcommerce.Application.Features.OrderRouting;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Application.Features.Payments;
using HKPartsEcommerce.Application.Features.Shipping;
using HKPartsEcommerce.Domain.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Infrastructure.Checkout;

/// <summary>
/// The checkout capstone (WO-30, REQ-CHK-003). Wires the already-built commerce services into the
/// canonical checkout sequence: load cart → route to a store → enforce guest-ordering policy → quote
/// shipping → evaluate discounts/coupons → calculate tax → (on placement) create the order, authorize
/// payment, and finalize. Pricing math is shared between <see cref="QuoteAsync"/> and
/// <see cref="PlaceAsync"/> via <see cref="BuildAsync"/>, so a quote and its placement agree.
/// </summary>
public class CheckoutOrchestrator : ICheckoutOrchestrator
{
    private readonly IApplicationDbContext _db;
    private readonly IOrderRoutingEngine _routing;
    private readonly IShippingRateService _shipping;
    private readonly IShippingOptionSelector _shippingSelector;
    private readonly IDiscountService _discounts;
    private readonly ICouponService _coupons;
    private readonly ITaxCalculationService _tax;
    private readonly IPaymentGatewayRouter _payments;
    private readonly ICurrentUserService _current;
    private readonly IDateTimeProvider _clock;
    private readonly IEmailTemplateSender _templates;
    private readonly IPublisher _publisher;
    private readonly ICustomerGroupService _customerGroups;
    private readonly IInventoryService _inventory;
    private readonly IRewardPointsService _points;
    private readonly ICommerceModeService _commerce;
    private readonly IGiftCertificateService? _giftCertificates;
    private readonly ISettingsService? _settings;
    private readonly ICheckoutLockService? _checkoutLocks;
    private readonly IAddressVerificationService? _addressVerification;

    /// <summary>The ship-to verification of the order being placed (AV-15), copied onto its shipping row. Set by PlaceAsync.</summary>
    private (AddressVerificationStatus Status, bool Overridden)? _placementAddressCheck;

    /// <summary>The validated order-attribute answers for the order being placed (Order Attributes).</summary>
    private List<OrderAttributeValue> _placementAttributeValues = new();

    public CheckoutOrchestrator(
        IApplicationDbContext db,
        IOrderRoutingEngine routing,
        IShippingRateService shipping,
        IShippingOptionSelector shippingSelector,
        IDiscountService discounts,
        ICouponService coupons,
        ITaxCalculationService tax,
        IPaymentGatewayRouter payments,
        ICurrentUserService current,
        IDateTimeProvider clock,
        IEmailTemplateSender templates,
        IPublisher publisher,
        ICustomerGroupService customerGroups,
        IInventoryService inventory,
        IRewardPointsService points,
        ICommerceModeService commerce,
        // Optional so existing composition (tests) keeps working; DI always supplies them.
        IGiftCertificateService? giftCertificates = null,
        ISettingsService? settings = null,
        ICheckoutLockService? checkoutLocks = null,
        IAddressVerificationService? addressVerification = null)
    {
        _db = db;
        _routing = routing;
        _shipping = shipping;
        _shippingSelector = shippingSelector;
        _discounts = discounts;
        _coupons = coupons;
        _tax = tax;
        _payments = payments;
        _current = current;
        _clock = clock;
        _templates = templates;
        _publisher = publisher;
        _customerGroups = customerGroups;
        _inventory = inventory;
        _points = points;
        _commerce = commerce;
        _giftCertificates = giftCertificates;
        _settings = settings;
        _checkoutLocks = checkoutLocks;
        _addressVerification = addressVerification;
    }

    public async Task<CheckoutQuote> QuoteAsync(CheckoutQuoteRequest req, CancellationToken ct)
    {
        var priced = await BuildAsync(
            req.CartId, req.SessionId, req.ShipTo, req.ShippingMethodId,
            requestCouponCode: null, forPlacement: false, req.PickupInStore, req.PickupStoreId, req.AddOns, ct,
            req.FflShippingMethodId, req.FflAddOns);

        // Guest checkout (U-05): the admin switch, account-required items, the guest order limit and the store's
        // own policy, reported with one reason so the storefront can say why and offer sign-in instead.
        var guestSettings = await GuestCheckoutSettingsStore.LoadAsync(_settings, ct);
        var guestBlock = priced.Routing.IsRouted || priced.IsPickup || priced.IsInquiry
            ? await GuestBlockReasonAsync(priced, guestSettings, ct)
            : null;

        var quote = new CheckoutQuote
        {
            GuestBlockedCode = guestBlock,
            GuestBlockedReason = guestBlock is null ? null : GuestBlockReasons.Message(guestBlock, guestSettings.MaxOrderTotal),
            Subtotal = priced.Subtotal,
            BaseSubtotal = priced.BaseSubtotal,
            GroupDiscountTotal = priced.GroupDiscountTotal,
            GroupDiscountName = priced.GroupDiscountName,
            Discounts = priced.Discounts,
            DiscountTotal = priced.DiscountTotal,
            ShippingOptions = priced.ShippingOptions.ToList(),
            ShippingTotal = priced.ShippingTotal,
            ShippingMethodTotal = priced.Ffl is { } fflPart
                ? (priced.Shipping?.MethodPrice ?? 0m) + fflPart.Pricing.MethodPrice
                : priced.Shipping?.MethodPrice ?? priced.ShippingTotal,
            ShippingAddOns = ToAddOnQuote(priced.Shipping),
            Tax = priced.Tax,
            TaxTotal = priced.TaxTotal,
            Total = priced.Total,
            AssignedStoreId = priced.Routing.AssignedStoreId,
            IsRoutable = priced.Routing.IsRouted,
            UnroutableReason = priced.Routing.IsRouted || priced.IsPickup || priced.IsInquiry ? null : UnroutableReason(priced.Routing),
            GuestOrderingAllowed = priced.GuestOrderingAllowed && guestBlock is null,
            IsInquiry = priced.IsInquiry,
        };

        // The FFL shipment (§5.8): the dealer and the options rated to the dealer's address.
        if (priced.Ffl is { } ffl)
        {
            quote.Ffl = new CheckoutFflQuote
            {
                HasNonFflItems = ffl.HasNonFflItems,
                Dealer = ffl.Dealer is null ? null : FflDirectory.ToDto(ffl.Dealer, _clock.UtcNow),
                DealerRequired = ffl.Dealer is null,
                DealerMessage = ffl.DealerIssue,
                ShippingOptions = ffl.Options.ToList(),
                SelectedMethodId = ffl.Selected?.MethodId,
                ShippingTotal = ffl.Pricing.ShippingTotal,
                ShippingMethodTotal = ffl.Pricing.MethodPrice,
                AddOns = ToAddOnQuote(ffl.Pricing),
                ItemCount = ffl.Pricing.ItemCount,
                DeclaredValue = ffl.Pricing.DeclaredValue,
            };
        }

        // An inquiry takes no payment, so no method is offered and none may be selected — the storefront
        // renders the request form instead of the payment step.
        // Only a routed order has a fulfilling store, and so a concrete set of payment methods to offer.
        if (priced.Store is not null && !priced.IsInquiry)
        {
            var (methods, authNetName) = await ApplyMethodRulesAsync(
                FilterForGuest(await FilterForGiftCertificatePurchaseAsync(await AvailablePaymentMethodsAsync(priced.Store, ct), priced.Lines, ct), guestSettings),
                priced.Total, ct);
            // PHP parity: Square's "Display Name" (e.g. "Credit Card") replaces the gateway name at checkout.
            var squareName = methods.Any(m => m.Method == PaymentMethodType.Square)
                ? await _db.SquareCredentials.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc)
                    .Select(c => c.DisplayName).FirstOrDefaultAsync(ct)
                : null;
            var rowNames = new Dictionary<PaymentMethodType, string?>();
            foreach (var m in methods.Where(m => PaymentMethodCredentials.Methods.Contains(m.Method)))
                rowNames[m.Method] = (await PaymentMethodCredentials.ActiveAsync(_db, m.Method, ct))?.DisplayName;
            quote.AvailablePaymentMethods = methods
                .Select(m => new PaymentMethodOption
                {
                    Method = m.Method.ToString(),
                    IsProduction = m.IsProduction,
                    FeePercent = m.FeePercent,
                    DisplayName = m.Method switch
                    {
                        PaymentMethodType.AuthorizeNet => authNetName,
                        PaymentMethodType.Square => string.IsNullOrWhiteSpace(squareName) ? null : squareName.Trim(),
                        _ => rowNames.GetValueOrDefault(m.Method),
                    },
                })
                .ToList();
        }

        // Gift certificate: same formula as the placed order (PY-21) — min(balance, grand total after points).
        quote.AmountDue = priced.Total;
        if (!priced.IsInquiry)
        {
            var netTotal = priced.Total - PointsDiscountFor(priced);
            var (certificate, apply) = await ResolveGiftCertificateAsync(priced.Cart, priced.Lines, netTotal, ct);
            if (certificate is not null)
            {
                quote.GiftCertificateCode = certificate.Code;
                quote.GiftCertificateBalance = certificate.CurrentBalance;
                quote.GiftCertificateApplied = apply;
                quote.AmountDue = priced.Total - apply;
                quote.PayWithGiftCertificate = apply > 0m && netTotal - apply == 0m;
            }

            // 6.1: which payment view to render. The storefront renders exactly this.
            quote.PaymentMode = quote.PayWithGiftCertificate
                ? CheckoutPaymentModes.GiftCertificate
                : netTotal - quote.GiftCertificateApplied <= 0m && priced.Store is not null
                    ? CheckoutPaymentModes.None
                    : CheckoutPaymentModes.Methods;
            if (quote.PaymentMode == CheckoutPaymentModes.None)
                quote.AvailablePaymentMethods.Clear();

            // Checkout settings: terms, state notice, session expiry, low-stock lock (CK-20, SH-23, SH-40).
            var settings = await CheckoutSettingsStore.LoadAsync(_settings, ct);
            quote.TermsRequired = settings.TermsRequired;
            quote.TermsText = settings.TermsText;
            quote.TermsUrl = settings.TermsUrl;
            if (!priced.IsPickup)
                quote.StateNotice = CheckoutSettingsStore.NoticeFor(settings, req.ShipTo?.Region);

            await TouchCheckoutActivityAsync(priced.Cart.Id, ct);
            await CaptureGuestContactAsync(priced.Cart.Id, req.ShipTo?.Email, req.MarketingOptIn, ct);
            if (settings.SessionTimeoutSeconds > 0)
                quote.CheckoutExpiresUtc = _clock.UtcNow.AddSeconds(settings.SessionTimeoutSeconds);
            quote.CheckoutLockExpiresUtc = await AcquireCheckoutLocksAsync(priced, ct);
        }

        // The active tax provider (for the storefront's "calculated via …" indicator); defaults to FlatRate
        // when no configuration row exists, mirroring TaxCalculationService.
        quote.TaxProvider = (await _db.TaxProviderConfigurations
            .AsNoTracking()
            .Select(c => (TaxProviderType?)c.ActiveProvider)
            .FirstOrDefaultAsync(ct) ?? TaxProviderType.FlatRate).ToString();

        return quote;
    }

    /// <summary>
    /// Payment methods offered for an order fulfilled by <paramref name="store"/>: the active/enabled +
    /// credential-configured gateways (<see cref="IPaymentGatewayRouter.AvailableMethodsAsync"/>), minus the
    /// manual methods this store switches off (<see cref="Domain.Entities.Store.CashOnDeliveryEnabled"/>,
    /// <see cref="Domain.Entities.Store.BankTransferEnabled"/>). Both settle at the store rather than through
    /// a gateway, so whether they can be honoured is the fulfilling store's call, not the platform's.
    /// </summary>
    private async Task<IReadOnlyList<PaymentMethodAvailability>> AvailablePaymentMethodsAsync(Domain.Entities.Store store, CancellationToken ct)
    {
        var methods = await _payments.AvailableMethodsAsync(ct);
        return methods.Where(m => m.Method switch
        {
            PaymentMethodType.CashOnDelivery => store.CashOnDeliveryEnabled,
            PaymentMethodType.BankTransfer => store.BankTransferEnabled,
            _ => true,
        }).ToList();
    }

    public async Task<CheckoutResult> PlaceAsync(PlaceCheckoutRequest req, CancellationToken ct)
    {
        // Placement re-prices the whole checkout from current data: the chosen method must still be offered,
        // the destination rules run again (OP-54), and the add-ons are re-priced from the current rules.
        var priced = await BuildAsync(
            req.CartId, req.SessionId, req.ShipTo, req.SelectedShippingMethodId,
            requestCouponCode: req.CouponCode, forPlacement: true, req.PickupInStore, req.PickupStoreId, req.AddOns, ct,
            req.SelectedFflShippingMethodId, req.FflAddOns);

        // Inquiry carts never reach a gateway (REQ-INQ-001). The storefront already renders the request
        // form instead of the payment step, but the switch is enforced here so a crafted request cannot
        // pay for a quote-only cart — or pay at all in an inquiry-only tenant.
        if (priced.IsInquiry)
            throw new ConflictException(
                "This store does not accept online payment for these items. Please submit an inquiry instead.");

        // Guest checkout (U-05, A-01/02/04): a guest placement the quote would not offer is refused with 401, so
        // posting "guest" straight to the API cannot get round the admin switch (acceptance criterion 4).
        var guestSettings = await GuestCheckoutSettingsStore.LoadAsync(_settings, ct);
        if (await GuestBlockReasonAsync(priced, guestSettings, ct) is string guestBlock)
            throw new UnauthorizedException(GuestBlockReasons.Message(guestBlock, guestSettings.MaxOrderTotal));
        await EnsureGuestEmailHasNoAccountAsync(req, ct);

        // Address verification (AV-01/10/14): the buyer's ship-to, re-checked before anything is charged, so a
        // client that skipped the verify step cannot place an order to an address the provider rejected.
        _placementAddressCheck = await VerifyShipToForPlacementAsync(req.ShipTo, priced, ct);

        // Pre-payment checks (CK-01..03, SH-41, PY-10..15), before any gateway is contacted and on every path
        // (gateway, gift certificate, zero total — PY-41): session, terms, blacklist, low-stock lock.
        var settings = await CheckoutSettingsStore.LoadAsync(_settings, ct);
        EnsureCheckoutNotExpired(priced.Cart, settings);
        if (settings.TermsRequired && req.TermsAccepted != true)
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.TermsRequired,
                "You must accept our terms and conditions to place your order.");
        EnsureBillingAddress(req, priced);
        await EnsureCountriesAllowedAsync(req, priced, ct);
        // Order Attributes: required answers present, dropdown answers one of the choices (400 otherwise).
        _placementAttributeValues = await OrderAttributeAnswers.BuildAsync(_db, req.OrderAttributes, ct);
        // PHP checked the pickup method's countries against the buyer's; a pickup order's only buyer address is the billing one.
        if (priced.IsPickup && (await PickupMethodDto.LoadAsync(_db, ct)).ShipToCountries is { Count: > 0 } pickupCountries
            && !pickupCountries.Contains((EffectiveBillTo(req, priced)?.CountryCode ?? string.Empty).Trim().ToUpperInvariant()))
            throw new ConflictException("Pickup in store is not available for your billing country.");
        await EnsureNotBlacklistedAsync(req, priced, settings, ct);
        await AcquireCheckoutLocksAsync(priced, ct);
        await TouchCheckoutActivityAsync(priced.Cart.Id, ct);

        // The buyer is charged the price they saw, or nothing: refuse before any order or charge exists.
        EnsureShownPricesHold(req, priced);

        // One placement per cart at a time (OP-56): a double-submitted payment form must not charge twice.
        var lockUntil = await AcquirePlacementLockAsync(priced.Cart.Id, ct);
        try
        {
            return await PlaceCoreAsync(req, priced, ct);
        }
        finally
        {
            await ReleasePlacementLockAsync(priced.Cart.Id, lockUntil);
        }
    }

    /// <summary>
    /// Verifies the ship-to of the buyer's own shipment (docs/shipstation-verification-requirements.md §4). Skipped
    /// for pickup and for an FFL-only cart, whose only shipment goes to a dealer from the licensed directory (AV-03);
    /// a mixed cart verifies the buyer's address (AV-04). The cart's last verify answer is reused when the address
    /// is unchanged (AV-06); otherwise the address is checked now. Invalid → 409 ADDRESS_INVALID; provider down →
    /// allowed and flagged unless the admin chose to block (AV-14). Null when verification did not apply.
    /// </summary>
    private async Task<(AddressVerificationStatus Status, bool Overridden)?> VerifyShipToForPlacementAsync(
        CheckoutAddress shipTo, PricedCheckout priced, CancellationToken ct)
    {
        if (_addressVerification is null || priced.IsPickup || priced.Shipping is null)
            return null;

        var hash = Application.Features.AddressVerification.AddressVerificationSupport.Hash(
            Application.Features.AddressVerification.AddressVerificationSupport.ToVerifiable(shipTo));
        var cart = priced.Cart;
        if (cart.ShipToAddressHash == hash && cart.ShipToVerifyStatus is AddressVerificationStatus known
            && known is AddressVerificationStatus.Valid or AddressVerificationStatus.Suggested or AddressVerificationStatus.NotChecked)
            return (known, cart.ShipToAddressOverridden);

        var check = await Application.Features.AddressVerification.CheckoutAddressGate.CheckAsync(_db, _addressVerification, shipTo, ct);
        if (check.Blocking)
            throw check.ToConflict();
        return (check.Status, false);
    }

    /// <summary>Releases the cart's low-stock checkout locks (CK-23): the storefront countdown ran out, or the buyer left.</summary>
    public async Task ReleaseCheckoutLockAsync(CheckoutCartRef cartRef, CancellationToken ct)
    {
        var cart = await LoadCartAsync(cartRef.CartId, cartRef.SessionId, ct);
        await ReleaseCheckoutLocksAsync(cart.Id);
    }

    /// <summary>Loyalty points staged on the cart, clamped to the total (same rule as placement).</summary>
    private static decimal PointsDiscountFor(PricedCheckout priced) =>
        priced.Cart.PointsApplied > 0 ? Math.Min(priced.Cart.PointsDiscountAmount, priced.Total) : 0m;

    /// <summary>CK-01 / CK-02: every checkout step refreshes the session.</summary>
    private async Task TouchCheckoutActivityAsync(Guid cartId, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        await _db.Carts.Where(c => c.Id == cartId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastCheckoutActivityUtc, now), ct);
    }

    /// <summary>
    /// Guest checkout A-43: remember the email a guest typed (and their opt-in) on the cart, so Abandoned Carts can
    /// show who to follow up with. Signed-in carts are skipped: their account already has the email.
    /// </summary>
    private async Task CaptureGuestContactAsync(Guid cartId, string? email, bool marketingOptIn, CancellationToken ct)
    {
        if (_current.UserId is not null || !GuestEmail.IsValid(email))
            return;
        var normalized = Guest.NormalizeEmail(email);
        await _db.Carts.Where(c => c.Id == cartId && c.CustomerId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.ContactEmail, normalized)
                .SetProperty(c => c.MarketingOptIn, marketingOptIn), ct);
    }

    /// <summary>CK-01: refuse a placement when the buyer was inactive on the checkout for longer than the timeout.</summary>
    private void EnsureCheckoutNotExpired(Cart cart, CheckoutSettingsDto settings)
    {
        if (settings.SessionTimeoutSeconds <= 0 || cart.LastCheckoutActivityUtc is not DateTime last)
            return;
        if (_clock.UtcNow - last > TimeSpan.FromSeconds(settings.SessionTimeoutSeconds))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.CheckoutExpired,
                "Your checkout has expired. Please review your cart and check out again.");
    }

    /// <summary>CK-20: acquire or confirm the low-stock locks for the cart's products (sale checkouts only).</summary>
    private Task<DateTime?> AcquireCheckoutLocksAsync(PricedCheckout priced, CancellationToken ct) =>
        _checkoutLocks is null || priced.IsInquiry
            ? Task.FromResult<DateTime?>(null)
            : _checkoutLocks.AcquireAsync(
                priced.Cart.Id,
                priced.Lines.Select(l => new CheckoutLockItem(l.ProductId, l.ProductName)).ToList(),
                ct);

    /// <summary>
    /// The bill-to the buyer confirmed on the checkout page: the explicit <see cref="PlaceCheckoutRequest.BillTo"/>,
    /// else the delivery address ("same as shipping", and older clients) when it is the buyer's own postal address.
    /// Null when there is none — a pickup or FFL-only order sent without one.
    /// </summary>
    private static CheckoutAddress? EffectiveBillTo(PlaceCheckoutRequest req, PricedCheckout priced)
    {
        if (req.BillTo is not null) return req.BillTo;
        var shipsToDealerOnly = priced.Ffl is { HasNonFflItems: false };
        return priced.IsPickup || shipsToDealerOnly || string.IsNullOrWhiteSpace(req.ShipTo?.Line1) ? null : req.ShipTo;
    }

    /// <summary>
    /// Country Settings (PHP <c>allow_billing</c> / <c>allow_shipping</c>): the storefront only offers the allowed
    /// countries, and placement refuses a switched-off one so a crafted request cannot get round it. The ship-to
    /// is judged only when it is the buyer's own address (not pickup, not an FFL-dealer-only shipment).
    /// </summary>
    private async Task EnsureCountriesAllowedAsync(PlaceCheckoutRequest req, PricedCheckout priced, CancellationToken ct)
    {
        var countries = await CountrySettingsStore.LoadAsync(_settings, ct);
        if (countries.BillingDisallowed.Count == 0 && countries.ShippingDisallowed.Count == 0)
            return;

        var shipsToBuyer = !priced.IsPickup && priced.Ffl is not { HasNonFflItems: false };
        if (shipsToBuyer && !CountrySettingsStore.ShippingAllowed(countries, req.ShipTo?.CountryCode))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.CountryNotAllowed,
                "We do not ship to the selected country. Please choose a different shipping address.");
        if (!CountrySettingsStore.BillingAllowed(countries, EffectiveBillTo(req, priced)?.CountryCode))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.CountryNotAllowed,
                "We cannot accept a billing address in the selected country. Please choose a different billing address.");
    }

    /// <summary>
    /// Every order is placed with a complete billing address (the checkout page always shows one). Pickup and
    /// FFL-only orders have no buyer ship-to to fall back on, so they must send it; an FFL cart must bill to the
    /// United States (SH-02 / FFL-13).
    /// </summary>
    private static void EnsureBillingAddress(PlaceCheckoutRequest req, PricedCheckout priced)
    {
        var bill = EffectiveBillTo(req, priced);
        var missing = new List<string>();
        if (bill is null) missing.Add("billing address");
        else
        {
            if (string.IsNullOrWhiteSpace(bill.FirstName)) missing.Add("first name");
            if (string.IsNullOrWhiteSpace(bill.LastName)) missing.Add("last name");
            if (string.IsNullOrWhiteSpace(bill.Line1)) missing.Add("street address");
            if (string.IsNullOrWhiteSpace(bill.City)) missing.Add("city");
            if (string.IsNullOrWhiteSpace(bill.PostalCode)) missing.Add("postal code");
            if (string.IsNullOrWhiteSpace(bill.CountryCode)) missing.Add("country");
        }
        if (missing.Count > 0)
            throw new ValidationException(new[]
            {
                new FluentValidation.Results.ValidationFailure(
                    "BillTo", $"Please complete your billing address ({string.Join(", ", missing)})."),
            });

        if (priced.Ffl is not null && !string.Equals(bill!.CountryCode?.Trim(), "US", StringComparison.OrdinalIgnoreCase))
            throw new ConflictException(
                "Items that require shipping to an authorized FFL dealer can only be billed and shipped to the United States.");
    }

    /// <summary>A checkout address as a new shared <see cref="Address"/> row (null in, null out).</summary>
    private static Address? ToAddressRow(CheckoutAddress? a) => a is null ? null : new Address
    {
        FirstName = a.FirstName,
        LastName = a.LastName,
        Email = a.Email,
        PhoneNumber = a.PhoneNumber,
        Latitude = a.Latitude,
        Longitude = a.Longitude,
        CountryCode = a.CountryCode ?? string.Empty,
        StateProvince = a.Region,
        PostalCode = a.PostalCode ?? string.Empty,
        AddressLine1 = a.Line1 ?? string.Empty,
        AddressLine2 = a.Line2,
        Landmark = a.Landmark,
        City = a.City ?? string.Empty,
    };

    /// <summary>CK-23: release on every successful placement path. Never fails the placement.</summary>
    private Task ReleaseCheckoutLocksAsync(Guid cartId) =>
        _checkoutLocks is null ? Task.CompletedTask : _checkoutLocks.ReleaseAsync(cartId, CancellationToken.None);

    /// <summary>
    /// The buyer-facing reason no store can take the order, from the routing chain. Stock comes first: a store that
    /// delivers to the address but is short of an item means the address is fine, so blaming it would send the buyer
    /// round in circles changing addresses.
    /// </summary>
    /// <summary>PHP parity: 409 OUT_OF_STOCK naming the first item short of stock, when "Use inventory" is on.</summary>
    private async Task EnsureInStockAsync(IReadOnlyList<LineWork> lines, CancellationToken ct)
    {
        var settings = await CheckoutSettingsStore.LoadAsync(_settings, ct);
        if (!settings.UseInventory)
            return;
        var shortItem = await TotalStockCheck.FirstShortItemAsync(_db,
            lines.Where(l => !l.IsGiftCertificate)
                .Select(l => new StockCheckLine(l.ProductId, l.ProductVariantId, l.Quantity, l.ProductName))
                .ToList(), ct,
            await Application.Features.Settings.CatalogSettingsReader.GetBoolAsync(_settings, Application.Features.Settings.CatalogSettingKeys.AllowBackorders, false, ct));
        if (shortItem is not null)
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.OutOfStock, TotalStockCheck.MessagePrefix + shortItem,
                new Dictionary<string, object?> { ["item"] = shortItem });
    }

    public static string UnroutableReason(RoutingResult routing)
    {
        var reasons = routing.RoutingChain.Select(e => e.IneligibleReason ?? string.Empty).ToList();
        if (reasons.Count == 0)
            return "We aren't taking orders right now. Please try again later or contact us.";
        if (reasons.Any(r => r.Contains("stock", StringComparison.OrdinalIgnoreCase)))
            return "Some items in your cart aren't in stock in the quantity you chose. Lower the quantity, remove the item, or contact us.";
        if (reasons.Any(r => r.Contains("capacity", StringComparison.OrdinalIgnoreCase)))
            return "We can't take more orders right now. Please try again later.";
        return "We can't deliver to this address. Try a different address.";
    }

    // ---- Guest checkout (docs/guest-checkout-requirements.md) ------------------------------------------

    /// <summary>
    /// Why this buyer may not check out as a guest (U-05, A-01, A-02, A-04), or null when they may. A signed-in
    /// buyer and an inquiry are never blocked (a lead form that demanded an account would collect nothing). The
    /// store's own guest policy (AC-STR-001.5) is checked in the pricing build and arrives as
    /// <see cref="PricedCheckout.GuestOrderingAllowed"/>.
    /// </summary>
    private async Task<string?> GuestBlockReasonAsync(PricedCheckout priced, GuestCheckoutSettingsDto guest, CancellationToken ct)
    {
        if (_current.UserId is not null || priced.IsInquiry)
            return null;
        if (!guest.Enabled)
            return GuestBlockReasons.Disabled;
        var productIds = priced.Lines.Select(l => l.ProductId).Distinct().ToList();
        if (await _db.Products.AsNoTracking().AnyAsync(p => productIds.Contains(p.Id) && p.AccountRequired, ct))
            return GuestBlockReasons.AccountRequiredItem;
        if (guest.MaxOrderTotal is decimal max && priced.Total > max)
            return GuestBlockReasons.OverLimit;
        if (!priced.GuestOrderingAllowed)
            return GuestBlockReasons.StorePolicy;
        return null;
    }

    /// <summary>
    /// PHP parity: a guest order may not use an email that already belongs to an active account ("An account with
    /// this email address already exists. Please log in."). The buyer signs in, or uses a different email.
    /// Inquiries never reach placement, so a registered email can still send one.
    /// </summary>
    private async Task EnsureGuestEmailHasNoAccountAsync(PlaceCheckoutRequest req, CancellationToken ct)
    {
        if (_current.UserId is not null)
            return;
        var email = Guest.NormalizeEmail(req.ShipTo?.Email);
        if (email.Length == 0)
            return;
        if (await _db.Users.AsNoTracking().AnyAsync(u => u.Email == email && u.IsActive, ct))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.AccountExists,
                "An account with this email address already exists. Please log in to continue, or use a different email address.");
    }

    /// <summary>A-03: drop the payment methods the admin closed to guests. Signed-in buyers keep every method.</summary>
    private IReadOnlyList<PaymentMethodAvailability> FilterForGuest(
        IReadOnlyList<PaymentMethodAvailability> methods, GuestCheckoutSettingsDto guest) =>
        _current.UserId is not null
            ? methods
            : methods.Where(m => GuestCheckoutSettingsStore.AllowsMethod(guest, m.Method)).ToList();

    /// <summary>
    /// Guest checkout §5.2 / U-46: a guest order (no account) gets its guest row, keyed by the normalized email,
    /// refreshed with this order's name and phone; a ticked opt-in (U-14) also subscribes the email. Staged only.
    /// </summary>
    private async Task AttachGuestAsync(Order order, PlaceCheckoutRequest req, DateTime now, CancellationToken ct)
    {
        if (order.CustomerId is not null)
            return;
        // FFL-only and pickup orders carry the buyer's name on the billing address; prefer it when the ship-to has none.
        var bill = req.BillTo;
        var guest = await GuestRecords.UpsertAsync(_db, req.ShipTo.Email,
            Coalesce(req.ShipTo.FirstName, bill?.FirstName), Coalesce(req.ShipTo.LastName, bill?.LastName),
            Coalesce(req.ShipTo.PhoneNumber, bill?.PhoneNumber), req.MarketingOptIn, now, ct);
        if (guest is null)
            return;
        order.Guest = guest;
        if (req.MarketingOptIn)
            await GuestRecords.SubscribeToNewsletterAsync(_db, guest.EmailNormalized, now, ct);

        static string? Coalesce(string? a, string? b) => string.IsNullOrWhiteSpace(a) ? b : a;
    }


    /// <summary>
    /// PY-10 / PY-11 / PY-15: refuse a blocked buyer before any gateway is contacted. The billing name is the
    /// checkout address's name (the storefront collects one address). Each refusal is logged, and the alert
    /// email is best-effort: a failed email never lets the order through.
    /// </summary>
    private async Task EnsureNotBlacklistedAsync(
        PlaceCheckoutRequest req, PricedCheckout priced, CheckoutSettingsDto settings, CancellationToken ct)
    {
        var first = req.ShipTo.FirstName?.Trim().ToLower();
        var last = req.ShipTo.LastName?.Trim().ToLower();
        var email = req.ShipTo.Email?.Trim().ToLower();

        // Narrow in SQL (the default collation is case-insensitive), then apply the exact rule in memory.
        var hasEmail = !string.IsNullOrEmpty(email);
        var hasName = !string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(last);
        if (!hasEmail && !hasName)
            return;
        var candidates = await _db.CustomerBlacklistEntries.AsNoTracking()
            .Where(b => b.Status == CustomerBlacklistStatus.Blocked
                        && ((hasEmail && b.Email == email) || (hasName && b.FirstName == first && b.LastName == last)))
            .ToListAsync(ct);
        var match = CustomerBlacklistMatcher.Match(candidates, req.ShipTo.FirstName, req.ShipTo.LastName, req.ShipTo.Email, settings.BlacklistMatchMode);
        if (match is null)
            return;

        _db.CustomerBlacklistHits.Add(new CustomerBlacklistHit
        {
            BlacklistEntryId = match.Entry.Id,
            CartId = priced.Cart.Id,
            FirstName = Trim(req.ShipTo.FirstName, 100),
            LastName = Trim(req.ShipTo.LastName, 100),
            Email = Trim(req.ShipTo.Email, 256),
            IpAddress = Trim(_current.IpAddress, 64),
            MatchedOn = match.MatchedOn,
            AtUtc = _clock.UtcNow,
        });
        await _db.SaveChangesAsync(ct);

        var store = priced.Store;
        try
        {
            var recipients = (settings.BlacklistAlertEmail is { Length: > 0 } configured
                    ? configured.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    : store is null ? Array.Empty<string>() : ResolveStoreRecipients(store))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var a = req.ShipTo;
            var bill = EffectiveBillTo(req, priced) ?? a;
            static string H(string? v) => System.Net.WebUtility.HtmlEncode(v ?? string.Empty);
            var vars = new Dictionary<string, string>
            {
                ["customerName"] = H($"{a.FirstName} {a.LastName}".Trim()),
                ["customerEmail"] = H(a.Email),
                ["billingAddress"] = H(string.Join(", ", new[] { bill.Line1, bill.Line2, bill.City, $"{bill.Region} {bill.PostalCode}".Trim(), bill.CountryCode }
                    .Where(x => !string.IsNullOrWhiteSpace(x)))),
                ["itemsSummary"] = string.Join("<br>", priced.Lines.Select(l => $"- {System.Net.WebUtility.HtmlEncode(l.ProductName)} (Qty: {l.Quantity})")),
                ["reason"] = string.IsNullOrWhiteSpace(match.Entry.Reason) ? "No reason recorded" : H(match.Entry.Reason),
                ["matchedOn"] = match.MatchedOn,
                ["attemptDate"] = _clock.UtcNow.ToString("MMM d, yyyy h:mm tt 'UTC'", CultureInfo.InvariantCulture),
                ["storeName"] = H(store?.Name),
            };
            foreach (var to in recipients)
                await _templates.SendAsync(BlacklistAlertTemplateKey, to, store?.Name, vars, ct);
        }
        catch (Exception)
        {
            // PY-11: an alert failure never lets a blocked order through.
        }

        var contact = new List<string>();
        if (!string.IsNullOrWhiteSpace(store?.ContactPhone)) contact.Add($"Phone: {store!.ContactPhone}");
        if (!string.IsNullOrWhiteSpace(store?.ContactEmail)) contact.Add($"Email: {store!.ContactEmail}");
        throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.CustomerBlocked,
            "Your account has been blocked from placing orders. To unblock your account, please contact our customer support team"
            + (contact.Count > 0 ? ": " + string.Join(", ", contact) + "." : "."),
            new Dictionary<string, object?> { ["supportPhone"] = store?.ContactPhone, ["supportEmail"] = store?.ContactEmail });
    }

    /// <summary>Email template sent when a blocked buyer tries to order (seeded in DefaultEmailTemplates).</summary>
    public const string BlacklistAlertTemplateKey = "checkout.blacklist-alert";

    /// <summary>How long a placement holds its cart. Longer than any gateway call, short enough that a crashed request frees the cart quickly.</summary>
    private static readonly TimeSpan PlacementLockWindow = TimeSpan.FromMinutes(2);

    private async Task<DateTime> AcquirePlacementLockAsync(Guid cartId, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var until = now.Add(PlacementLockWindow);
        // Atomic test-and-set in the database: of two concurrent requests exactly one updates the row.
        var acquired = await _db.Carts
            .Where(c => c.Id == cartId && (c.PlacementLockUntilUtc == null || c.PlacementLockUntilUtc < now))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.PlacementLockUntilUtc, until), ct);
        if (acquired == 0)
            throw new ConflictException(
                "Your order is already being placed. Please wait a moment and check your email or order history before trying again.");
        return until;
    }

    private async Task ReleasePlacementLockAsync(Guid cartId, DateTime until)
    {
        try
        {
            // Only our own lock: if it expired and another request took the cart, leave that one alone.
            await _db.Carts
                .Where(c => c.Id == cartId && c.PlacementLockUntilUtc == until)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.PlacementLockUntilUtc, (DateTime?)null), CancellationToken.None);
        }
        catch (Exception)
        {
            // Never mask the placement's own outcome; the lock expires on its own.
        }
    }

    /// <summary>
    /// OP-11 / OP-21 / OP-41: shipping is re-priced at placement, so a method or fee changed by an admin, a
    /// carrier rate that moved, or a cart edited in another tab can make the total differ from the one the
    /// buyer accepted. Refuse instead of charging a different amount. The buyer re-quotes and places again.
    /// </summary>
    private static void EnsureShownPricesHold(PlaceCheckoutRequest req, PricedCheckout priced)
    {
        if (req.ExpectedShippingTotal is decimal shownShipping
            && decimal.Round(shownShipping, 2) != decimal.Round(priced.ShippingTotal, 2))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.TotalChanged,
                $"The shipping price for this order changed from {ShippingRulesEngine.Money(shownShipping)} to " +
                $"{ShippingRulesEngine.Money(priced.ShippingTotal)}. Please review your order and place it again.");

        if (req.ExpectedTotal is decimal shownTotal
            && decimal.Round(shownTotal, 2) != decimal.Round(priced.Total, 2))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.TotalChanged,
                $"Your order total changed from {ShippingRulesEngine.Money(shownTotal)} to " +
                $"{ShippingRulesEngine.Money(priced.Total)}. Please review your order and place it again.");
    }

    private async Task<CheckoutResult> PlaceCoreAsync(PlaceCheckoutRequest req, PricedCheckout priced, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var storeId = priced.Routing.AssignedStoreId!.Value; // non-null: placement short-circuits when unrouted.

        // Loyalty points staged on the cart reduce the payable total (WO-27). Clamp the discount so it can
        // never exceed the priced total; the balance itself is debited once, in FinalizePlacedOrderAsync.
        var pointsRedeemed = priced.Cart.PointsApplied > 0 ? priced.Cart.PointsApplied : 0;
        var pointsDiscount = pointsRedeemed > 0 ? Math.Min(priced.Cart.PointsDiscountAmount, priced.Total) : 0m;
        var netTotal = priced.Total - pointsDiscount;

        // Gift certificate (re-validated now): it pays min(balance, total) first; the gateway collects the rest.
        var (giftCertificate, giftCertificateApplied) = await ResolveGiftCertificateAsync(priced.Cart, priced.Lines, netTotal, ct);
        var remaining = netTotal - giftCertificateApplied;
        if (req.PayWithGiftCertificate && (giftCertificate is null || remaining > 0m))
            throw new ConflictException("The gift certificate does not cover this order. Please choose a payment method for the remaining amount.");
        // PY-42: "no payment required" only while the total is still 0.00 now, at placement.
        if (req.PaymentMethod == PaymentMethodType.NoPaymentRequired && remaining > 0m)
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.TotalChanged,
                $"Your order total is now {ShippingRulesEngine.Money(remaining)}. Please review your order and choose a payment method.");
        if (remaining <= 0m)
        {
            // Gift certificate covers it, or nothing is owed (PY-40): same placement path, no gateway call.
            var certificate = giftCertificateApplied > 0m ? giftCertificate : null;
            return await PlaceWithoutGatewayAsync(req, priced, certificate, giftCertificateApplied, pointsRedeemed, pointsDiscount, ct);
        }

        // Enforce the store's payment-method availability (e.g. COD switched off, or a deactivated gateway)
        // server-side — the storefront only ever offers these, but never trust the client. A cart that buys
        // gift certificates is further limited to the methods allowed for that, and a guest to the methods
        // the admin opened to guests (A-03).
        var guestSettings = await GuestCheckoutSettingsStore.LoadAsync(_settings, ct);
        var availableMethods = priced.Store is null
            ? (IReadOnlyList<PaymentMethodAvailability>)Array.Empty<PaymentMethodAvailability>()
            : (await ApplyMethodRulesAsync(
                FilterForGuest(await FilterForGiftCertificatePurchaseAsync(await AvailablePaymentMethodsAsync(priced.Store, ct), priced.Lines, ct), guestSettings),
                netTotal, ct)).Methods;
        if (priced.Store is not null && !availableMethods.Any(m => m.Method == req.PaymentMethod))
            throw CheckoutErrorCodes.Conflict(CheckoutErrorCodes.PaymentMethodNotAllowed,
                "The selected payment method is not available for this order.");

        var poNumber = req.PaymentMethod == PaymentMethodType.PurchaseOrder ? req.PoNumber?.Trim() : null;
        if (req.PaymentMethod == PaymentMethodType.PurchaseOrder && (string.IsNullOrEmpty(poNumber) || poNumber.Length > 50))
            throw new ConflictException("Please enter your PO number (up to 50 characters).");

        // Payment transaction fee: the chosen gateway's configured fee (% of what it collects) is added as an
        // additional charge the buyer pays (WO-fee). Resolved authoritatively here from the active credential —
        // never from the client — and 0 when the method has no fee. Applied to the amount the gateway charges,
        // i.e. after the gift certificate's share.
        var feePercent = availableMethods.FirstOrDefault(m => m.Method == req.PaymentMethod)?.FeePercent ?? 0m;
        var paymentFee = decimal.Round(remaining * feePercent / 100m, 2, MidpointRounding.AwayFromZero);
        var grandTotal = netTotal + paymentFee;
        var gatewayAmount = remaining + paymentFee;

        // Resolve the customer only when the caller is an authenticated customer; guests place a null-customer order.
        Guid? customerId = null;
        if (_current.UserId is Guid userId)
        {
            customerId = await _db.Customers
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefaultAsync(ct);
        }

        // 8a. Create the order + its shared delivery Address + line snapshots + the initial status marker.
        var groupSnapshot = await CustomerGroupSnapshotAsync(ct);
        var order = new Order
        {
            // Order Settings (PHP parity): prefix + zero-padded running number.
            OrderNumber = await OrderSettingsStore.NextOrderNumberAsync(_db, _settings, ct),
            AttributeValues = _placementAttributeValues,
            Status = OrderStatus.Pending,
            CustomerId = customerId,
            ShippingAddress = new Address
            {
                FirstName = req.ShipTo.FirstName,
                LastName = req.ShipTo.LastName,
                Email = Guest.NormalizeEmail(req.ShipTo.Email),
                PhoneNumber = req.ShipTo.PhoneNumber,
                Latitude = req.ShipTo.Latitude,
                Longitude = req.ShipTo.Longitude,
                CountryCode = req.ShipTo.CountryCode ?? string.Empty,
                StateProvince = req.ShipTo.Region,
                PostalCode = req.ShipTo.PostalCode ?? string.Empty,
                AddressLine1 = req.ShipTo.Line1 ?? string.Empty,
                AddressLine2 = req.ShipTo.Line2,
                Landmark = req.ShipTo.Landmark,
                City = req.ShipTo.City ?? string.Empty,
            },
            BillingAddress = ToAddressRow(EffectiveBillTo(req, priced)),
            AssignedStoreId = storeId,
            IsPickup = priced.IsPickup,
            PlacedOnUtc = now,
            RoutedOnUtc = now,
            CurrencyCode = priced.Cart.CurrencyCode,
            Subtotal = priced.Subtotal,
            DiscountTotal = priced.DiscountTotal + pointsDiscount,
            ShippingTotal = priced.ShippingTotal,
            TaxTotal = priced.TaxTotal,
            PaymentFeePercent = feePercent,
            PaymentFeeTotal = paymentFee,
            TotalAmount = grandTotal,
            PointsRedeemed = pointsRedeemed,
            PointsDiscountAmount = pointsDiscount,
            // Immutable jurisdiction-level tax breakdown, stored verbatim and never recalculated.
            TaxBreakdownJson = JsonSerializer.Serialize(priced.Tax),
            TaxFlaggedForReview = priced.Tax.FallbackApplied,
            // Provider calculation reference (e.g. Stripe Tax calculation id) for post-completion reporting (WO-37).
            TaxProviderCalculationRef = priced.Tax.ProviderReference,
            AppliedCouponCode = priced.CouponValid ? priced.CouponCode : null,
            ReferralLinkId = priced.Cart.ReferralLinkId,
            FollowupRuleId = priced.Cart.FollowupRuleId,
            CustomerGroupId = groupSnapshot.Id,
            CustomerGroupName = groupSnapshot.Name,
            ShippingMethodId = priced.SelectedShipping?.MethodId,
            ShippingMethodName = priced.SelectedShipping?.Name,
            ShippingCarrier = priced.SelectedShipping?.Carrier,
            ShippingWasRecommended = priced.SelectedShipping?.IsRecommended ?? false,
            // Recorded now; the certificate is only debited once the remaining payment succeeds.
            GiftCertificateId = giftCertificate?.Id,
            GiftCertificateCode = giftCertificate?.Code,
            GiftCertificateAppliedAmount = giftCertificateApplied,
        };

        // Lines and the frozen shipping rows go in the same SaveChanges, so an order never exists without them.
        await AddLinesAndShippingsAsync(order, priced, ct);

        order.StatusHistory.Add(new OrderStatusHistory
        {
            FromStatus = OrderStatus.Pending,
            ToStatus = OrderStatus.Pending,
            ChangedById = _current.UserId,
            ChangedOnUtc = now,
            Note = "Order created via checkout.",
        });

        await AttachGuestAsync(order, req, now, ct);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        // 8b. Create a payment record and authorize it through the gateway router (applies the gateway's capture mode).
        // The instrument is only meaningful for a gateway that charges more than one on the same credential
        // (Authorize.Net: card vs. ACH/eCheck); it stays null for every other method. It is both stored on the
        // record (so a later capture/refund knows) and passed to the adapter via the request metadata.
        var instrument = ResolvePaymentInstrument(req.PaymentMethod, req.PaymentInstrument);
        var payment = new PaymentRecord
        {
            OrderId = order.Id,
            Method = req.PaymentMethod,
            GatewayName = req.PaymentMethod.ToString(),
            PaymentInstrument = instrument,
            PoNumber = poNumber,
            // With a gift certificate the gateway collects only the remainder (+ its fee); it stays the master payment.
            Amount = gatewayAmount,
            CurrencyCode = order.CurrencyCode,
            Status = PaymentStatus.Pending,
            IsMaster = true,
        };
        _db.PaymentRecords.Add(payment);

        var payResult = await _payments.AuthorizeAsync(
            new PaymentRequest(order.Id, req.PaymentMethod, gatewayAmount, order.CurrencyCode, req.PaymentToken,
                OrderNumber: order.OrderNumber, Metadata: InstrumentMetadata(instrument),
                Customer: BuildPaymentCustomer(req.ShipTo, EffectiveBillTo(req, priced), customerId) with { PoNumber = poNumber }),
            ct);

        payment.Status = payResult.Status;
        payment.AuthorizationId = payResult.AuthorizationId;
        payment.TransactionId = payResult.TransactionId;
        payment.GatewayReference = payResult.GatewayReference;
        payment.ErrorMessage = payResult.ErrorMessage;
        payment.AuthorizedAmount = gatewayAmount;
        // AN-18: auth code, AVS / CVV results, network id, card brand + last four, raw codes (decline included).
        PaymentLedger.ApplyDetails(payment, payResult);
        if (payResult.RedirectUrl is null && payResult.ClientAction is null)
            PaymentLedger.Record(_db, payment,
                payResult.Status == PaymentStatus.Authorized ? PaymentTransactionType.Authorization : PaymentTransactionType.Sale,
                gatewayAmount, payResult, now);
        if (payResult.Status == PaymentStatus.Captured)
        {
            payment.AuthorizedOnUtc = now;
            payment.CapturedOnUtc = now;
        }
        else if (payResult.Status is PaymentStatus.Authorized or PaymentStatus.HeldForReview)
        {
            payment.AuthorizedOnUtc = now;
            // AN-23: an Authorize.Net authorization lapses after 30 days; the admin page warns from day 25.
            if (payResult.Status == PaymentStatus.Authorized && req.PaymentMethod == PaymentMethodType.AuthorizeNet)
                payment.AuthorizationExpiresUtc = now.AddDays(SyncPaymentStatusCommandHandler.AuthorizeNetAuthHoldDays);
        }

        // Mirror the payment state onto the order for at-a-glance status.
        order.PaymentStatus = payResult.Status;

        if (payResult.Status == PaymentStatus.HeldForReview)
        {
            // AN-16: held by the gateway's fraud filters. The order is placed (the buyer is told it is being
            // reviewed) but parked in Payment Review until the hold is approved or declined.
            order.Status = OrderStatus.PaymentReview;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                FromStatus = OrderStatus.Pending,
                ToStatus = OrderStatus.PaymentReview,
                ChangedOnUtc = now,
                Note = "Payment held for review by the gateway's fraud filters. Approve or decline it in the gateway, then check the gateway status on this order.",
            });
        }
        // §4 / PHP parity "Default order status": the methods that finish on the page. The others get it once confirmed.
        else if (payResult.Success && (req.PaymentMethod is PaymentMethodType.AuthorizeNet or PaymentMethodType.Square || PaymentMethodCredentials.Methods.Contains(req.PaymentMethod))
                 && PlacementDefaultStatus(req.PaymentMethod == PaymentMethodType.AuthorizeNet ? await AuthorizeNetDefaultOrderStatusAsync(ct) : await MethodDefaultOrderStatusAsync(req.PaymentMethod, ct)) is { } defaultStatus)
        {
            // §4 "Default order status": the method row may place approved orders straight into another status.
            ApplyDefaultOrderStatus(order, defaultStatus, now);
            order.StatusHistory.Add(new OrderStatusHistory
            {
                FromStatus = OrderStatus.Pending,
                ToStatus = defaultStatus,
                ChangedOnUtc = now,
                Note = "Default order status for the payment method.",
            });
        }
        await _db.SaveChangesAsync(ct);

        // Redirect gateway (Stripe Checkout): the order is created but stays pending while the buyer pays
        // off-site. Remember the source cart so /api/checkout/confirm can consume it once payment succeeds,
        // and hand back the URL for the storefront to redirect to. Nothing is finalized yet.
        if (payResult.RedirectUrl is not null)
        {
            order.SourceCartId = priced.Cart.Id;
            await _db.SaveChangesAsync(ct);
            return OrderResult(order, success: false, error: null, redirectUrl: payResult.RedirectUrl);
        }

        // Client-completed gateway (Razorpay Checkout): the provider order is created, but the buyer must pay
        // in the on-site widget, after which /confirm-client-payment verifies + captures. As with the redirect
        // flow, remember the source cart so it is consumed only on a successful confirmation; nothing is
        // finalized yet, and the order stays Pending/unpaid until the widget's tokens are verified.
        if (payResult.ClientAction is not null)
        {
            order.SourceCartId = priced.Cart.Id;
            await _db.SaveChangesAsync(ct);
            var pending = OrderResult(order, success: false, error: null, redirectUrl: null);
            pending.ClientPayment = BuildClientPayment(
                payResult, order, gatewayAmount,
                req.ShipTo.FirstName, req.ShipTo.LastName, req.ShipTo.Email, req.ShipTo.PhoneNumber);
            return pending;
        }

        // Payment failed: leave the order Pending/unpaid so the buyer can retry, and do NOT mark the
        // cart checked out or fire any confirmation side effects (AC-PAY-001.3).
        if (!payResult.Success)
        {
            return new CheckoutResult
            {
                OrderId = order.Id,
                OrderNumber = order.OrderNumber,
                Status = order.Status.ToString(),
                Total = grandTotal,
                PaymentStatus = payResult.Status.ToString(),
                Success = false,
                Error = payResult.ErrorMessage
                        ?? "Payment could not be processed. Please try again or choose another payment method.",
            };
        }

        // 8c. Payment succeeded (synchronous gateway): debit the gift certificate (if any), consume the cart and
        // finalize the order. If the certificate lost a race since it was validated, the charge is reversed.
        if (await RedeemGiftCertificateOrReverseAsync(order, payment, ct) is CheckoutResult reversed)
            return reversed;

        priced.Cart.IsCheckedOut = true;
        await _db.SaveChangesAsync(ct);
        await FinalizePlacedOrderAsync(order, ct);
        await ReleaseCheckoutLocksAsync(priced.Cart.Id);

        return OrderResult(order, success: true, error: null, redirectUrl: null, transactionId: payment.TransactionId);
    }

    /// <summary>
    /// The buyer as the gateway sees it (AN-14/15): bill-to = the billing address confirmed at checkout (else the
    /// checkout address), ship-to = the checkout address, the customer id for signed-in buyers, and the buyer's IP.
    /// An FFL shipment's dealer address lives on its shipping row, not here.
    /// </summary>
    private PaymentCustomer BuildPaymentCustomer(CheckoutAddress a, CheckoutAddress? billTo, Guid? customerId)
    {
        static PaymentAddress ToPayment(CheckoutAddress x) => new(x.FirstName, x.LastName, null, x.Line1, x.Line2,
            x.City, x.Region, x.PostalCode, x.CountryCode, x.PhoneNumber);
        var shipTo = ToPayment(a);
        return new PaymentCustomer(customerId, a.Email, billTo is null ? shipTo : ToPayment(billTo), shipTo, _current.IpAddress);
    }

    /// <summary>
    /// PHP parity, the Stripe and PayPal method settings: each offered only within its minimum / maximum amount due and to its allowed
    /// customer groups (empty = everyone, guests included), and placed among the methods by its sort order (lower
    /// first; the other methods count as 0 and keep their order).
    /// </summary>
    private async Task<IReadOnlyList<PaymentMethodAvailability>> ApplyStripeRulesAsync(
        IReadOnlyList<PaymentMethodAvailability> methods, decimal amountDue, CancellationToken ct)
    {
        // PHP parity: the Stripe and PayPal method rows each carry min / max amount, allowed groups and a sort order.
        var rules = new List<(PaymentMethodType Method, decimal? Min, decimal? Max, string? Groups, int Sort)>();
        if (methods.Any(m => m.Method == PaymentMethodType.Stripe)
            && await _db.StripeCredentials.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc)
                .Select(c => new { c.MinOrderAmount, c.MaxOrderAmount, c.AllowedCustomerGroupIds, c.SortOrder })
                .FirstOrDefaultAsync(ct) is { } stripe)
            rules.Add((PaymentMethodType.Stripe, stripe.MinOrderAmount, stripe.MaxOrderAmount, stripe.AllowedCustomerGroupIds, stripe.SortOrder));
        if (methods.Any(m => m.Method == PaymentMethodType.PayPal)
            && await _db.PayPalCredentials.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc)
                .Select(c => new { c.MinOrderAmount, c.MaxOrderAmount, c.AllowedCustomerGroupIds, c.SortOrder })
                .FirstOrDefaultAsync(ct) is { } paypal)
            rules.Add((PaymentMethodType.PayPal, paypal.MinOrderAmount, paypal.MaxOrderAmount, paypal.AllowedCustomerGroupIds, paypal.SortOrder));
        if (methods.Any(m => m.Method == PaymentMethodType.Square)
            && await _db.SquareCredentials.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc)
                .Select(c => new { c.MinOrderAmount, c.MaxOrderAmount, c.AllowedCustomerGroupIds, c.SortOrder })
                .FirstOrDefaultAsync(ct) is { } square)
            rules.Add((PaymentMethodType.Square, square.MinOrderAmount, square.MaxOrderAmount, square.AllowedCustomerGroupIds, square.SortOrder));
        // Authorize.Net's min / max / groups are applied by its own rules; only its sort order is added here.
        if (methods.Any(m => m.Method == PaymentMethodType.AuthorizeNet)
            && await _db.AuthorizeNetCredentials.AsNoTracking().Where(c => c.Active).OrderByDescending(c => c.UpdatedOnUtc)
                .Select(c => (int?)c.SortOrder).FirstOrDefaultAsync(ct) is int authorizeNetSort)
            rules.Add((PaymentMethodType.AuthorizeNet, null, null, null, authorizeNetSort));
        foreach (var m in methods.Where(m => PaymentMethodCredentials.Methods.Contains(m.Method)))
            if (await PaymentMethodCredentials.ActiveAsync(_db, m.Method, ct) is { } row)
                rules.Add((m.Method, row.MinOrderAmount, row.MaxOrderAmount, row.AllowedCustomerGroupIds, row.SortOrder));
        if (rules.Count == 0)
            return methods;

        Guid? currentGroup = null;
        var groupLoaded = false;
        var hidden = new HashSet<PaymentMethodType>();
        foreach (var r in rules)
        {
            var allowed = (r.Min is not decimal min || amountDue >= min) && (r.Max is not decimal max || amountDue <= max);
            if (allowed && !string.IsNullOrWhiteSpace(r.Groups))
            {
                if (!groupLoaded)
                {
                    currentGroup = await _customerGroups.GetCurrentGroupIdAsync(ct);
                    groupLoaded = true;
                }
                var groups = r.Groups.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                allowed = currentGroup is Guid g && groups.Any(x => Guid.TryParse(x, out var id) && id == g);
            }
            if (!allowed)
                hidden.Add(r.Method);
        }

        // Stable sort: methods without a sort order count as 0 and keep their order.
        var sort = rules.ToDictionary(r => r.Method, r => r.Sort);
        return methods
            .Where(m => !hidden.Contains(m.Method))
            .OrderBy(m => sort.TryGetValue(m.Method, out var s) ? s : 0)
            .ToList();
    }

    /// <summary>
    /// The statuses a payment method's "Default Order Status" may place an approved order in, or null to leave
    /// it Pending. Anything else stored is ignored.
    /// </summary>
    private static OrderStatus? PlacementDefaultStatus(OrderStatus? status) => status switch
    {
        OrderStatus.Processing or OrderStatus.Backorder or OrderStatus.Shipped or OrderStatus.Cancelled => status,
        _ => null,
    };

    /// <summary>
    /// Sets the method's default status as PHP did, as a label: Shipped stamps the shipped date, and Cancelled
    /// does NOT refund the payment or restock — the admin refunds the order when that is wanted.
    /// </summary>
    private static void ApplyDefaultOrderStatus(Order order, OrderStatus status, DateTime now)
    {
        order.Status = status;
        if (status == OrderStatus.Shipped)
            order.ShippedOnUtc ??= now;
    }

    /// <summary>The Stripe or PayPal row's "default order status" for approved payments (null = Pending).</summary>
    private async Task<OrderStatus?> MethodDefaultOrderStatusAsync(PaymentMethodType method, CancellationToken ct)
    {
        var raw = method switch
        {
            PaymentMethodType.Stripe => await _db.StripeCredentials.AsNoTracking().Where(c => c.Active)
                .OrderByDescending(c => c.UpdatedOnUtc).Select(c => c.DefaultOrderStatus).FirstOrDefaultAsync(ct),
            PaymentMethodType.PayPal => await _db.PayPalCredentials.AsNoTracking().Where(c => c.Active)
                .OrderByDescending(c => c.UpdatedOnUtc).Select(c => c.DefaultOrderStatus).FirstOrDefaultAsync(ct),
            PaymentMethodType.Square => await _db.SquareCredentials.AsNoTracking().Where(c => c.Active)
                .OrderByDescending(c => c.UpdatedOnUtc).Select(c => c.DefaultOrderStatus).FirstOrDefaultAsync(ct),
            _ => (await PaymentMethodCredentials.ActiveAsync(_db, method, ct))?.DefaultOrderStatus,
        };
        return Enum.TryParse<OrderStatus>(raw, ignoreCase: true, out var s) ? s : null;
    }

    /// <summary>The Authorize.Net row's "default order status" for approved payments (null = Pending).</summary>
    private async Task<OrderStatus?> AuthorizeNetDefaultOrderStatusAsync(CancellationToken ct)
    {
        var raw = await _db.AuthorizeNetCredentials.AsNoTracking()
            .Where(c => c.Active)
            .OrderByDescending(c => c.UpdatedOnUtc)
            .Select(c => c.DefaultOrderStatus)
            .FirstOrDefaultAsync(ct);
        return Enum.TryParse<OrderStatus>(raw, ignoreCase: true, out var s) ? s : null;
    }

    /// <summary>
    /// AN-10: the Authorize.Net method row's own rules: minimum / maximum amount due and allowed customer groups.
    /// Its display name (e.g. "Credit Card") replaces the gateway name the storefront would otherwise show.
    /// </summary>
    private async Task<(IReadOnlyList<PaymentMethodAvailability> Methods, string? AuthorizeNetDisplayName)> ApplyMethodRulesAsync(
        IReadOnlyList<PaymentMethodAvailability> methods, decimal amountDue, CancellationToken ct)
    {
        methods = await ApplyStripeRulesAsync(methods, amountDue, ct);
        if (!methods.Any(m => m.Method == PaymentMethodType.AuthorizeNet))
            return (methods, null);

        var row = await _db.AuthorizeNetCredentials.AsNoTracking()
            .Where(c => c.Active)
            .OrderByDescending(c => c.UpdatedOnUtc)
            .Select(c => new { c.MinOrderAmount, c.MaxOrderAmount, c.AllowedCustomerGroupIds, c.DisplayName })
            .FirstOrDefaultAsync(ct);
        if (row is null)
            return (methods, null);

        var allowed = (row.MinOrderAmount is not decimal min || amountDue >= min)
                      && (row.MaxOrderAmount is not decimal max || amountDue <= max);
        if (allowed && !string.IsNullOrWhiteSpace(row.AllowedCustomerGroupIds))
        {
            var groups = row.AllowedCustomerGroupIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var current = await _customerGroups.GetCurrentGroupIdAsync(ct);
            allowed = current is Guid g && groups.Any(x => Guid.TryParse(x, out var id) && id == g);
        }

        var name = string.IsNullOrWhiteSpace(row.DisplayName) ? null : row.DisplayName.Trim();
        return allowed
            ? (methods, name)
            : (methods.Where(m => m.Method != PaymentMethodType.AuthorizeNet).ToList(), name);
    }

    /// <summary>The buyer's effective customer group (own, else default) and its name, stored on the order.</summary>
    private async Task<(Guid? Id, string? Name)> CustomerGroupSnapshotAsync(CancellationToken ct)
    {
        var id = await _customerGroups.GetCurrentGroupIdAsync(ct);
        if (id is not Guid gid) return (null, null);
        var name = await _db.CustomerGroups.AsNoTracking().Where(g => g.Id == gid).Select(g => g.Name).FirstOrDefaultAsync(ct);
        return (gid, name);
    }

    private static OrderLineItem ToOrderLine(LineWork line) => new()
    {
        ProductId = line.ProductId,
        ProductVariantId = line.ProductVariantId,
        ProductName = line.ProductName,
        Sku = line.Sku,
        Quantity = line.Quantity,
        UnitPrice = line.UnitPrice,
        OriginalUnitPrice = line.OriginalUnitPrice,
        DiscountAmount = line.DiscountAmount,
        LineTotal = line.LineTotal,
        CustomAttributesJson = line.CustomAttributesJson,
        // Gift certificate purchase details travel to the order line; issuing copies them onto each certificate.
        GcSenderName = line.Source?.GcSenderName,
        GcSenderEmail = line.Source?.GcSenderEmail,
        GcRecipientName = line.Source?.GcRecipientName,
        GcRecipientEmail = line.Source?.GcRecipientEmail,
        GcMessage = line.Source?.GcMessage,
    };

    /// <summary>
    /// After the gateway took the remaining amount: debit the order's gift certificate atomically. Null on
    /// success (or when there is no certificate). If the certificate can no longer cover its share — another
    /// order spent it meanwhile — the gateway payment is reversed (refunded/voided), the order cancelled and a
    /// "no longer valid" failure returned, so the buyer never pays without the certificate share being covered.
    /// </summary>
    private async Task<CheckoutResult?> RedeemGiftCertificateOrReverseAsync(Order order, PaymentRecord gatewayPayment, CancellationToken ct)
    {
        if (order.GiftCertificateId is null || order.GiftCertificateAppliedAmount <= 0m || _giftCertificates is null)
            return null;

        try
        {
            await _giftCertificates.RedeemForOrderAsync(order, coversFullAmount: false, ct);
            return null;
        }
        catch (GiftCertificateUnavailableException)
        {
            if (gatewayPayment.Status is PaymentStatus.Captured or PaymentStatus.Authorized or PaymentStatus.HeldForReview)
            {
                var reversal = await _payments.RefundAsync(gatewayPayment, gatewayPayment.Amount, ct);
                gatewayPayment.Status = reversal.Success ? PaymentStatus.Refunded : gatewayPayment.Status;
                gatewayPayment.RefundedAmount = reversal.Success ? gatewayPayment.Amount : gatewayPayment.RefundedAmount;
                gatewayPayment.ErrorMessage = reversal.Success ? "Reversed: gift certificate no longer valid." : reversal.ErrorMessage;
            }

            var from = order.Status;
            order.Status = OrderStatus.Cancelled;
            order.PaymentStatus = gatewayPayment.Status;
            order.StatusHistory.Add(new OrderStatusHistory
            {
                FromStatus = from,
                ToStatus = OrderStatus.Cancelled,
                ChangedOnUtc = _clock.UtcNow,
                Note = "Cancelled: the gift certificate was no longer valid when the order was placed; the payment was reversed.",
            });

            var cart = order.SourceCartId is Guid cartId
                ? await _db.Carts.FirstOrDefaultAsync(c => c.Id == cartId, ct)
                : await _db.Carts.FirstOrDefaultAsync(c => c.GiftCertificateId == order.GiftCertificateId && !c.IsCheckedOut, ct);
            if (cart is not null) cart.GiftCertificateId = null;
            await _db.SaveChangesAsync(ct);

            var failed = OrderResult(order, success: false, error: GiftCertificateRules.NoLongerValidMessage, redirectUrl: null);
            return failed;
        }
    }

    /// <summary>
    /// Nothing is left for a gateway to collect (PY-40), placed through the same pre-payment checks as a card
    /// order (PY-41). Either the certificate covers the whole order ("Pay with Gift Certificate": the order,
    /// its gift-certificate payment, the atomic balance debit and the ledger entry are written in one DB
    /// transaction; if the debit fails everything rolls back and the buyer gets "no longer valid"), or the
    /// total is 0.00 (<paramref name="certificate"/> null: a "No payment required" 0.00 payment record).
    /// </summary>
    private async Task<CheckoutResult> PlaceWithoutGatewayAsync(
        PlaceCheckoutRequest req, PricedCheckout priced, GiftCertificate? certificate, decimal applied,
        int pointsRedeemed, decimal pointsDiscount, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        Guid? customerId = null;
        if (_current.UserId is Guid userId)
            customerId = await _db.Customers.AsNoTracking().Where(c => c.UserId == userId).Select(c => (Guid?)c.Id).FirstOrDefaultAsync(ct);

        var groupSnapshot = await CustomerGroupSnapshotAsync(ct);
        var order = new Order
        {
            // Order Settings (PHP parity): prefix + zero-padded running number.
            OrderNumber = await OrderSettingsStore.NextOrderNumberAsync(_db, _settings, ct),
            AttributeValues = _placementAttributeValues,
            Status = OrderStatus.Processing,
            PaymentStatus = PaymentStatus.Captured,
            CustomerId = customerId,
            ShippingAddress = new Address
            {
                FirstName = req.ShipTo.FirstName,
                LastName = req.ShipTo.LastName,
                Email = Guest.NormalizeEmail(req.ShipTo.Email),
                PhoneNumber = req.ShipTo.PhoneNumber,
                Latitude = req.ShipTo.Latitude,
                Longitude = req.ShipTo.Longitude,
                CountryCode = req.ShipTo.CountryCode ?? string.Empty,
                StateProvince = req.ShipTo.Region,
                PostalCode = req.ShipTo.PostalCode ?? string.Empty,
                AddressLine1 = req.ShipTo.Line1 ?? string.Empty,
                AddressLine2 = req.ShipTo.Line2,
                Landmark = req.ShipTo.Landmark,
                City = req.ShipTo.City ?? string.Empty,
            },
            BillingAddress = ToAddressRow(EffectiveBillTo(req, priced)),
            AssignedStoreId = priced.Routing.AssignedStoreId,
            IsPickup = priced.IsPickup,
            PlacedOnUtc = now,
            RoutedOnUtc = now,
            CurrencyCode = priced.Cart.CurrencyCode,
            Subtotal = priced.Subtotal,
            DiscountTotal = priced.DiscountTotal + pointsDiscount,
            ShippingTotal = priced.ShippingTotal,
            TaxTotal = priced.TaxTotal,
            TotalAmount = applied,
            PointsRedeemed = pointsRedeemed,
            PointsDiscountAmount = pointsDiscount,
            TaxBreakdownJson = JsonSerializer.Serialize(priced.Tax),
            TaxFlaggedForReview = priced.Tax.FallbackApplied,
            TaxProviderCalculationRef = priced.Tax.ProviderReference,
            AppliedCouponCode = priced.CouponValid ? priced.CouponCode : null,
            ReferralLinkId = priced.Cart.ReferralLinkId,
            FollowupRuleId = priced.Cart.FollowupRuleId,
            CustomerGroupId = groupSnapshot.Id,
            CustomerGroupName = groupSnapshot.Name,
            ShippingMethodId = priced.SelectedShipping?.MethodId,
            ShippingMethodName = priced.SelectedShipping?.Name,
            ShippingCarrier = priced.SelectedShipping?.Carrier,
            ShippingWasRecommended = priced.SelectedShipping?.IsRecommended ?? false,
            GiftCertificateId = certificate?.Id,
            GiftCertificateCode = certificate?.Code,
            GiftCertificateAppliedAmount = certificate is null ? 0m : applied,
        };
        await AddLinesAndShippingsAsync(order, priced, ct);
        order.StatusHistory.Add(new OrderStatusHistory
        {
            FromStatus = OrderStatus.Pending,
            ToStatus = OrderStatus.Processing,
            ChangedById = _current.UserId,
            ChangedOnUtc = now,
            Note = certificate is null
                ? "Order created via checkout. The total is 0.00, so no payment was required."
                : "Order created via checkout and paid in full with a gift certificate.",
        });
        if (certificate is null)
        {
            // PY-22: every placement has a master payment record, even a 0.00 one, for reporting.
            order.Payments.Add(new PaymentRecord
            {
                Method = PaymentMethodType.NoPaymentRequired,
                GatewayName = "No payment required",
                Amount = 0m,
                CurrencyCode = priced.Cart.CurrencyCode,
                Status = PaymentStatus.Captured,
                IsMaster = true,
                AuthorizedOnUtc = now,
                CapturedOnUtc = now,
            });
        }

        await AttachGuestAsync(order, req, now, ct);
        var ownsTransaction = _db.Database.CurrentTransaction is null;
        var tx = ownsTransaction ? await _db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            _db.Orders.Add(order);
            priced.Cart.IsCheckedOut = true;
            await _db.SaveChangesAsync(ct);
            if (certificate is not null)
                await _giftCertificates!.RedeemForOrderAsync(order, coversFullAmount: true, ct);
            if (tx is not null) await tx.CommitAsync(ct);
        }
        catch (GiftCertificateUnavailableException)
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            if (_db is DbContext context)
            {
                context.Entry(order).State = EntityState.Detached;
                foreach (var l in order.Lines) context.Entry(l).State = EntityState.Detached;
                foreach (var h in order.StatusHistory) context.Entry(h).State = EntityState.Detached;
                foreach (var s in order.Shippings) context.Entry(s).State = EntityState.Detached;
                if (order.ShippingAddress is not null) context.Entry(order.ShippingAddress).State = EntityState.Detached;
                if (order.BillingAddress is not null) context.Entry(order.BillingAddress).State = EntityState.Detached;
            }

            var cart = await _db.Carts.FirstOrDefaultAsync(c => c.Id == priced.Cart.Id, ct);
            if (cart is not null)
            {
                cart.IsCheckedOut = false;
                cart.GiftCertificateId = null;
                await _db.SaveChangesAsync(ct);
            }

            throw;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }

        await FinalizePlacedOrderAsync(order, ct);
        await ReleaseCheckoutLocksAsync(priced.Cart.Id);
        return OrderResult(order, success: true, error: null, redirectUrl: null, transactionId: certificate?.Code);
    }

    public async Task<InquiryResult> SubmitInquiryAsync(SubmitInquiryRequest req, CancellationToken ct)
    {
        var commerce = await _commerce.GetAsync(ct);

        // Price it through the shared build path so a submitted inquiry and the quote the buyer saw agree.
        // forPlacement stays false: routing failure is not fatal for a lead, and there is no shipping method
        // to insist on. BuildAsync itself decides inquiry-ness (tenant mode or a quote-only line).
        var priced = await BuildAsync(
            req.CartId, req.SessionId, req.Contact, shippingMethodId: null,
            requestCouponCode: req.CouponCode, forPlacement: false, pickupInStore: false, pickupStoreId: null, addOns: null, ct);

        if (!priced.IsInquiry)
            throw new ConflictException(
                "This cart is a normal order. Please complete checkout and payment instead of submitting an inquiry.");

        var now = _clock.UtcNow;

        // Authenticated buyers get their inquiry linked to their account (so it shows under My Inquiries);
        // guests submit anonymously — a lead form that demanded an account would collect nothing.
        Guid? customerId = null;
        if (_current.UserId is Guid userId)
        {
            customerId = await _db.Customers
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefaultAsync(ct);
        }

        ContactPreference? preferredContact =
            Enum.TryParse<ContactPreference>(req.PreferredContact, ignoreCase: true, out var pref) ? pref : null;

        // The address row is created even when only contact details were collected: Order.ContactName/
        // ContactEmail/ContactPhone are [NotMapped] read-throughs over it, and the notification templates
        // and the admin list all read them from there. Without it the lead would arrive anonymous.
        var groupSnapshot = await CustomerGroupSnapshotAsync(ct);
        var order = new Order
        {
            OrderNumber = $"INQ-{now:yyyyMMddHHmmssfff}",
            Status = OrderStatus.Inquiry,
            IsInquiry = true,
            InquiryStatus = Domain.Enums.InquiryStatus.New,
            PaymentStatus = PaymentStatus.NotRequired,
            CustomerId = customerId,
            ShippingAddress = new Address
            {
                FirstName = req.Contact.FirstName,
                LastName = req.Contact.LastName,
                Email = req.Contact.Email,
                PhoneNumber = req.Contact.PhoneNumber,
                Latitude = req.Contact.Latitude,
                Longitude = req.Contact.Longitude,
                CountryCode = req.Contact.CountryCode ?? string.Empty,
                StateProvince = req.Contact.Region,
                PostalCode = req.Contact.PostalCode ?? string.Empty,
                AddressLine1 = req.Contact.Line1 ?? string.Empty,
                AddressLine2 = req.Contact.Line2,
                Landmark = req.Contact.Landmark,
                City = req.Contact.City ?? string.Empty,
            },
            AssignedStoreId = priced.Store?.Id,
            PlacedOnUtc = now,
            RoutedOnUtc = priced.Store is null ? null : now,
            CurrencyCode = priced.Cart.CurrencyCode,
            Subtotal = priced.Subtotal,
            DiscountTotal = priced.DiscountTotal,
            // Deliberately zero: neither is owed until the quote is agreed, and neither provider was called.
            ShippingTotal = 0m,
            TaxTotal = 0m,
            TotalAmount = priced.Total,
            // Recorded for the sales team, but never redeemed — RedeemAsync is only called on a paid order.
            AppliedCouponCode = priced.CouponValid ? priced.CouponCode : null,
            CustomerNote = Trim(req.Message, 4000),
            CompanyName = Trim(req.CompanyName, 200),
            PreferredContact = preferredContact,
            RequiredByUtc = req.RequiredByUtc,
            CustomerGroupId = groupSnapshot.Id,
            CustomerGroupName = groupSnapshot.Name,
        };

        foreach (var line in priced.Lines)
        {
            order.Lines.Add(new OrderLineItem
            {
                ProductId = line.ProductId,
                ProductVariantId = line.ProductVariantId,
                ProductName = line.ProductName,
                Sku = line.Sku,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                OriginalUnitPrice = line.OriginalUnitPrice,
                DiscountAmount = line.DiscountAmount,
                LineTotal = line.LineTotal,
                CustomAttributesJson = line.CustomAttributesJson,
            });
        }

        order.StatusHistory.Add(new OrderStatusHistory
        {
            FromStatus = OrderStatus.Inquiry,
            ToStatus = OrderStatus.Inquiry,
            ChangedById = _current.UserId,
            ChangedOnUtc = now,
            Note = "Inquiry submitted via the storefront.",
        });

        _db.Orders.Add(order);

        // The cart is consumed: the inquiry is now the record of what was asked for. Nothing else about the
        // cart's contents is committed — no stock decrement, no coupon redemption, no points debit.
        priced.Cart.IsCheckedOut = true;
        await _db.SaveChangesAsync(ct);

        await FinalizeInquiryAsync(order, commerce, ct);

        return new InquiryResult
        {
            InquiryId = order.Id,
            ReferenceNumber = order.OrderNumber,
            Status = order.InquiryStatus?.ToString() ?? Domain.Enums.InquiryStatus.New.ToString(),
            EstimatedTotal = order.TotalAmount,
            CurrencyCode = order.CurrencyCode,
            AssignedStoreId = order.AssignedStoreId,
            Success = true,
        };
    }

    public async Task<CheckoutResult> ConfirmAsync(Guid orderId, CancellationToken ct)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .Include(o => o.ShippingAddress)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        // An inquiry has no payment to confirm, verify or retry — refuse rather than let a gateway call
        // be aimed at a record that was never a sale.
        if (order.IsInquiry)
            throw new ConflictException("This record is an inquiry, not a paid order.");

        // Idempotent: already confirmed (e.g. the buyer refreshed the return page or double-confirmed). An
        // authorize-only Stripe payment (PHP parity "Transaction Type") confirms as Authorized.
        if (order.PaymentStatus is PaymentStatus.Captured or PaymentStatus.Authorized)
            return OrderResult(order, success: true, error: null, redirectUrl: null,
                transactionId: await CapturedTransactionIdAsync(orderId, ct));

        var payment = await _db.PaymentRecords
            .Where(p => p.OrderId == orderId && p.Method != PaymentMethodType.GiftCertificate)
            .OrderByDescending(p => p.CreatedOnUtc)
            .FirstOrDefaultAsync(ct);
        if (payment is null)
            return OrderResult(order, success: false, error: "No payment to confirm for this order.", redirectUrl: null);

        // Ask the gateway whether the off-site payment actually completed (Stripe session paid, or authorized).
        var result = await _payments.VerifyRedirectAsync(payment, ct);
        PaymentLedger.ApplyDetails(payment, result);
        if (!result.Success || result.Status is not (PaymentStatus.Captured or PaymentStatus.Authorized))
        {
            payment.ErrorMessage = result.ErrorMessage;
            await _db.SaveChangesAsync(ct);
            return OrderResult(order, success: false,
                error: result.ErrorMessage ?? "Payment was not completed. Please try again.", redirectUrl: null);
        }

        return await ApplyCaptureAndFinalizeAsync(order, payment, result, ct);
    }

    public async Task<CheckoutResult> ConfirmClientPaymentAsync(
        Guid orderId, IReadOnlyDictionary<string, string> gatewayData, CancellationToken ct)
    {
        var order = await _db.Orders
            .Include(o => o.Lines)
            .Include(o => o.ShippingAddress)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        // An inquiry has no payment to confirm, verify or retry — refuse rather than let a gateway call
        // be aimed at a record that was never a sale.
        if (order.IsInquiry)
            throw new ConflictException("This record is an inquiry, not a paid order.");

        // Idempotent: already confirmed (e.g. the buyer's widget result was submitted twice).
        if (order.PaymentStatus is PaymentStatus.Captured or PaymentStatus.Authorized)
            return OrderResult(order, success: true, error: null, redirectUrl: null,
                transactionId: await CapturedTransactionIdAsync(orderId, ct));

        var payment = await _db.PaymentRecords
            .Where(p => p.OrderId == orderId && p.Method != PaymentMethodType.GiftCertificate)
            .OrderByDescending(p => p.CreatedOnUtc)
            .FirstOrDefaultAsync(ct);
        if (payment is null)
            return OrderResult(order, success: false, error: "No payment to confirm for this order.", redirectUrl: null);

        // Verify the on-site widget's tokens (order match + signature + settled amount) and capture.
        var result = await _payments.VerifyClientPaymentAsync(payment, gatewayData, ct);
        PaymentLedger.ApplyDetails(payment, result);
        if (!result.Success || result.Status is not (PaymentStatus.Captured or PaymentStatus.Authorized))
        {
            payment.ErrorMessage = result.ErrorMessage;
            await _db.SaveChangesAsync(ct);
            return OrderResult(order, success: false,
                error: result.ErrorMessage ?? "Payment was not completed. Please try again.", redirectUrl: null);
        }

        return await ApplyCaptureAndFinalizeAsync(order, payment, result, ct);
    }

    /// <summary>
    /// Marks a verified payment Captured, consumes the source cart (kept intact until now so a cancelled
    /// payment leaves the buyer's cart untouched for a retry), and finalizes the order (stock, coupon,
    /// events, emails). Shared by the redirect (<see cref="ConfirmAsync"/>) and on-site widget
    /// (<see cref="ConfirmClientPaymentAsync"/>) confirmation paths.
    /// </summary>
    private async Task<CheckoutResult> ApplyCaptureAndFinalizeAsync(
        Order order, PaymentRecord payment, PaymentResult result, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        // Authorize-only (Stripe "Transaction Type" = AuthOnly): the funds are held; staff capture later.
        var captured = result.Status != PaymentStatus.Authorized;
        payment.Status = captured ? PaymentStatus.Captured : PaymentStatus.Authorized;
        payment.TransactionId = result.TransactionId ?? payment.TransactionId;
        payment.AuthorizationId = result.AuthorizationId ?? payment.AuthorizationId;
        payment.GatewayReference = result.GatewayReference ?? payment.GatewayReference;
        payment.AuthorizedOnUtc ??= now;
        if (captured)
            payment.CapturedOnUtc = now;
        payment.ErrorMessage = null;
        order.PaymentStatus = payment.Status;

        // PHP parity "Default Order Status": the Stripe / PayPal method may place approved orders straight into Processing.
        if ((payment.Method is PaymentMethodType.Stripe or PaymentMethodType.PayPal || PaymentMethodCredentials.Methods.Contains(payment.Method))
            && order.Status == OrderStatus.Pending
            && PlacementDefaultStatus(await MethodDefaultOrderStatusAsync(payment.Method, ct)) is { } defaultStatus)
        {
            ApplyDefaultOrderStatus(order, defaultStatus, now);
            _db.OrderStatusHistory.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                FromStatus = OrderStatus.Pending,
                ToStatus = defaultStatus,
                ChangedOnUtc = now,
                Note = $"Payment approved; moved to {defaultStatus} by the {payment.Method} method's default order status.",
            });
        }

        if (order.SourceCartId is Guid cartId)
        {
            var cart = await _db.Carts.FirstOrDefaultAsync(c => c.Id == cartId && !c.IsCheckedOut, ct);
            if (cart is not null)
                cart.IsCheckedOut = true;
        }
        await _db.SaveChangesAsync(ct);

        // Redirect / widget gateways: the gift certificate share is debited only now, once the remainder is paid.
        if (await RedeemGiftCertificateOrReverseAsync(order, payment, ct) is CheckoutResult reversed)
            return reversed;

        await FinalizePlacedOrderAsync(order, ct);
        if (order.SourceCartId is Guid placedCartId)
            await ReleaseCheckoutLocksAsync(placedCartId);

        return OrderResult(order, success: true, error: null, redirectUrl: null, transactionId: payment.TransactionId);
    }

    /// <summary>
    /// Builds the on-site-widget config the storefront opens Razorpay Checkout with, from the gateway's
    /// client action (public key, amount, currency) plus the order's number and the buyer's contact details
    /// (best-effort prefill). The amount is the minor-unit value the gateway created the provider order with.
    /// </summary>
    private static ClientPaymentAction BuildClientPayment(
        PaymentResult payResult, Order order, decimal amount,
        string? firstName, string? lastName, string? email, string? phone)
    {
        var action = payResult.ClientAction!;
        var amountMinor = action.TryGetValue("amount", out var raw)
            && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m)
            ? m
            : (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
        var name = $"{firstName} {lastName}".Trim();

        return new ClientPaymentAction
        {
            Provider = action.TryGetValue("provider", out var p) ? p : string.Empty,
            KeyId = action.TryGetValue("keyId", out var k) ? k : string.Empty,
            GatewayOrderId = payResult.GatewayReference ?? string.Empty,
            AmountMinor = amountMinor,
            CurrencyCode = action.TryGetValue("currency", out var c) ? c : order.CurrencyCode,
            OrderNumber = order.OrderNumber,
            CustomerName = string.IsNullOrWhiteSpace(name) ? null : name,
            CustomerEmail = email,
            CustomerPhone = phone,
            Data = new Dictionary<string, string>(action),
        };
    }

    public async Task<CheckoutResult> RetryPaymentAsync(Guid orderId, CancellationToken ct)
    {
        // Include the shipping address so an on-site widget retry can prefill the buyer's contact details.
        var order = await _db.Orders
            .Include(o => o.ShippingAddress)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        // An inquiry has no payment to confirm, verify or retry — refuse rather than let a gateway call
        // be aimed at a record that was never a sale.
        if (order.IsInquiry)
            throw new ConflictException("This record is an inquiry, not a paid order.");

        // Already paid — nothing to retry.
        if (order.PaymentStatus is PaymentStatus.Captured or PaymentStatus.Authorized)
            return OrderResult(order, success: true, error: null, redirectUrl: null,
                transactionId: await CapturedTransactionIdAsync(orderId, ct));

        var payment = await _db.PaymentRecords
            .Where(p => p.OrderId == orderId && p.Method != PaymentMethodType.GiftCertificate)
            .OrderByDescending(p => p.CreatedOnUtc)
            .FirstOrDefaultAsync(ct);
        var method = payment?.Method ?? PaymentMethodType.Stripe;

        // The pay form may have been paid although the page never heard back: check before taking a second payment.
        if (method == PaymentMethodType.FortisPay && payment is not null)
        {
            var earlier = await ConfirmClientPaymentAsync(orderId, new Dictionary<string, string>(), ct);
            if (earlier.Success)
                return earlier;
        }

        // Re-open a payment session for the same pending order (carry the original instrument forward).
        var payResult = await _payments.AuthorizeAsync(
            new PaymentRequest(order.Id, method, ChargeableAmount(order), order.CurrencyCode, null,
                OrderNumber: order.OrderNumber, Metadata: InstrumentMetadata(payment?.PaymentInstrument)), ct);

        if (payResult.RedirectUrl is not null)
        {
            if (payment is not null)
            {
                payment.GatewayReference = payResult.GatewayReference;
                payment.Status = PaymentStatus.Pending;
                payment.ErrorMessage = null;
                await _db.SaveChangesAsync(ct);
            }
            return OrderResult(order, success: false, error: null, redirectUrl: payResult.RedirectUrl);
        }

        // On-site widget gateway (Razorpay Checkout): a fresh provider order was created — hand its config
        // back so the storefront can re-open the widget for the same pending order.
        if (payResult.ClientAction is not null)
        {
            if (payment is not null)
            {
                payment.GatewayReference = payResult.GatewayReference;
                payment.Status = PaymentStatus.Pending;
                payment.ErrorMessage = null;
                await _db.SaveChangesAsync(ct);
            }
            var addr = order.ShippingAddress;
            var pending = OrderResult(order, success: false, error: null, redirectUrl: null);
            pending.ClientPayment = BuildClientPayment(
                payResult, order, ChargeableAmount(order), addr?.FirstName, addr?.LastName, addr?.Email, addr?.PhoneNumber);
            return pending;
        }

        return OrderResult(order, success: false,
            error: payResult.ErrorMessage ?? "Could not start payment. Please try again.", redirectUrl: null);
    }

    /// <summary>
    /// Normalizes the client-supplied instrument into the value stored on the payment record. Only
    /// Authorize.Net distinguishes instruments (card vs. ACH/eCheck): "BankAccount" when the buyer chose
    /// ACH, otherwise "Card". Every other method has a single instrument, so this is null for them.
    /// </summary>
    private static string? ResolvePaymentInstrument(PaymentMethodType method, string? requested)
    {
        if (method != PaymentMethodType.AuthorizeNet)
            return null;
        return PaymentInstruments.IsBankAccount(requested) ? PaymentInstruments.BankAccount : PaymentInstruments.Card;
    }

    /// <summary>Wraps a resolved instrument as payment-request metadata (null when there is no instrument to carry).</summary>
    private static IDictionary<string, string>? InstrumentMetadata(string? instrument)
        => string.IsNullOrEmpty(instrument)
            ? null
            : new Dictionary<string, string> { [PaymentInstruments.MetadataKey] = instrument };

    /// <summary>
    /// The side-effects raised once an order is both placed AND paid: redeem the coupon, publish the
    /// order-placed/routed events, and send the confirmation + store-notification emails. Reconstructed
    /// entirely from the persisted order so it runs identically inline (synchronous gateways) or on the
    /// buyer's return (redirect gateways). The order's <see cref="Order.ShippingAddress"/> and
    /// <see cref="Order.Lines"/> must be loaded.
    /// </summary>
    private async Task FinalizePlacedOrderAsync(Order order, CancellationToken ct)
    {
        // Commit stock for the placed + paid order — the single stock-out path (shared with PlaceOrder).
        // Runs exactly once per order: inline for synchronous gateways, on the buyer's return for redirect
        // gateways (after the already-captured guard), so stock is never decremented twice.
        await _inventory.DecrementForOrderAsync(order, ct);

        // Gift certificates bought on this order are issued once it is paid (an unpaid invoice / COD order
        // issues later, when its payment is captured). Idempotent per purchased unit.
        if (_giftCertificates is not null && order.PaymentStatus == PaymentStatus.Captured)
            await _giftCertificates.IssueForOrderAsync(order.Id, ct);

        if (!string.IsNullOrWhiteSpace(order.AppliedCouponCode))
        {
            // PHP logs every use by customer and email so "Uses Per Customer" can be enforced.
            var email = order.ShippingAddress?.Email ?? await _db.Orders.AsNoTracking()
                .Where(o => o.Id == order.Id).Select(o => o.ShippingAddress!.Email).FirstOrDefaultAsync(ct);
            await _coupons.RedeemAsync(order.AppliedCouponCode!, new CouponRedemptionInfo(order.Id, order.CustomerId, email), ct);
        }

        // Debit the loyalty points redeemed on this order — once, now it is placed + paid (WO-27). Best-effort:
        // a balance change since the buyer staged them must never fail an already-paid order.
        if (order.PointsRedeemed > 0 && order.CustomerId is Guid pointsCustomer)
        {
            try { await _points.RedeemAsync(pointsCustomer, order.PointsRedeemed, order.Id, ct); }
            catch (ConflictException) { /* insufficient balance now; leave the paid order untouched */ }
        }

        await _publisher.Publish(
            new OrderPlaced(order.Id, order.OrderNumber, order.TotalAmount, order.CustomerId, order.ContactEmail),
            ct);

        if (order.AssignedStoreId is Guid routedStoreId)
        {
            var addr = order.ShippingAddress;
            var routing = new RoutingRequest(
                addr?.Latitude, addr?.Longitude, addr?.CountryCode, addr?.StateProvince, addr?.PostalCode,
                order.Lines.Select(l => new RoutingLineItem(l.ProductId, l.ProductVariantId, l.Quantity)).ToList());
            await _publisher.Publish(new OrderRouted(routing, routedStoreId), ct);
        }

        // AC-CHK-003.8: order-confirmation email to the customer, plus a new-order notification to the
        // assigned store — both rendered from admin-editable email templates.
        var shipTo = order.ShippingAddress;
        var contactName = $"{shipTo?.FirstName} {shipTo?.LastName}".Trim();
        var displayName = string.IsNullOrWhiteSpace(contactName) ? "there" : contactName;
        var orderTotalText = $"{order.CurrencyCode} {order.TotalAmount:0.00}";
        var orderDateText = order.PlacedOnUtc.ToString("MMM d, yyyy");
        var toEmail = order.ContactEmail;

        if (!string.IsNullOrWhiteSpace(toEmail))
        {
            var customerVars = new Dictionary<string, string>
            {
                ["customerName"] = displayName,
                ["orderNumber"] = order.OrderNumber,
                ["orderDate"] = orderDateText,
                ["orderTotal"] = orderTotalText,
            };
            await OrderAttributeAnswers.AddEmailVariablesAsync(_db, order.Id, customerVars, ct);
            await _templates.SendAsync(
                "order.confirmation",
                toEmail,
                string.IsNullOrWhiteSpace(contactName) ? null : contactName,
                customerVars,
                ct);
        }

        // New-order notification: the assigned store's address, plus Order Settings → "New order notification"
        // (PHP order_new_notification: every listed address gets a copy, whichever store the order is routed to).
        Domain.Entities.Store? notifyStore = order.AssignedStoreId is Guid notifyStoreId
            ? await _db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == notifyStoreId, ct)
            : null;
        var notifyRecipients = (notifyStore is null ? Enumerable.Empty<string>() : ResolveStoreRecipients(notifyStore))
            .Concat(OrderSettingsStore.NotificationRecipients(await OrderSettingsStore.LoadAsync(_settings, ct)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (notifyRecipients.Count > 0)
        {
            var storeVars = new Dictionary<string, string>
            {
                ["orderNumber"] = order.OrderNumber,
                ["storeName"] = notifyStore?.Name ?? string.Empty,
                ["customerName"] = displayName,
                ["customerEmail"] = toEmail ?? string.Empty,
                ["orderTotal"] = orderTotalText,
                ["orderDate"] = orderDateText,
            };
            await OrderAttributeAnswers.AddEmailVariablesAsync(_db, order.Id, storeVars, ct);
            foreach (var to in notifyRecipients)
                await _templates.SendAsync("order.store-notification", to, notifyStore?.Name, storeVars, ct);
        }
    }

    /// <summary>
    /// Side effects of a submitted inquiry (REQ-INQ-001): acknowledge to the buyer, alert the sales team,
    /// raise <see cref="InquirySubmitted"/>. Everything <see cref="FinalizePlacedOrderAsync"/> does for a
    /// sale is deliberately absent — no stock decrement, no coupon redemption, no points debit, and no
    /// <see cref="OrderPlaced"/> (which drives loyalty accrual, marketing and revenue reporting).
    /// </summary>
    private async Task FinalizeInquiryAsync(Order order, CommerceModeSettings commerce, CancellationToken ct)
    {
        await _publisher.Publish(
            new InquirySubmitted(
                order.Id, order.OrderNumber, order.TotalAmount, order.CustomerId,
                order.ContactEmail, order.AssignedStoreId),
            ct);

        var contactName = $"{order.ShippingAddress?.FirstName} {order.ShippingAddress?.LastName}".Trim();
        var displayName = string.IsNullOrWhiteSpace(contactName) ? "there" : contactName;
        var valueText = $"{order.CurrencyCode} {order.TotalAmount:0.00}";
        var dateText = order.PlacedOnUtc.ToString("MMM d, yyyy");
        var itemsSummary = string.Join(", ", order.Lines.Select(l => $"{l.Quantity} × {l.ProductName}"));
        var toEmail = order.ContactEmail;

        if (!string.IsNullOrWhiteSpace(toEmail))
        {
            await _templates.SendAsync(
                "inquiry.acknowledgement",
                toEmail,
                string.IsNullOrWhiteSpace(contactName) ? null : contactName,
                new Dictionary<string, string>
                {
                    ["customerName"] = displayName,
                    ["inquiryNumber"] = order.OrderNumber,
                    ["inquiryDate"] = dateText,
                    ["itemsSummary"] = itemsSummary,
                },
                ct);
        }

        // Recipients: the assigned store's notification addresses plus any tenant-level ones. An inquiry that
        // could not be routed still reaches the tenant list — a lead nobody is told about is a lost lead.
        Domain.Entities.Store? store = null;
        if (order.AssignedStoreId is Guid storeId)
            store = await _db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == storeId, ct);

        var recipients = new List<string>();
        if (store is not null)
            recipients.AddRange(ResolveStoreRecipients(store));
        if (!string.IsNullOrWhiteSpace(commerce.NotifyEmails))
        {
            recipients.AddRange(commerce.NotifyEmails
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        var storeVars = new Dictionary<string, string>
        {
            ["inquiryNumber"] = order.OrderNumber,
            ["storeName"] = store?.Name ?? string.Empty,
            ["customerName"] = displayName,
            ["customerEmail"] = toEmail ?? string.Empty,
            ["customerPhone"] = order.ContactPhone ?? string.Empty,
            ["companyName"] = order.CompanyName ?? string.Empty,
            ["message"] = order.CustomerNote ?? string.Empty,
            ["itemsSummary"] = itemsSummary,
            ["estimatedValue"] = valueText,
            ["inquiryDate"] = dateText,
        };

        foreach (var to in recipients.Distinct(StringComparer.OrdinalIgnoreCase))
            await _templates.SendAsync("inquiry.store-notification", to, store?.Name, storeVars, ct);
    }

    /// <summary>Trims a buyer-supplied string to the column length, collapsing blanks to null.</summary>
    private static string? Trim(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    /// <summary>Projects an order into the checkout result shape (shared by place/confirm/retry).</summary>
    private static CheckoutResult OrderResult(
        Order order, bool success, string? error, string? redirectUrl, string? transactionId = null)
        => new()
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Status = order.Status.ToString(),
            Total = order.TotalAmount,
            PaymentStatus = order.PaymentStatus.ToString(),
            Success = success,
            Error = error,
            TransactionId = transactionId,
            RedirectUrl = redirectUrl,
        };

    /// <summary>The gateway transaction id of an order's captured payment (for the confirmation screen), if any.</summary>
    private Task<string?> CapturedTransactionIdAsync(Guid orderId, CancellationToken ct)
        => _db.PaymentRecords
            .AsNoTracking()
            .Where(p => p.OrderId == orderId && p.Status == PaymentStatus.Captured)
            .OrderByDescending(p => p.CapturedOnUtc)
            .Select(p => p.TransactionId)
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Recipients for a store's new-order alert: the store's NotificationEmail (one or more addresses
    /// separated by comma/semicolon), falling back to its ContactEmail when the notification field is blank.
    /// </summary>
    private static IEnumerable<string> ResolveStoreRecipients(Domain.Entities.Store store)
    {
        var raw = string.IsNullOrWhiteSpace(store.NotificationEmail) ? store.ContactEmail : store.NotificationEmail;
        if (string.IsNullOrWhiteSpace(raw))
            return Array.Empty<string>();

        return raw
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Runs the shared pricing sequence (steps 1–7) and returns every computed part. For a placement,
    /// the routing-failure and guest-ordering checks are hard stops (throw); for a quote they are
    /// surfaced softly on the returned <see cref="PricedCheckout"/> so the preview can still render.
    /// Multi-address shipping (AC-CHK-003.4) is a future enhancement: a single ship-to address is
    /// priced as one shipment here; splitting a cart across addresses/stores would fan this out per group.
    /// </summary>
    private async Task<PricedCheckout> BuildAsync(
        Guid? cartId, string? sessionId, CheckoutAddress shipTo, string? shippingMethodId,
        string? requestCouponCode, bool forPlacement, bool pickupInStore, Guid? pickupStoreId,
        ShippingAddOnSelection? addOns, CancellationToken ct,
        string? fflShippingMethodId = null, ShippingAddOnSelection? fflAddOns = null)
    {
        // 1. Load the cart + its lines and compute the subtotal from the snapshotted unit prices.
        var cart = await LoadCartAsync(cartId, sessionId, ct);
        var items = cart.Items.OrderBy(i => i.CreatedOnUtc).ToList();
        if (items.Count == 0)
            throw new ConflictException("The cart is empty. Add items before checking out.");

        // Min/Max qty allowed: the cart endpoints already refuse a violating quantity, but a cart filled before
        // the admin set (or tightened) a limit can still hold one — never place an order that breaks it.
        if (forPlacement)
            await EnsureOrderQuantityLimitsAsync(items, ct);

        // Apply Customer Group pricing to the lines (member unit prices), keeping the pre-discount base
        // subtotal so the group saving can be itemized in the summary (WO-22) rather than silently folded
        // into the unit prices — where it is otherwise invisible to the buyer.
        var baseLines = await BuildLinesAsync(items, ct);
        var groupId = await _customerGroups.GetCurrentGroupIdAsync(ct);
        var lines = await ApplyGroupPricingAsync(baseLines, groupId, ct);
        var subtotal = lines.Sum(l => l.LineTotal);
        var baseSubtotal = baseLines.Sum(l => l.LineTotal);
        var groupDiscountTotal = baseSubtotal - subtotal;
        // Name the group only when it actually reduced the price (a fixed group price can sit at or above
        // base, in which case there is nothing to itemize).
        string? groupName = null;
        if (groupDiscountTotal > 0m && groupId is Guid gid)
            groupName = await _db.CustomerGroups.AsNoTracking()
                .Where(g => g.Id == gid).Select(g => g.Name).FirstOrDefaultAsync(ct);

        // Inquiry checkout (REQ-INQ-001): either the whole tenant sells by inquiry, or the cart holds a
        // quote-only product. Decided here — after the lines are read — so a quote and its submission
        // always agree, and so no caller can opt out of it from the client.
        var commerce = await _commerce.GetAsync(ct);
        var inquiryLines = lines.Count(l => l.IsInquiryOnly);
        if (!commerce.IsInquiryOnly && inquiryLines > 0 && inquiryLines < lines.Count)
            throw new ConflictException(
                "Quote-only items must be requested on their own. Please remove them from the cart, or check out " +
                "the buyable items separately.");

        if (commerce.IsInquiryOnly || inquiryLines > 0)
            return await BuildInquiryAsync(cart, lines, subtotal, baseSubtotal, groupDiscountTotal, groupName,
                shipTo, commerce, requestCouponCode, ct);

        // PHP parity (legacy EcommCart::checkInventory, setting "Use inventory"): refuse a cart holding an item short
        // of stock, naming it, on the product's TOTAL over every store (the old site had one stock number). Off = no
        // stock check. Gift certificates hold no stock; inquiries returned above (they take none).
        await EnsureInStockAsync(lines, ct);

        // Pickup-in-store: skip routing + carrier rates entirely; fulfil at the chosen store (REQ-SHP-004).
        if (pickupInStore)
            return await BuildPickupAsync(cart, lines, subtotal, baseSubtotal, groupDiscountTotal, groupName,
                pickupStoreId, requestCouponCode, forPlacement, ct);

        // 2. Route the order against active stores (ship-to address + line items).
        var routing = await _routing.RouteAsync(BuildRoutingRequest(shipTo, lines), ct);

        if (!routing.IsRouted || routing.AssignedStoreId is not Guid storeId)
        {
            if (forPlacement)
                throw new ConflictException(
                    "This order cannot be fulfilled: no eligible store could be found for the delivery address.");

            // Quote: report the subtotal but flag the cart as not routable; shipping/tax need a store.
            return new PricedCheckout(
                cart, lines, subtotal, routing, Store: null,
                ShippingOptions: Array.Empty<ShippingRateOption>(), SelectedShipping: null, ShippingTotal: 0m,
                Discounts: new List<AppliedDiscount>(), DiscountTotal: 0m,
                Tax: new TaxBreakdown(0m, new(), false), TaxTotal: 0m,
                Total: subtotal, GuestOrderingAllowed: true,
                CouponCode: cart.AppliedCouponCode, CouponValid: false,
                BaseSubtotal: baseSubtotal, GroupDiscountTotal: groupDiscountTotal, GroupDiscountName: groupName);
        }

        // 3. Guest-ordering policy (AC-STR-001.5 / AC-CHK-003.2): load the assigned store and, if it
        // forbids guest ordering, require an authenticated buyer. A placement is rejected with a 401;
        // a quote merely reports GuestOrderingAllowed = false so the UI can prompt login/registration.
        // Include the linked Address: the store's origin country/state/postal/city/lat-long are
        // [NotMapped] read-throughs over Address, and tax (from_country) + carrier rates depend on them.
        var store = await _db.Stores
            .AsNoTracking()
            .Include(s => s.Address)
            .FirstOrDefaultAsync(s => s.Id == storeId, ct)
            ?? throw new ConflictException("The assigned fulfilment store could not be loaded.");

        var isAuthenticated = _current.UserId is not null;
        var guestOrderingAllowed = store.GuestOrderingEnabled || isAuthenticated;
        if (forPlacement && !guestOrderingAllowed)
            throw new UnauthorizedException(
                "Guest checkout is not available for this order. Please log in or create an account to continue.");

        // 4. Shipping: origin = assigned store, destination = ship-to. No per-product weight exists in the
        // catalog, so weight is a best-effort proxy (total units, min 1 kg).
        // Online gift certificates are emailed, so they weigh nothing and a cart of only those ships nothing.
        var shippableLines = lines.Where(l => !l.IsOnlineGiftCertificate).ToList();
        if (shippableLines.Count == 0)
        {
            var noShipDiscounts = await EvaluateDiscountsAsync(cart, lines, subtotal, requestCouponCode, ct);
            var noShipTotal = subtotal - noShipDiscounts.Result.TotalDiscount; // never taxed, nothing shipped
            return new PricedCheckout(
                cart, lines, subtotal, routing, store,
                Array.Empty<ShippingRateOption>(), SelectedShipping: null, ShippingTotal: 0m,
                noShipDiscounts.Result.Applied, noShipDiscounts.Result.TotalDiscount,
                new TaxBreakdown(0m, new(), false), 0m, noShipTotal, guestOrderingAllowed,
                noShipDiscounts.CouponCode, noShipDiscounts.CouponValid,
                BaseSubtotal: baseSubtotal, GroupDiscountTotal: groupDiscountTotal, GroupDiscountName: groupName);
        }

        // Destination rules (SR-90..94): checked on every quote (the address step) and again at placement
        // (OP-54), since the address or cart can change after the shipping step.
        var rules = await ShippingRulesEngine.LoadAsync(_db, ct);
        var rateLines = await BuildShippingRateLinesAsync(shippableLines, ct);

        // FFL split (FFL shipping requirements §5.8): FFL-required lines ship to the cart's selected dealer,
        // rated to the dealer's (commercial) address; everything else ships to the buyer. The flag is read from
        // the catalog on every build, so a product flagged after it entered the cart still counts (FFL-04).
        var fflSettings = await FflSettingsStore.LoadAsync(_settings, ct);
        var fflRateLines = fflSettings.Enabled ? rateLines.Where(l => l.IsFfl).ToList() : new List<ShippingRateLine>();
        var otherRateLines = fflRateLines.Count > 0 ? rateLines.Where(l => !l.IsFfl).ToList() : rateLines.ToList();

        FflDealer? fflDealer = null;
        string? fflDealerIssue = null;
        CheckoutAddress? dealerAddress = null;
        if (fflRateLines.Count > 0)
        {
            // FFL-11/12: any FFL line (not only exactly one) limits the buyer to a US address.
            if (!string.Equals(shipTo.CountryCode?.Trim(), "US", StringComparison.OrdinalIgnoreCase))
                throw CheckoutErrorCodes.Conflict(FflMessages.UsOnlyCode, FflMessages.UsOnly);

            // FFL-52/57/59: the dealer is read from the directory by key and must still be eligible.
            if (cart.FflDealerKey is not null)
            {
                fflDealer = await FflDirectory.FindAsync(_db, cart.FflDealerKey, ct);
                fflDealerIssue = fflDealer is null
                    ? FflMessages.DealerLoadFailed
                    : FflDirectory.IneligibleReason(fflDealer, _clock.UtcNow);

                // The firearms ship to the dealer, so the destination rules (restricted states) judge the dealer's
                // address. A dealer they refuse is an ineligible dealer: shown on the dealer step, blocking only
                // placement, never the buyer's own address step.
                if (fflDealerIssue is null)
                {
                    var refusal = await DestinationRefusalAsync(rules, DealerAddress(fflDealer!, shipTo), fflRateLines, ct);
                    if (refusal is not null)
                        fflDealerIssue = $"{refusal} Please choose an FFL dealer in another state.";
                }

                if (fflDealerIssue is not null)
                    fflDealer = null;
            }

            // FFL-51: no dealer, no order.
            if (forPlacement && fflDealer is null)
                throw CheckoutErrorCodes.Conflict(
                    fflDealerIssue is null ? FflMessages.DealerRequiredCode : FflMessages.DealerNotEligibleCode,
                    fflDealerIssue ?? FflMessages.DealerRequired);

            if (fflDealer is not null)
                dealerAddress = DealerAddress(fflDealer, shipTo);
        }

        // Destination rules: the buyer's items against the buyer's address (the firearms were checked against the
        // dealer's address above).
        if (otherRateLines.Count > 0)
            await EnsureDestinationAllowedAsync(rules, shipTo, otherRateLines, ct);

        // 5. Coupon + discounts. Validate it before rating (a coupon can activate free shipping) and first so its bound discount is "unlocked" for the
        // engine: coupon-gated rules (RequiresCoupon) apply only when a valid code carrying them is present,
        // while auto-apply rules stack as normal. An invalid coupon is ignored (not applied, not recorded)
        // so checkout stays resilient; cart-applied coupons were already validated at apply time.
        var couponCode = FirstNonEmpty(requestCouponCode, cart.AppliedCouponCode);
        var couponValid = false;
        var couponFreeShipping = false;
        var unlockedDiscountIds = new List<Guid>();
        if (couponCode is not null)
        {
            var validation = await _coupons.ValidateAsync(couponCode, new CouponCheckContext(subtotal, FirstNonEmpty(shipTo.Email, cart.ContactEmail)), ct);
            couponValid = validation.IsValid;
            couponFreeShipping = validation.IsValid && validation.FreeShipping;
            if (validation.IsValid && validation.DiscountId is Guid unlockedId)
                unlockedDiscountIds.Add(unlockedId);
        }

        // Discounts depend only on the lines and subtotal, so they are evaluated before rating: PHP checks a
        // shipping method's minimum order amount (and so the free-shipping threshold) against the total after
        // the coupon, not the gross subtotal.
        var discountLines = lines
            .Select(l => new DiscountCartLine(l.ProductId, l.CategoryIds, l.LineTotal, l.Quantity))
            .ToList();
        var discountResult = await _discounts.EvaluateAsync(discountLines, subtotal, unlockedDiscountIds, ct);
        var minimumOrderBasis = Math.Max(0m, subtotal - discountResult.TotalDiscount);

        IReadOnlyList<ShippingRateOption> shippingOptions = Array.Empty<ShippingRateOption>();
        ShippingRateOption? selected = null;
        ShipmentPricing? shipping = null;
        if (otherRateLines.Count > 0)
        {
            (shippingOptions, selected) = await RateShipmentAsync(
                store, shipTo, otherRateLines, subtotal, shippingMethodId, forPlacement, isFfl: false, ct, couponFreeShipping,
                minimumOrderBasis);
            // Add-ons (SR-80..83): priced from the current rules on every quote and again at placement, and kept
            // as their own amounts. Shipment total = method price + signature fee + insurance fee.
            shipping = PriceShipment(rules, selected, otherRateLines, addOns);
        }

        FflShipment? fflShipment = null;
        if (fflRateLines.Count > 0)
        {
            IReadOnlyList<ShippingRateOption> fflOptions = Array.Empty<ShippingRateOption>();
            ShippingRateOption? fflSelected = null;
            if (dealerAddress is not null)
                (fflOptions, fflSelected) = await RateShipmentAsync(
                    store, dealerAddress, fflRateLines, subtotal, fflShippingMethodId, forPlacement, isFfl: true, ct,
                    minimumOrderBasis: minimumOrderBasis);
            // FFL-76: the FFL shipment's insurance is banded on the FFL items' value, not the whole cart.
            fflShipment = new FflShipment(
                fflDealer, fflDealerIssue, otherRateLines.Count > 0, fflOptions, fflSelected,
                PriceShipment(rules, fflSelected, fflRateLines, fflAddOns),
                fflRateLines.Select(l => l.ProductId).ToHashSet());
        }

        var shippingTotal = (shipping?.ShippingTotal ?? 0m) + (fflShipment?.Pricing.ShippingTotal ?? 0m);

        // PHP "Apply Discount to Shipping Cost?": a percentage coupon also comes off the shipping charge.
        discountResult = await _discounts.ApplyToShippingAsync(discountResult, shippingTotal, subtotal, ct);

        // Tax exemption (AC-TAX-003.3): an authenticated, flagged customer is calculated at zero tax.
        // Resolved here in the shared build path so the quote and the placed order agree. Guests are never exempt.
        var (taxExemption, exemptionNumber) = await LoadTaxExemptionAsync(ct);

        // 6. Tax (AC-CHK-003.5): origin = store address, destination = ship-to, plus the taxable shipping cost.
        // Each line is taxed on its discounted value: the discount engine's per-line allocation (order/product/
        // coupon reductions spread across the lines) is netted off before tax, so tax follows the price paid.
        // An FFL-only cart is delivered to the dealer, so it is taxed there; a mixed cart is taxed at the buyer's address.
        // PHP parity: the customer's group may override the tax method (tax exempt / by state / by ZIP / Avalara).
        var taxTo = fflShipment is not null && otherRateLines.Count == 0 && dealerAddress is not null ? dealerAddress : shipTo;
        var tax = await _tax.CalculateAsync(
            new TaxCalculationRequest(
                StoreTaxAddress(store),
                new TaxAddress(taxTo.CountryCode, taxTo.Region, taxTo.PostalCode, taxTo.City, taxTo.Line1, taxTo.Line2),
                BuildTaxLines(lines, discountResult.LineDiscounts),
                shippingTotal - discountResult.ShippingDiscount,
                taxExemption,
                CustomerGroupId: groupId,
                CustomerCode: FirstNonEmpty(shipTo.Email, _current.Email),
                ExemptionNumber: exemptionNumber,
                ShippingDescription: selected?.Name),
            ct);

        // 7. Grand total.
        var total = subtotal - discountResult.TotalDiscount + shippingTotal + tax.TotalTax;

        return new PricedCheckout(
            cart, lines, subtotal, routing, store,
            shippingOptions, selected, shippingTotal,
            discountResult.Applied, discountResult.TotalDiscount,
            tax, tax.TotalTax, total, guestOrderingAllowed, couponCode, couponValid,
            BaseSubtotal: baseSubtotal, GroupDiscountTotal: groupDiscountTotal, GroupDiscountName: groupName,
            Shipping: shipping, Ffl: fflShipment);
    }

    /// <summary>
    /// Rates one shipment from the assigned store to <paramref name="destination"/> and picks its method: at
    /// placement the buyer's choice must still be offered (or, unchosen, the recommendation); on a quote the
    /// request falls back to the recommendation, then the cheapest. The carriers narrow an FFL shipment to their
    /// FFL services and rate it to a commercial address (UPS Next Day only by default, FFL-72).
    /// </summary>
    private async Task<(IReadOnlyList<ShippingRateOption> Options, ShippingRateOption? Selected)> RateShipmentAsync(
        Store store, CheckoutAddress destination, IReadOnlyList<ShippingRateLine> lines, decimal subtotal,
        string? requestedMethodId, bool forPlacement, bool isFfl, CancellationToken ct, bool couponFreeShipping = false,
        decimal? minimumOrderBasis = null)
    {
        var weightKg = Math.Max(1m, lines.Sum(l => (decimal)l.Quantity));
        var shippingOptions = await _shipping.GetRatesAsync(
            new CarrierRateRequest(
                new CarrierAddress(store.CountryCode, store.StateProvince, store.PostalCode, store.Latitude, store.Longitude, store.City,
                    store.AddressLine1, store.AddressLine2, store.Name),
                new CarrierAddress(destination.CountryCode, destination.Region, destination.PostalCode, destination.Latitude,
                    destination.Longitude, destination.City, destination.Line1, destination.Line2,
                    $"{destination.FirstName} {destination.LastName}".Trim()),
                weightKg, Length: null, Width: null, Height: null, OrderSubtotal: subtotal,
                Lines: lines, CouponFreeShipping: couponFreeShipping, MinimumOrderBasis: minimumOrderBasis),
            ct);

        // Flag the recommended option (Automatic) or clear the flag (Manual). The recommendation is the
        // default when the buyer has not chosen — it never overrides a choice they did make.
        var selection = await _shippingSelector.SelectAsync(shippingOptions, ct);
        shippingOptions = selection.Options;

        ShippingRateOption? selected;
        if (forPlacement)
        {
            // Nothing quoted. This is never "the order needs no shipping" — no product can be marked
            // non-shippable, and pickup prices its own option on a path that never reaches here. It means
            // every rate source declined or is misconfigured, so refuse rather than ship for free.
            if (!shippingOptions.Any())
                throw new ConflictException(isFfl
                    ? "No delivery options are available to your selected FFL dealer. Please choose another dealer or contact support."
                    : "No delivery options are available for this address. Please try a different address or contact support.");

            if (string.IsNullOrWhiteSpace(requestedMethodId))
            {
                // No method chosen. Under Automatic that is fine — fall back to the recommendation; under
                // Manual nothing is recommended, so the buyer has to pick.
                selected = selection.Recommended;
                if (selected is null)
                    throw new ConflictException(isFfl
                        ? "Please choose a shipping method for your FFL items."
                        : "Please choose a shipping method.");
            }
            else
            {
                // The buyer's chosen method must still be on offer.
                selected = shippingOptions.FirstOrDefault(o => o.MethodId == requestedMethodId)
                    ?? throw new ConflictException(isFfl
                        ? $"The selected FFL shipping method '{requestedMethodId}' is no longer available. Please choose another option."
                        : $"The selected shipping method '{requestedMethodId}' is no longer available. Please choose another option.");
            }
        }
        else
        {
            // Prefer the requested method if given and still offered; otherwise fall back to the
            // recommendation, or to the cheapest when nothing is recommended (Manual).
            selected = !string.IsNullOrWhiteSpace(requestedMethodId)
                ? shippingOptions.FirstOrDefault(o => o.MethodId == requestedMethodId)
                : null;
            selected ??= selection.Recommended ?? shippingOptions.OrderBy(o => o.Rate).FirstOrDefault();
        }

        return (shippingOptions, selected);
    }

    /// <summary>The dealer as a ship-to address (FFL-53): the directory's premise address, country US.</summary>
    private static CheckoutAddress DealerAddress(FflDealer dealer, CheckoutAddress buyer) => new(
        FirstName: "FFL",
        LastName: FflDirectory.DisplayName(dealer),
        Email: buyer.Email,
        Line1: dealer.PremiseStreet?.Trim() ?? string.Empty,
        Line2: null,
        City: dealer.PremiseCity?.Trim() ?? string.Empty,
        Region: dealer.PremiseState?.Trim(),
        PostalCode: dealer.PremiseZipCode?.Trim(),
        CountryCode: "US",
        Latitude: dealer.Latitude,
        Longitude: dealer.Longitude,
        PhoneNumber: dealer.VoicePhone?.Trim());

    /// <summary>
    /// Prices an inquiry checkout (REQ-INQ-001): the buyer is requesting a quote, not paying. Lines and
    /// discounts are evaluated exactly as for a sale — so the request carries a realistic value — but no
    /// carrier is rated and no tax provider is called, because neither is owed until the quote is agreed.
    /// A coupon is validated for display only; it is never redeemed here.
    ///
    /// Routing is best-effort: an inquiry with a delivery address is routed like an order so the right
    /// store's team is notified, and one submitted without an address (contact-only mode) falls back to the
    /// configured default store. Unlike a placement, failing to route is not fatal — an unassigned inquiry
    /// still reaches the tenant-level notification recipients rather than being refused at the door.
    /// </summary>
    private async Task<PricedCheckout> BuildInquiryAsync(
        Cart cart, List<LineWork> lines, decimal subtotal,
        decimal baseSubtotal, decimal groupDiscountTotal, string? groupName,
        CheckoutAddress shipTo, CommerceModeSettings commerce, string? requestCouponCode, CancellationToken ct)
    {
        // Route only when there is enough of an address to route on; contact-only inquiries skip straight
        // to the fallback store.
        RoutingResult routing = new(false, null, null, Array.Empty<StoreEvaluation>());
        if (!string.IsNullOrWhiteSpace(shipTo.CountryCode))
            routing = await _routing.RouteAsync(BuildRoutingRequest(shipTo, lines), ct);

        Store? store = null;
        if (routing.AssignedStoreId is Guid routedStoreId)
        {
            store = await _db.Stores.AsNoTracking().Include(s => s.Address)
                .FirstOrDefaultAsync(s => s.Id == routedStoreId, ct);
        }

        // Fallback: the configured default inquiry store, else the only enabled store when there is exactly
        // one (the common single-store tenant). Anything else leaves the inquiry unassigned.
        if (store is null)
        {
            store = commerce.DefaultStoreId is Guid defaultStoreId
                ? await _db.Stores.AsNoTracking().Include(s => s.Address)
                    .FirstOrDefaultAsync(s => s.Id == defaultStoreId && s.IsEnabled, ct)
                : null;

            store ??= await _db.Stores.AsNoTracking().Include(s => s.Address)
                .Where(s => s.IsEnabled)
                .Take(2)
                .ToListAsync(ct) is { Count: 1 } only ? only[0] : null;

            if (store is not null)
            {
                var fallbackAddress = string.Join(", ",
                    new[] { store.AddressLine1, store.City, store.PostalCode }.Where(s => !string.IsNullOrWhiteSpace(s)));
                routing = new RoutingResult(true, store.Id, fallbackAddress, Array.Empty<StoreEvaluation>());
            }
        }

        // Coupon + discounts, same engine as a sale — shown on the request so the buyer and the sales team
        // see the same numbers. Redemption is deliberately absent: nothing is consumed by an inquiry.
        var couponCode = FirstNonEmpty(requestCouponCode, cart.AppliedCouponCode);
        var couponValid = false;
        var unlockedDiscountIds = new List<Guid>();
        if (couponCode is not null)
        {
            var validation = await _coupons.ValidateAsync(couponCode, new CouponCheckContext(subtotal, FirstNonEmpty(shipTo.Email, cart.ContactEmail)), ct);
            couponValid = validation.IsValid;
            if (validation.IsValid && validation.DiscountId is Guid unlockedId)
                unlockedDiscountIds.Add(unlockedId);
        }

        var discountLines = lines
            .Select(l => new DiscountCartLine(l.ProductId, l.CategoryIds, l.LineTotal, l.Quantity))
            .ToList();
        var discountResult = await _discounts.EvaluateAsync(discountLines, subtotal, unlockedDiscountIds, ct);

        var total = subtotal - discountResult.TotalDiscount;

        return new PricedCheckout(
            cart, lines, subtotal, routing, store,
            ShippingOptions: Array.Empty<ShippingRateOption>(), SelectedShipping: null, ShippingTotal: 0m,
            discountResult.Applied, discountResult.TotalDiscount,
            Tax: new TaxBreakdown(0m, new(), false), TaxTotal: 0m,
            Total: total,
            // Guests may always submit an inquiry: a lead form that demands an account collects nothing.
            GuestOrderingAllowed: true,
            CouponCode: couponCode, CouponValid: couponValid,
            BaseSubtotal: baseSubtotal, GroupDiscountTotal: groupDiscountTotal, GroupDiscountName: groupName,
            IsInquiry: true);
    }

    /// <summary>
    /// Prices a pickup-in-store checkout (REQ-SHP-004): no routing/carrier rates — the buyer's chosen store
    /// is the fulfilling store, shipping costs the pickup method's handling fee (none by default), and tax is collected
    /// at the store.
    /// </summary>
    private async Task<PricedCheckout> BuildPickupAsync(
        Cart cart, List<LineWork> lines, decimal subtotal,
        decimal baseSubtotal, decimal groupDiscountTotal, string? groupName, Guid? pickupStoreId,
        string? requestCouponCode, bool forPlacement, CancellationToken ct)
    {
        if (pickupStoreId is not Guid storeId)
            throw new ConflictException("A pickup store is required for pickup-in-store checkout.");

        // Platform switch: collection can be withdrawn everywhere without editing each store. A missing
        // configuration row leaves it available, matching how the rate sources treat an unconfigured install.
        var pickupAllowed = await _db.ShippingProviderConfigurations
            .AsNoTracking()
            .Select(c => (bool?)c.PickupEnabled)
            .FirstOrDefaultAsync(ct) ?? true;
        if (!pickupAllowed)
            throw new ConflictException("Pickup in store is not available right now.");

        var store = await _db.Stores.AsNoTracking().Include(s => s.Address).FirstOrDefaultAsync(s => s.Id == storeId, ct)
            ?? throw new ConflictException("The selected pickup store could not be found.");
        if (!store.IsEnabled || !store.PickupEnabled)
            throw new ConflictException("The selected store does not offer pickup-in-store.");

        var isAuthenticated = _current.UserId is not null;
        var guestOrderingAllowed = store.GuestOrderingEnabled || isAuthenticated;
        if (forPlacement && !guestOrderingAllowed)
            throw new UnauthorizedException(
                "Guest checkout is not available for this order. Please log in or create an account to continue.");

        // PHP "Pickup" settings: display name, handling fee, minimum order amount. No row = free and unrestricted.
        var pickupMethod = await PickupMethodDto.LoadAsync(_db, ct);
        if (!pickupMethod.Available)
            throw new ConflictException("Pickup in store is not available right now.");

        // A single pickup option replaces carrier rates (AC-SHP-004.2).
        var pickupFee = pickupMethod.HandlingFee;
        var pickupOption = new ShippingRateOption("pickup", pickupMethod.Name, "Pickup", null, pickupFee, HandlingFee: pickupFee);

        // Coupon + discounts (same engine as delivery): validate first so a coupon-gated discount is
        // unlocked only when its valid code is present.
        var couponCode = FirstNonEmpty(requestCouponCode, cart.AppliedCouponCode);
        var couponValid = false;
        var unlockedDiscountIds = new List<Guid>();
        if (couponCode is not null)
        {
            var validation = await _coupons.ValidateAsync(couponCode, new CouponCheckContext(subtotal, cart.ContactEmail), ct);
            couponValid = validation.IsValid;
            if (validation.IsValid && validation.DiscountId is Guid unlockedId)
                unlockedDiscountIds.Add(unlockedId);
        }

        var discountLines = lines
            .Select(l => new DiscountCartLine(l.ProductId, l.CategoryIds, l.LineTotal, l.Quantity))
            .ToList();
        var discountResult = await _discounts.EvaluateAsync(discountLines, subtotal, unlockedDiscountIds, ct);

        // PHP checks the minimum against the total after the coupon.
        if (pickupMethod.MinimumOrderAmount is { } minimum && subtotal - discountResult.TotalDiscount < minimum)
            throw new ConflictException($"{pickupMethod.Name} needs an order of at least {ShippingRulesEngine.Money(minimum)}.");

        // Tax exemption + tax collected at the store (origin = destination = store).
        var (taxExemption, exemptionNumber) = await LoadTaxExemptionAsync(ct);
        var storeAddress = StoreTaxAddress(store);
        var tax = await _tax.CalculateAsync(
            new TaxCalculationRequest(
                storeAddress, storeAddress,
                BuildTaxLines(lines, discountResult.LineDiscounts),
                pickupFee,
                taxExemption,
                CustomerGroupId: await _customerGroups.GetCurrentGroupIdAsync(ct),
                CustomerCode: FirstNonEmpty(_current.Email, cart.ContactEmail),
                ExemptionNumber: exemptionNumber),
            ct);

        var total = subtotal - discountResult.TotalDiscount + pickupFee + tax.TotalTax;
        var addressText = string.Join(", ",
            new[] { store.AddressLine1, store.City, store.PostalCode }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var routing = new RoutingResult(true, storeId, addressText, Array.Empty<StoreEvaluation>());

        return new PricedCheckout(
            cart, lines, subtotal, routing, store,
            new[] { pickupOption }, pickupOption, pickupFee,
            discountResult.Applied, discountResult.TotalDiscount,
            tax, tax.TotalTax, total, guestOrderingAllowed, couponCode, couponValid,
            BaseSubtotal: baseSubtotal, GroupDiscountTotal: groupDiscountTotal, GroupDiscountName: groupName,
            IsPickup: true);
    }

    /// <summary>
    /// Resolves the cart to check out: by explicit <paramref name="cartId"/>, else the authenticated
    /// customer's active cart, else a guest cart keyed by <paramref name="sessionId"/>. Mirrors the Cart
    /// feature's resolution rules (a customer's cart is restored across sessions). Checked-out carts are
    /// excluded so a completed cart is never re-used.
    /// </summary>
    private async Task<Cart> LoadCartAsync(Guid? cartId, string? sessionId, CancellationToken ct)
    {
        if (cartId is Guid id)
        {
            return await _db.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsCheckedOut, ct)
                ?? throw new NotFoundException("No active cart exists for the supplied cart id.");
        }

        if (_current.UserId is Guid userId)
        {
            var customer = await _db.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId, ct)
                ?? throw new ForbiddenAccessException("The current user does not have a customer profile.");

            var customerCart = await _db.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.CustomerId == customer.Id && !c.IsCheckedOut, ct);
            if (customerCart is not null)
                return customerCart;

            // Storefront carts are guest/session-based (built with anonymous cart calls). A logged-in
            // buyer checking out with that session cart resolves it here; the order is still linked to the
            // customer at placement (CustomerId is set from the authenticated user).
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                var authSessionCart = await _db.Carts
                    .Include(c => c.Items)
                    .FirstOrDefaultAsync(c => c.SessionId == sessionId.Trim() && c.CustomerId == null && !c.IsCheckedOut, ct);
                if (authSessionCart is not null)
                    return authSessionCart;
            }

            throw new NotFoundException("No active cart exists for the current user.");
        }

        if (string.IsNullOrWhiteSpace(sessionId))
            throw new ConflictException(
                "A cart could not be resolved. Provide a cart id or a guest session id, or sign in.");

        var session = sessionId.Trim();
        return await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.SessionId == session && c.CustomerId == null && !c.IsCheckedOut, ct)
            ?? throw new NotFoundException("No active cart exists for the supplied session id.");
    }

    /// <summary>Throws a 409 naming the first product whose total cart quantity breaks its Min/Max qty allowed.</summary>
    private async Task EnsureOrderQuantityLimitsAsync(List<CartItem> items, CancellationToken ct)
    {
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var limited = await _db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id)
                        && (p.MinOrderQuantity > 1 || p.MaxOrderQuantity > 0))
            .ToListAsync(ct);

        foreach (var product in limited)
        {
            var total = items.Where(i => i.ProductId == product.Id).Sum(i => i.Quantity);
            if (Application.Features.Cart.OrderQuantityLimits.Violation(product, total) is string message)
                throw new ConflictException(message + " Please update the quantity in your cart.");
        }
    }

    /// <summary>
    /// Projects the cart lines into working rows enriched from the live catalog: product name/SKU (for the
    /// order snapshot), the product's category ids (for category-scoped discounts) and its tax-category
    /// code (for tax). The line's unit price is the cart's snapshot, so pricing is stable across the flow.
    /// </summary>
    private async Task<List<LineWork>> BuildLinesAsync(List<CartItem> items, CancellationToken ct)
    {
        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var variantIds = items.Where(i => i.ProductVariantId.HasValue)
            .Select(i => i.ProductVariantId!.Value).Distinct().ToList();

        var products = await _db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        var variants = variantIds.Count == 0
            ? new Dictionary<Guid, ProductVariant>()
            : await _db.ProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, ct);

        var categoriesByProduct = (await _db.ProductCategories
                .AsNoTracking()
                .Where(pc => productIds.Contains(pc.ProductId))
                .Select(pc => new { pc.ProductId, pc.CategoryId })
                .ToListAsync(ct))
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(x => x.CategoryId).ToList());

        var taxCategoryIds = products.Values.Select(p => p.TaxCategoryId).Distinct().ToList();
        var taxCategoryCodes = taxCategoryIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.TaxCategories
                .AsNoTracking()
                .Where(t => taxCategoryIds.Contains(t.Id))
                // No dedicated provider-code column exists; the Tax Category name is the provider tax code.
                .ToDictionaryAsync(t => t.Id, t => t.Name, ct);

        var lines = new List<LineWork>(items.Count);
        foreach (var item in items)
        {
            products.TryGetValue(item.ProductId, out var product);
            ProductVariant? variant = null;
            if (item.ProductVariantId is Guid variantId)
                variants.TryGetValue(variantId, out variant);

            var name = product?.Name ?? "Unavailable product";
            var sku = variant?.Sku ?? product?.Sku;

            string? taxCode = null;
            if (product is not null)
                taxCategoryCodes.TryGetValue(product.TaxCategoryId, out taxCode);

            var categoryIds = categoriesByProduct.TryGetValue(item.ProductId, out var cats)
                ? cats
                : Array.Empty<Guid>();

            lines.Add(new LineWork(
                item.ProductId, item.ProductVariantId, item.Quantity, item.UnitPrice,
                name, sku, taxCode, categoryIds, product?.IsInquiryOnly ?? false,
                OriginalUnitPrice: item.UnitPrice,
                CustomAttributesJson: item.CustomAttributesJson,
                IsGiftCertificate: product?.ProductType == ProductType.GiftCard,
                IsOnlineGiftCertificate: product?.ProductType == ProductType.GiftCard && product.GiftCertificateOnline,
                Source: item,
                ProductTaxCode: string.IsNullOrWhiteSpace(product?.TaxCode) ? null : product!.TaxCode!.Trim()));
        }

        return lines;
    }

    /// <summary>
    /// Applies the authenticated customer's Customer Group pricing to each line (WO-22, AC-CUS-003.5),
    /// running before the subtotal so discounts, tax and the total all derive from the member price. A
    /// no-op for guests and customers with no group (<paramref name="groupId"/> null) — and
    /// <see cref="ICustomerGroupService.ResolvePricesAsync"/> echoes the base price back for non-discounted
    /// lines — so the common checkout path is unchanged.
    /// </summary>
    private async Task<List<LineWork>> ApplyGroupPricingAsync(List<LineWork> lines, Guid? groupId, CancellationToken ct)
    {
        if (lines.Count == 0)
            return lines;

        // Resolved in one batch: a per-line call would issue two queries per cart line.
        var requests = lines
            .Select(l => new GroupPriceRequest(l.ProductId, l.ProductVariantId, l.UnitPrice))
            .ToList();
        var prices = await _customerGroups.ResolvePricesAsync(requests, groupId, ct);

        var adjusted = new List<LineWork>(lines.Count);
        foreach (var line in lines)
        {
            var price = prices.TryGetValue(new GroupPriceKey(line.ProductId, line.ProductVariantId), out var p)
                ? p
                : line.UnitPrice;
            adjusted.Add(price != line.UnitPrice ? line with { UnitPrice = price } : line);
        }

        return adjusted;
    }

    private static RoutingRequest BuildRoutingRequest(CheckoutAddress shipTo, IReadOnlyList<LineWork> lines) =>
        new(shipTo.Latitude, shipTo.Longitude, shipTo.CountryCode, shipTo.Region, shipTo.PostalCode,
            lines.Select(l => new RoutingLineItem(l.ProductId, l.ProductVariantId, l.Quantity)).ToList());

    /// <summary>
    /// Projects the priced lines into tax inputs, attaching each line's share of the discount total (the
    /// discount engine's per-line allocation, index-aligned to <paramref name="lines"/>) so the provider
    /// taxes the discounted line value. A line with no allocated discount carries zero.
    /// </summary>
    /// <remarks>Gift certificate lines are never taxable, so they are left out of the tax request entirely.</remarks>
    private static List<TaxLineInput> BuildTaxLines(IReadOnlyList<LineWork> lines, IReadOnlyList<decimal> lineDiscounts) =>
        lines.Select((l, i) => (Line: l, Discount: i < lineDiscounts.Count ? lineDiscounts[i] : 0m))
            .Where(x => !x.Line.IsGiftCertificate)
            .Select(x => new TaxLineInput(x.Line.ProductId, x.Line.TaxCategoryCode, x.Line.UnitPrice, x.Line.Quantity, x.Discount,
                ItemCode: x.Line.Sku, Description: x.Line.ProductName, ProviderTaxCode: x.Line.ProductTaxCode))
            .ToList();

    private static TaxAddress StoreTaxAddress(Store store) =>
        new(store.CountryCode ?? string.Empty, store.StateProvince, store.PostalCode, store.City, store.AddressLine1, store.AddressLine2);

    /// <summary>
    /// The signed-in customer's tax exemption: flagged exempt = zero tax (AC-TAX-003.3); the tax-exempt reason is
    /// also sent to Avalara as its exemption number (PHP parity), whether or not the flag is set.
    /// </summary>
    private async Task<(TaxExemption? Exemption, string? ExemptionNumber)> LoadTaxExemptionAsync(CancellationToken ct)
    {
        if (_current.UserId is not Guid taxUserId)
            return (null, null);
        var customer = await _db.Customers
            .AsNoTracking()
            .Where(c => c.UserId == taxUserId)
            .Select(c => new { c.IsTaxExempt, c.TaxExemptionCertificate, c.VatId, c.TaxExemptReason })
            .FirstOrDefaultAsync(ct);
        if (customer is null)
            return (null, null);
        var exemption = customer.IsTaxExempt ? new TaxExemption(true, customer.TaxExemptionCertificate, customer.VatId) : null;
        return (exemption, string.IsNullOrWhiteSpace(customer.TaxExemptReason) ? null : customer.TaxExemptReason.Trim());
    }

    /// <summary>Coupon validation + discount evaluation (step 5 of the shared build), for paths that skip shipping.</summary>
    private async Task<(DiscountEvaluationResult Result, string? CouponCode, bool CouponValid)> EvaluateDiscountsAsync(
        Cart cart, List<LineWork> lines, decimal subtotal, string? requestCouponCode, CancellationToken ct)
    {
        var couponCode = FirstNonEmpty(requestCouponCode, cart.AppliedCouponCode);
        var couponValid = false;
        var unlocked = new List<Guid>();
        if (couponCode is not null)
        {
            var validation = await _coupons.ValidateAsync(couponCode, new CouponCheckContext(subtotal, cart.ContactEmail), ct);
            couponValid = validation.IsValid;
            if (validation.IsValid && validation.DiscountId is Guid id)
                unlocked.Add(id);
        }

        var result = await _discounts.EvaluateAsync(
            lines.Select(l => new DiscountCartLine(l.ProductId, l.CategoryIds, l.LineTotal, l.Quantity)).ToList(),
            subtotal, unlocked, ct);
        return (result, couponCode, couponValid);
    }

    /// <summary>
    /// The cart's gift certificate for this total, re-validated (spec: at every step). Returns (null, 0) when
    /// none is applied. A certificate that is no longer redeemable — or one applied to a cart that buys
    /// certificates when that is not allowed — is detached from the cart and reported as "no longer valid".
    /// </summary>
    private async Task<(GiftCertificate? Certificate, decimal ApplyAmount)> ResolveGiftCertificateAsync(
        Cart cart, IReadOnlyList<LineWork> lines, decimal grandTotal, CancellationToken ct)
    {
        if (cart.GiftCertificateId is not Guid gcId || _giftCertificates is null)
            return (null, 0m);

        var gc = await _db.GiftCertificates.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(g => g.Id == gcId, ct);
        var blockedByGcPurchase = lines.Any(l => l.IsGiftCertificate)
            && (_settings is null || !await GiftCertificateSettings.AllowRedeemOnGcPurchaseAsync(_settings, ct));

        if (gc is null || !GiftCertificateRules.IsRedeemable(gc, _clock.UtcNow) || blockedByGcPurchase)
        {
            var tracked = await _db.Carts.FirstOrDefaultAsync(c => c.Id == cart.Id, ct);
            if (tracked is not null)
            {
                tracked.GiftCertificateId = null;
                await _db.SaveChangesAsync(ct);
            }
            cart.GiftCertificateId = null;
            throw new GiftCertificateUnavailableException(
                blockedByGcPurchase ? GiftCertificateRules.GcForGcMessage : GiftCertificateRules.NoLongerValidMessage);
        }

        return (gc, GiftCertificateRules.ApplyAmount(gc.CurrentBalance, grandTotal));
    }

    /// <summary>When the cart buys gift certificates, only methods allowed for that (AllowGiftCertificatePurchase) remain.</summary>
    private async Task<IReadOnlyList<PaymentMethodAvailability>> FilterForGiftCertificatePurchaseAsync(
        IReadOnlyList<PaymentMethodAvailability> methods, IReadOnlyList<LineWork> lines, CancellationToken ct)
    {
        if (!lines.Any(l => l.IsGiftCertificate) || _settings is null)
            return methods;
        var allowed = await GiftCertificateSettings.PurchasePaymentMethodsAsync(_settings, ct);
        return methods.Where(m => allowed.Contains(m.Method)).ToList();
    }

    /// <summary>What the gateway still has to collect: the order total less the gift certificate's share.</summary>
    private static decimal ChargeableAmount(Order order) => Math.Max(0m, order.TotalAmount - order.GiftCertificateAppliedAmount);

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        return null;
    }

    /// <summary>
    /// Enriches the shippable lines with the catalog's shipping data (FFL flag, "Shipping Package Size",
    /// weight / dimensions / freight fields) for the size-based, per-item and LTL rate methods. A variant's
    /// own weight wins over its product's.
    /// </summary>
    private async Task<IReadOnlyList<ShippingRateLine>> BuildShippingRateLinesAsync(
        IReadOnlyList<LineWork> lines, CancellationToken ct)
    {
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await _db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(p => new
            {
                p.Id, p.IsFflRequired, p.Weight, p.Length, p.Width, p.Height,
                p.FreightClass, p.PackageType, p.PackagePieces, p.IsHazardous,
            })
            .ToDictionaryAsync(p => p.Id, ct);

        var sizes = (await _db.ProductSpecificationValues
                .AsNoTracking()
                .Where(v => productIds.Contains(v.ProductId)
                            && v.SpecificationAttributeOption!.SpecificationAttribute!.Name == ShippingCatalog.ShippingPackageSizeAttribute)
                .Select(v => new { v.ProductId, v.SpecificationAttributeOption!.Value })
                .ToListAsync(ct))
            .GroupBy(v => v.ProductId)
            .ToDictionary(g => g.Key, g => g.First().Value);

        var variantIds = lines.Where(l => l.ProductVariantId.HasValue).Select(l => l.ProductVariantId!.Value).Distinct().ToList();
        var variantWeights = variantIds.Count == 0
            ? new Dictionary<Guid, decimal?>()
            : await _db.ProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => v.Weight, ct);

        return lines.Select(l =>
        {
            products.TryGetValue(l.ProductId, out var p);
            decimal? weight = p?.Weight;
            if (l.ProductVariantId is Guid vid && variantWeights.TryGetValue(vid, out var vw) && vw is > 0m)
                weight = vw;
            return new ShippingRateLine(
                l.ProductId, l.Quantity, l.LineTotal,
                IsFfl: p?.IsFflRequired ?? false,
                IsGiftCertificate: l.IsGiftCertificate,
                ShippingSize: sizes.GetValueOrDefault(l.ProductId),
                WeightLb: weight, LengthIn: p?.Length, WidthIn: p?.Width, HeightIn: p?.Height,
                FreightClass: p?.FreightClass, PackageType: p?.PackageType,
                PackagePieces: p?.PackagePieces ?? 1, IsHazardous: p?.IsHazardous ?? false);
        }).ToList();
    }

    /// <summary>A cart line enriched with the catalog data the checkout sequence needs.</summary>
    private sealed record LineWork(
        Guid ProductId,
        Guid? ProductVariantId,
        int Quantity,
        decimal UnitPrice,
        string ProductName,
        string? Sku,
        string? TaxCategoryCode,
        IReadOnlyList<Guid> CategoryIds,
        bool IsInquiryOnly,
        decimal OriginalUnitPrice,
        // The buyer's typed CustomInput values, carried verbatim from the cart line onto the order line.
        string? CustomAttributesJson = null,
        // Gift certificate product line: never taxed; an online one needs no shipping.
        bool IsGiftCertificate = false,
        bool IsOnlineGiftCertificate = false,
        CartItem? Source = null,
        // The product's own tax code (PHP product tax_code), sent to Avalara ahead of the Tax Category.
        string? ProductTaxCode = null)
    {
        public decimal LineTotal => UnitPrice * Quantity;

        /// <summary>The Customer Group saving on this line: (list − charged) × qty, never negative.</summary>
        public decimal DiscountAmount => Math.Max(0m, (OriginalUnitPrice - UnitPrice) * Quantity);
    }

    /// <summary>The full set of computed parts shared between a quote and its placement.</summary>
    private sealed record PricedCheckout(
        Cart Cart,
        List<LineWork> Lines,
        decimal Subtotal,
        RoutingResult Routing,
        Store? Store,
        IReadOnlyList<ShippingRateOption> ShippingOptions,
        ShippingRateOption? SelectedShipping,
        decimal ShippingTotal,
        List<AppliedDiscount> Discounts,
        decimal DiscountTotal,
        TaxBreakdown Tax,
        decimal TaxTotal,
        decimal Total,
        bool GuestOrderingAllowed,
        string? CouponCode,
        bool CouponValid,
        decimal BaseSubtotal = 0m,
        decimal GroupDiscountTotal = 0m,
        string? GroupDiscountName = null,
        bool IsInquiry = false,
        bool IsPickup = false,
        ShipmentPricing? Shipping = null,
        FflShipment? Ffl = null);

    /// <summary>
    /// The FFL shipment of a cart holding FFL-required lines: the selected (eligible) dealer or why there is
    /// none, the options rated to the dealer and the chosen one, and its pricing. <see cref="PricedCheckout.Shipping"/>
    /// then covers only the non-FFL lines (null for an FFL-only cart).
    /// </summary>
    private sealed record FflShipment(
        FflDealer? Dealer,
        string? DealerIssue,
        bool HasNonFflItems,
        IReadOnlyList<ShippingRateOption> Options,
        ShippingRateOption? Selected,
        ShipmentPricing Pricing,
        IReadOnlySet<Guid> ProductIds);

    private static ShippingAddOnQuote? ToAddOnQuote(ShipmentPricing? s) =>
        s is not null && (s.SignatureAvailable || s.InsuranceAvailable)
            ? new ShippingAddOnQuote
            {
                SignatureAvailable = s.SignatureAvailable,
                SignatureFee = s.SignatureFeeOffered,
                SignatureSelected = s.SignatureSelected,
                InsuranceAvailable = s.InsuranceAvailable,
                InsuranceFee = s.InsuranceFeeOffered,
                InsuranceSelected = s.InsuranceSelected,
                DeclaredValue = s.DeclaredValue,
                InsuranceNote = s.InsuranceNote,
                InsuranceScheduleHtml = s.InsuranceScheduleHtml,
            }
            : null;

    /// <summary>
    /// Adds the order lines (flagging the FFL ones) and the frozen shipping rows. For an FFL cart the order-level
    /// method is the FFL shipment's when it is the only one, or "Mixed" when the buyer's items ship too (FFL-74);
    /// each shipment's own method stays on its row.
    /// </summary>
    private async Task AddLinesAndShippingsAsync(Order order, PricedCheckout priced, CancellationToken ct)
    {
        var fflProducts = priced.Ffl?.ProductIds;
        foreach (var line in priced.Lines)
        {
            var orderLine = ToOrderLine(line);
            orderLine.IsFfl = fflProducts is not null && !line.IsOnlineGiftCertificate && fflProducts.Contains(line.ProductId);
            order.Lines.Add(orderLine);
        }

        foreach (var row in await BuildShippingSnapshotsAsync(priced, ct))
        {
            // AV-15: the buyer's shipment records how its address was verified; a directory dealer is never verified (AV-03).
            if (_placementAddressCheck is { } check && row.ShipmentType != OrderShipmentType.Ffl && row.ShipToType == ShipToType.Customer)
            {
                row.AddressVerifyStatus = check.Status;
                row.AddressOverridden = check.Overridden;
            }
            order.Shippings.Add(row);
        }

        if (priced.Ffl is not { } ffl)
            return;

        order.HasFflItems = true;
        if (priced.SelectedShipping is null)
        {
            order.ShippingMethodId = ffl.Selected?.MethodId;
            order.ShippingMethodName = ffl.Selected?.Name;
            order.ShippingCarrier = ffl.Selected?.Carrier;
            order.ShippingWasRecommended = ffl.Selected?.IsRecommended ?? false;
        }
        else
        {
            order.ShippingMethodId = "mixed";
            order.ShippingMethodName = "Mixed";
            order.ShippingCarrier = "Mixed";
            order.ShippingWasRecommended = false;
        }
    }

    /// <summary>
    /// How the delivered shipment was priced: the method price, the add-ons on offer and chosen, and the
    /// facts frozen onto the order's shipping row. Null for pickup, inquiries and carts that ship nothing.
    /// </summary>
    private sealed record ShipmentPricing(
        decimal MethodPrice,
        bool SignatureAvailable,
        decimal SignatureFeeOffered,
        bool SignatureSelected,
        decimal SignatureFee,
        bool InsuranceAvailable,
        decimal InsuranceFeeOffered,
        bool InsuranceSelected,
        decimal InsuranceFee,
        decimal DeclaredValue,
        int ItemCount,
        decimal? WeightLb,
        bool ContainsFfl,
        int RulesVersion,
        string InsuranceNote = "",
        string InsuranceScheduleHtml = "")
    {
        public decimal ShippingTotal => MethodPrice + SignatureFee + InsuranceFee;
    }

    /// <summary>Prices the shipment's add-ons for the selected method (no method selected = nothing to add to).</summary>
    private static ShipmentPricing PriceShipment(
        ShippingRuleSettings rules, ShippingRateOption? selected, IReadOnlyList<ShippingRateLine> lines, ShippingAddOnSelection? addOns)
    {
        var shipped = lines.Where(l => !l.IsGiftCertificate).ToList();
        var declaredValue = decimal.Round(shipped.Sum(l => l.LineTotal), 2);
        var hasMethod = selected is not null;

        var signatureAvailable = hasMethod && rules.SignatureEnabled;
        var insuranceAvailable = hasMethod && rules.InsuranceEnabled;
        var insuranceOffered = insuranceAvailable
            ? ShippingRulesEngine.InsuranceFee(declaredValue, ShippingRulesEngine.ParseBands(rules.InsuranceBandsJson), rules.InsuranceExcessFeePer100)
            : 0m;
        var signature = signatureAvailable && addOns?.RequireSignature == true;
        var insurance = insuranceAvailable && addOns?.Insurance == true;

        decimal? weight = shipped.Count > 0 && shipped.All(l => l.WeightLb is > 0m)
            ? shipped.Sum(l => l.WeightLb!.Value * l.Quantity)
            : null;

        return new ShipmentPricing(
            MethodPrice: selected?.Rate ?? 0m,
            SignatureAvailable: signatureAvailable,
            SignatureFeeOffered: signatureAvailable ? rules.SignatureFee : 0m,
            SignatureSelected: signature,
            SignatureFee: signature ? rules.SignatureFee : 0m,
            InsuranceAvailable: insuranceAvailable,
            InsuranceFeeOffered: insuranceOffered,
            InsuranceSelected: insurance,
            InsuranceFee: insurance ? insuranceOffered : 0m,
            DeclaredValue: declaredValue,
            ItemCount: shipped.Sum(l => l.Quantity),
            WeightLb: weight,
            ContainsFfl: lines.Any(l => l.IsFfl),
            RulesVersion: rules.Version,
            InsuranceNote: insuranceAvailable ? ShippingRulesEngine.InsuranceNote(rules) : string.Empty,
            InsuranceScheduleHtml: insuranceAvailable ? ShippingRulesEngine.InsuranceScheduleHtml(rules) : string.Empty);
    }

    /// <summary>
    /// Runs the destination rules for the shippable lines (SR-90..94). Product flags come from the migrated
    /// PHP spec attributes; the restricted-state exemption from the signed-in customer.
    /// </summary>
    private async Task EnsureDestinationAllowedAsync(
        ShippingRuleSettings rules, CheckoutAddress shipTo, IReadOnlyList<ShippingRateLine> lines, CancellationToken ct)
    {
        var refusal = await DestinationRefusalAsync(rules, shipTo, lines, ct);
        if (refusal is not null)
            throw new ConflictException(refusal);
    }

    /// <summary>The destination rule the address breaks for these lines, as a buyer-facing message; null when allowed.</summary>
    private async Task<string?> DestinationRefusalAsync(
        ShippingRuleSettings rules, CheckoutAddress shipTo, IReadOnlyList<ShippingRateLine> lines, CancellationToken ct)
    {
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var flags = await _db.ProductSpecificationValues
            .AsNoTracking()
            .Where(v => productIds.Contains(v.ProductId)
                        && (v.SpecificationAttributeOption!.SpecificationAttribute!.Name == ShippingRulesEngine.InternationalAttribute
                            || v.SpecificationAttributeOption!.SpecificationAttribute!.Name == ShippingRulesEngine.StateRestrictedAttribute))
            .Select(v => new { Attribute = v.SpecificationAttributeOption!.SpecificationAttribute!.Name, v.SpecificationAttributeOption!.Value })
            .ToListAsync(ct);

        var internationalBlocked = flags.Any(f =>
            f.Attribute == ShippingRulesEngine.InternationalAttribute && string.Equals(f.Value?.Trim(), "No", StringComparison.OrdinalIgnoreCase));
        var stateRestricted = flags.Any(f =>
            f.Attribute == ShippingRulesEngine.StateRestrictedAttribute && string.Equals(f.Value?.Trim(), "Yes", StringComparison.OrdinalIgnoreCase));

        var exempt = false;
        if (stateRestricted && _current.UserId is Guid userId)
            exempt = await _db.Customers.AsNoTracking()
                .Where(c => c.UserId == userId)
                .Select(c => c.IsShippingRestrictionExempt)
                .FirstOrDefaultAsync(ct);

        return ShippingRulesEngine.CheckDestination(rules, new DestinationCheckInput(
            shipTo.CountryCode, shipTo.Region, shipTo.Line1, shipTo.Line2, internationalBlocked, stateRestricted, exempt));
    }

    /// <summary>
    /// The order's shipping row (section 3 / 8 of the order-placement requirements): what the buyer chose and
    /// paid for this shipment, copied from the priced checkout and never re-rated.
    /// </summary>
    private async Task<IReadOnlyList<OrderShipping>> BuildShippingSnapshotsAsync(PricedCheckout priced, CancellationToken ct)
    {
        var selected = priced.SelectedShipping;
        var s = priced.Shipping;

        // FFL cart (FFL-80, as one order): the buyer's items ship to the buyer, the firearms to the dealer.
        if (!priced.IsPickup && priced.Ffl is { } ffl)
        {
            var rows = new List<OrderShipping>();
            if (selected is not null && s is not null)
                rows.Add(await BuildCarrierRowAsync(selected, s, OrderShipmentType.NonFfl, ct));

            // Placement refuses an FFL cart without an eligible dealer and a rated method, so both are set here.
            var fflRow = await BuildCarrierRowAsync(ffl.Selected!, ffl.Pricing, OrderShipmentType.Ffl, ct);
            FflDirectory.ApplyToShipping(fflRow, ffl.Dealer!, FflDealerSource.Directory);
            fflRow.ContainsFflItems = true;
            rows.Add(fflRow);
            return rows;
        }

        return new[] { await BuildShippingSnapshotAsync(priced, ct) };
    }

    private async Task<OrderShipping> BuildShippingSnapshotAsync(PricedCheckout priced, CancellationToken ct)
    {
        var selected = priced.SelectedShipping;
        var s = priced.Shipping;

        if (priced.IsPickup)
            return new OrderShipping
            {
                ShipToType = ShipToType.StorePickup,
                MethodId = selected?.MethodId ?? "pickup",
                MethodName = "pickup",
                DisplayName = selected?.Name ?? "Pickup in store",
                Carrier = selected?.Carrier ?? "Pickup",
                MethodPrice = priced.ShippingTotal - (selected?.HandlingFee ?? 0m),
                HandlingFee = selected?.HandlingFee ?? 0m,
                ShippingTotal = priced.ShippingTotal,
                DeclaredValue = decimal.Round(priced.Lines.Sum(l => l.LineTotal), 2),
                ItemCount = priced.Lines.Where(l => !l.IsGiftCertificate).Sum(l => l.Quantity),
            };

        // A cart of emailed gift certificates ships nothing (OP-53).
        if (selected is null || s is null)
            return new OrderShipping
            {
                MethodId = "no_shipping",
                MethodName = "no_shipping",
                DisplayName = "No Shipment Required",
                Carrier = "None",
                DeclaredValue = 0m,
            };

        return await BuildCarrierRowAsync(selected, s, OrderShipmentType.Combined, ct);
    }

    /// <summary>One delivered shipment's row: the chosen method, its price and add-ons, frozen at placement.</summary>
    private async Task<OrderShipping> BuildCarrierRowAsync(
        ShippingRateOption selected, ShipmentPricing s, OrderShipmentType shipmentType, CancellationToken ct)
    {
        // OP-14: the internal method code. A custom method's id is its row id, so store its calculation type;
        // a carrier option's id is already the carrier's service code.
        var methodName = selected.MethodId;
        if (selected.Carrier == "Custom" && Guid.TryParse(selected.MethodId, out var methodId))
        {
            var type = await _db.ShippingMethods.IgnoreQueryFilters().AsNoTracking()
                .Where(m => m.Id == methodId)
                .Select(m => (ShippingMethodType?)m.MethodType)
                .FirstOrDefaultAsync(ct);
            if (type is not null) methodName = type.Value.ToString();
        }

        return new OrderShipping
        {
            ShipmentType = shipmentType,
            ShipToType = ShipToType.Customer,
            MethodId = selected.MethodId,
            MethodName = methodName,
            DisplayName = selected.Name,
            Carrier = selected.Carrier,
            // The quoted rate already includes the method's handling fee (AD-04); store the two apart so
            // MethodPrice + HandlingFee + add-ons = ShippingTotal, as the legacy order showed them.
            MethodPrice = s.MethodPrice - selected.HandlingFee,
            HandlingFee = selected.HandlingFee,
            SignatureRequired = s.SignatureSelected,
            SignatureFee = s.SignatureFee,
            InsuranceSelected = s.InsuranceSelected,
            InsuranceFee = s.InsuranceFee,
            DeclaredValue = s.DeclaredValue,
            ShippingTotal = s.ShippingTotal,
            EstimatedDeliveryDays = selected.EstimatedDeliveryDays,
            WasRecommended = selected.IsRecommended,
            ItemCount = s.ItemCount,
            WeightLb = s.WeightLb,
            ContainsFflItems = s.ContainsFfl,
            RulesVersion = s.RulesVersion,
        };
    }
}
