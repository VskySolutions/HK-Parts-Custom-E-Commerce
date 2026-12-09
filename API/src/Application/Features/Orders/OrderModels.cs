using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>Full view of an order including its line items and (transiently) the routing chain.</summary>
public class OrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    /// <summary>Set when the order was imported from eBay ("eBay Order Number").</summary>
    public string? EbayOrderId { get; set; }
    public string? EbayBuyerMessage { get; set; }
    /// <summary>The gift certificate that paid part (or all) of this order.</summary>
    public Guid? GiftCertificateId { get; set; }
    public string? GiftCertificateCode { get; set; }
    public decimal GiftCertificateAppliedAmount { get; set; }
    /// <summary>Certificates this order purchased (admin view: staff mail physical cards).</summary>
    public List<GiftCertificates.IssuedGiftCertificateDto> IssuedGiftCertificates { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }

    /// <summary>Guest checkout A-21: placed through guest checkout (stays true after the order is moved to an account).</summary>
    public bool IsGuest { get; set; }
    public Guid? GuestId { get; set; }

    /// <summary>Guest checkout U-63: the buyer asked to cancel (staff decide); null when not requested.</summary>
    public DateTime? CancelRequestedOnUtc { get; set; }
    public string? CancelRequestReason { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? CountryCode { get; set; }
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? StateProvince { get; set; }

    /// <summary>The bill-to address confirmed at checkout; null for older orders, inquiries and imports, or when not Include()d.</summary>
    public OrderAddressDto? BillingAddress { get; set; }
    public Guid? AssignedStoreId { get; set; }
    /// <summary>Name of the fulfilling store — only populated when <c>AssignedStore</c> is Include()d.</summary>
    public string? AssignedStoreName { get; set; }
    /// <summary>True when fulfilled by pickup-in-store rather than carrier delivery.</summary>
    public bool IsPickup { get; set; }

    /// <summary>The order has an FFL shipment to a licensed dealer (FFL-90/91).</summary>
    public bool HasFflItems { get; set; }
    public DateTime PlacedOnUtc { get; set; }
    public DateTime? RoutedOnUtc { get; set; }
    public DateTime? ShippedOnUtc { get; set; }
    public DateTime? DeliveredOnUtc { get; set; }

    // Money breakdown, snapshotted at placement.
    public string CurrencyCode { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }

    /// <summary>Total Customer Group saving across the lines (Σ line DiscountAmount); 0 when none. The
    /// <see cref="Subtotal"/> is already net of it — surfaced so the breakdown can itemize it against the
    /// list-price subtotal (<see cref="Subtotal"/> + this).</summary>
    public decimal GroupDiscountTotal { get; set; }

    public decimal ShippingTotal { get; set; }
    public decimal TaxTotal { get; set; }
    /// <summary>Tax handed back by refunds/returns that left the totals unchanged.</summary>
    public decimal TaxRefundedTotal { get; set; }

    /// <summary>Payment-gateway transaction fee added to the order (% applied + resulting amount); 0 when none. Included in <see cref="TotalAmount"/>.</summary>
    public decimal PaymentFeePercent { get; set; }
    public decimal PaymentFeeTotal { get; set; }

    public decimal TotalAmount { get; set; }
    public string? AppliedCouponCode { get; set; }

    /// <summary>The buyer's customer group when the order was placed (snapshot).</summary>
    public Guid? CustomerGroupId { get; set; }
    public string? CustomerGroupName { get; set; }

    /// <summary>Order-level payment rollup (Pending/Authorized/Captured/Refunded/…).</summary>
    public string PaymentStatus { get; set; } = string.Empty;

    /// <summary>The gateway used to pay (e.g. PayPal, Stripe, CashOnDelivery); null when no payment exists yet
    /// or the payments were not loaded. Populated from the order's most recent payment record.</summary>
    public string? PaymentMethod { get; set; }

    /// <summary>The gateway transaction id of the settled payment (for the buyer's records); null until a
    /// payment carries one, or when payments were not loaded.</summary>
    public string? PaymentTransactionId { get; set; }

    // Shipping selection + fulfilment tracking.
    public string? ShippingMethodName { get; set; }
    public string? ShippingCarrier { get; set; }
    public string? TrackingNumber { get; set; }

    /// <summary>The shipping settings frozen at placement, one per shipment. Empty when not Include()d or for legacy orders.</summary>
    public List<OrderShippingDto> Shippings { get; set; } = new();
    /// <summary>Order Attributes answered at checkout (empty when none, or not Include()d).</summary>
    public List<OrderAttributeValueDto> AttributeValues { get; set; } = new();

    /// <summary>Set when the flat-rate tax fallback was applied and the order needs manual tax review.</summary>
    public bool TaxFlaggedForReview { get; set; }
    /// <summary>Provider calculation reference captured at placement (e.g. Stripe Tax calculation id).</summary>
    public string? TaxProviderCalculationRef { get; set; }

    public List<OrderLineItemDto> Lines { get; set; } = new();

    /// <summary>The routing evaluation chain — only populated on the response immediately after (re)routing.</summary>
    public List<StoreEvaluation>? RoutingChain { get; set; }

    public static OrderDto From(Order o) => new()
    {
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        EbayOrderId = o.EbayOrderId,
        EbayBuyerMessage = o.EbayBuyerMessage,
        GiftCertificateId = o.GiftCertificateId,
        GiftCertificateCode = o.GiftCertificateCode,
        GiftCertificateAppliedAmount = o.GiftCertificateAppliedAmount,
        Status = o.Status.ToString(),
        CustomerId = o.CustomerId,
        IsGuest = !o.IsInquiry && (o.GuestId != null || (o.CustomerId == null && o.EbayOrderId == null)),
        GuestId = o.GuestId,
        CancelRequestedOnUtc = o.CancelRequestedOnUtc,
        CancelRequestReason = o.CancelRequestReason,
        ContactName = o.ContactName,
        ContactEmail = o.ContactEmail,
        ContactPhone = o.ContactPhone,
        Latitude = o.Latitude,
        Longitude = o.Longitude,
        CountryCode = o.CountryCode,
        Region = o.Region,
        PostalCode = o.PostalCode,
        AddressLine1 = o.AddressLine1,
        AddressLine2 = o.AddressLine2,
        Landmark = o.Landmark,
        City = o.City,
        StateProvince = o.StateProvince,
        BillingAddress = o.BillingAddress is null ? null : OrderAddressDto.From(o.BillingAddress),
        AssignedStoreId = o.AssignedStoreId,
        AssignedStoreName = o.AssignedStore?.Name,
        IsPickup = o.IsPickup,
        HasFflItems = o.HasFflItems,
        PlacedOnUtc = o.PlacedOnUtc,
        RoutedOnUtc = o.RoutedOnUtc,
        ShippedOnUtc = o.ShippedOnUtc,
        DeliveredOnUtc = o.DeliveredOnUtc,
        CurrencyCode = o.CurrencyCode,
        Subtotal = o.Subtotal,
        DiscountTotal = o.DiscountTotal,
        GroupDiscountTotal = o.Lines.Sum(l => l.DiscountAmount),
        ShippingTotal = o.ShippingTotal,
        TaxTotal = o.TaxTotal,
        TaxRefundedTotal = o.TaxRefundedTotal,
        PaymentFeePercent = o.PaymentFeePercent,
        PaymentFeeTotal = o.PaymentFeeTotal,
        TotalAmount = o.TotalAmount,
        AppliedCouponCode = o.AppliedCouponCode,
        CustomerGroupId = o.CustomerGroupId,
        CustomerGroupName = o.CustomerGroupName,
        PaymentStatus = o.PaymentStatus.ToString(),
        // The latest payment's method — null when payments were not Include()d (a safe no-op for callers
        // that do not load them, e.g. the admin list) or none exists yet.
        PaymentMethod = o.Payments.OrderByDescending(p => p.CreatedOnUtc).FirstOrDefault()?.Method.ToString(),
        // The most recent payment that carries a gateway transaction id (the settled one).
        PaymentTransactionId = o.Payments
            .OrderByDescending(p => p.CreatedOnUtc)
            .FirstOrDefault(p => !string.IsNullOrEmpty(p.TransactionId))?.TransactionId,
        ShippingMethodName = o.ShippingMethodName,
        ShippingCarrier = o.ShippingCarrier,
        TrackingNumber = o.TrackingNumber,
        TaxFlaggedForReview = o.TaxFlaggedForReview,
        TaxProviderCalculationRef = o.TaxProviderCalculationRef,
        Lines = o.Lines.Select(OrderLineItemDto.From).ToList(),
        Shippings = o.Shippings.OrderBy(s => s.ShipmentType).Select(OrderShippingDto.From).ToList(),
        AttributeValues = o.AttributeValues.OrderBy(v => v.Name).Select(OrderAttributeValueDto.From).ToList(),
    };
}

/// <summary>One shipment's shipping settings as frozen onto the order at placement.</summary>
public class OrderShippingDto
{
    public string ShipmentType { get; set; } = string.Empty;
    public string ShipToType { get; set; } = string.Empty;
    public string? MethodId { get; set; }
    public string? MethodName { get; set; }
    public string? DisplayName { get; set; }
    public string? Carrier { get; set; }
    public decimal MethodPrice { get; set; }
    public decimal HandlingFee { get; set; }
    public bool SignatureRequired { get; set; }
    public decimal SignatureFee { get; set; }
    public bool InsuranceSelected { get; set; }
    public decimal InsuranceFee { get; set; }
    public decimal DeclaredValue { get; set; }
    public decimal ShippingTotal { get; set; }
    public int? EstimatedDeliveryDays { get; set; }
    public bool WasRecommended { get; set; }
    public int ItemCount { get; set; }
    public decimal? WeightLb { get; set; }
    public bool ContainsFflItems { get; set; }
    public string? FflDealerName { get; set; }
    public string? FflNumber { get; set; }
    public string? FflDealerKey { get; set; }
    public string? FflDealerStreet { get; set; }
    public string? FflDealerCity { get; set; }
    public string? FflDealerState { get; set; }
    public string? FflDealerZip { get; set; }
    public string? FflDealerPhone { get; set; }
    public string? FflSource { get; set; }
    public int RulesVersion { get; set; }

    /// <summary>How the ship-to was verified at placement (AV-15): null/NotChecked, Valid, Suggested, Unavailable…</summary>
    public string? AddressVerifyStatus { get; set; }

    /// <summary>The buyer kept their own address over the provider's suggestion.</summary>
    public bool AddressOverridden { get; set; }

    public static OrderShippingDto From(OrderShipping s) => new()
    {
        ShipmentType = s.ShipmentType.ToString(),
        ShipToType = s.ShipToType.ToString(),
        MethodId = s.MethodId,
        MethodName = s.MethodName,
        DisplayName = s.DisplayName,
        Carrier = s.Carrier,
        MethodPrice = s.MethodPrice,
        HandlingFee = s.HandlingFee,
        SignatureRequired = s.SignatureRequired,
        SignatureFee = s.SignatureFee,
        InsuranceSelected = s.InsuranceSelected,
        InsuranceFee = s.InsuranceFee,
        DeclaredValue = s.DeclaredValue,
        ShippingTotal = s.ShippingTotal,
        EstimatedDeliveryDays = s.EstimatedDeliveryDays,
        WasRecommended = s.WasRecommended,
        ItemCount = s.ItemCount,
        WeightLb = s.WeightLb,
        ContainsFflItems = s.ContainsFflItems,
        FflDealerName = s.FflDealerName,
        FflNumber = s.FflNumber,
        FflDealerKey = s.FflDealerKey,
        FflDealerStreet = s.FflDealerStreet,
        FflDealerCity = s.FflDealerCity,
        FflDealerState = s.FflDealerState,
        FflDealerZip = s.FflDealerZip,
        FflDealerPhone = s.FflDealerPhone,
        FflSource = s.FflSource?.ToString(),
        RulesVersion = s.RulesVersion,
        AddressVerifyStatus = s.AddressVerifyStatus?.ToString(),
        AddressOverridden = s.AddressOverridden,
    };
}

/// <summary>A single order line with catalog values snapshotted at placement time.</summary>
public class OrderLineItemDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Whether the line's product is still viewable on the storefront (exists and is published). Defaults to
    /// <c>false</c> (fail-closed) and is set by the callers that resolve it, so a storefront link is only ever
    /// offered when the product page would actually load. The order snapshots name/price, so the line still
    /// renders regardless.
    /// </summary>
    public bool ProductAvailable { get; set; }

    /// <summary>The list (pre-discount) unit price; equals <see cref="UnitPrice"/> when no group discount applied.</summary>
    public decimal OriginalUnitPrice { get; set; }

    /// <summary>The Customer Group saving on this line; 0 when none.</summary>
    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    /// <summary>The line ships to the FFL dealer.</summary>
    public bool IsFfl { get; set; }

    /// <summary>The line was refunded (or every unit credited): it can't be refunded or shipped again.</summary>
    public bool IsRefunded { get; set; }

    /// <summary>The values the buyer typed into the product's CustomInput attributes, as snapshotted at placement.</summary>
    public List<CustomAttributeSelection> CustomAttributes { get; set; } = new();

    public static OrderLineItemDto From(OrderLineItem l) => new()
    {
        Id = l.Id,
        ProductId = l.ProductId,
        ProductVariantId = l.ProductVariantId,
        ProductName = l.ProductName,
        Sku = l.Sku,
        Quantity = l.Quantity,
        UnitPrice = l.UnitPrice,
        OriginalUnitPrice = l.OriginalUnitPrice,
        DiscountAmount = l.DiscountAmount,
        LineTotal = l.LineTotal,
        IsFfl = l.IsFfl,
        IsRefunded = OrderRefundState.IsLineRefunded(l),
        CustomAttributes = Common.Models.CustomAttributes.Parse(l.CustomAttributesJson),
    };
}

/// <summary>Condensed order row for the store order queue and the admin order list.</summary>
public class OrderSummaryDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string? EbayOrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public DateTime PlacedOnUtc { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>Number of distinct line items on the order.</summary>
    public int ItemCount { get; set; }

    /// <summary>FFL-90: shown as "FFL Required" in the order list.</summary>
    public bool HasFflItems { get; set; }

    /// <summary>Guest checkout U-63: the buyer asked to cancel; shown as a badge in the order list.</summary>
    public bool CancelRequested { get; set; }

    /// <summary>Guest checkout A-20: shown as a "Guest" badge in the order list.</summary>
    public bool IsGuest { get; set; }

    /// <summary>The buyer's customer group when the order was placed (PHP order list column / filter).</summary>
    public string? CustomerGroupName { get; set; }

    public static OrderSummaryDto From(Order o) => new()
    {
        HasFflItems = o.HasFflItems,
        IsGuest = o.GuestId != null || (o.CustomerId == null && o.EbayOrderId == null),
        CancelRequested = o.CancelRequestedOnUtc != null && o.Status != Domain.Enums.OrderStatus.Cancelled,
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        EbayOrderId = o.EbayOrderId,
        Status = o.Status.ToString(),
        ContactName = o.ContactName,
        PlacedOnUtc = o.PlacedOnUtc,
        TotalAmount = o.TotalAmount,
        ItemCount = o.Lines.Count,
        CustomerGroupName = o.CustomerGroupName,
    };
}

/// <summary>A postal address attached to an order (the checkout bill-to).</summary>
public class OrderAddressDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Landmark { get; set; }
    public string? City { get; set; }
    public string? StateProvince { get; set; }
    public string? PostalCode { get; set; }
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }

    public static OrderAddressDto From(Address a) => new()
    {
        FirstName = a.FirstName,
        LastName = a.LastName,
        AddressLine1 = a.AddressLine1,
        AddressLine2 = a.AddressLine2,
        Landmark = a.Landmark,
        City = a.City,
        StateProvince = a.StateProvince,
        PostalCode = a.PostalCode,
        CountryCode = a.CountryCode,
        PhoneNumber = a.PhoneNumber,
    };
}
