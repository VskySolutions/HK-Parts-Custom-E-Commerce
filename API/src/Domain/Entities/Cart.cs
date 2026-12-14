using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A shopping cart owned by an authenticated customer or an anonymous session (REQ-CHK-001).
/// Persisted so a registered buyer's cart is restored on return (AC-CHK-001.4).
/// </summary>
public class Cart : AuditableEntity, ISoftDeletable
{
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    /// <summary>Anonymous session identifier for guest carts (null once associated with a customer).</summary>
    public string? SessionId { get; set; }

    public string? AppliedCouponCode { get; set; }

    /// <summary>The referral program whose URL this cart's visitor last came through (PHP <c>ecomm_quote.referral_link_id</c>);
    /// copied onto the order at placement.</summary>
    public Guid? ReferralLinkId { get; set; }

    /// <summary>Followup Emails: set when the buyer came back through an abandoned-cart email link (PHP
    /// <c>ecomm_quote.followup_rule_id</c>); copied onto the order at placement.</summary>
    public Guid? FollowupRuleId { get; set; }

    /// <summary>Loyalty points staged for redemption at checkout, and the discount they buy (WO-27). Spent
    /// only at order placement — like a coupon, applying does not deduct the balance.</summary>
    public int PointsApplied { get; set; }
    public decimal PointsDiscountAmount { get; set; }

    /// <summary>The gift certificate applied to this cart (one per cart); re-validated at every step.</summary>
    public Guid? GiftCertificateId { get; set; }

    public string CurrencyCode { get; set; } = "USD";
    public bool IsCheckedOut { get; set; }

    /// <summary>
    /// Set while an order is being placed from this cart and cleared when placement returns (OP-56). A second
    /// Place request inside the window is refused, so a double-submitted payment form cannot charge twice or
    /// create two orders. It expires on its own, so a crashed request cannot lock the cart for good.
    /// </summary>
    public DateTime? PlacementLockUntilUtc { get; set; }

    /// <summary>
    /// Last time the buyer was active on the checkout (every quote and placement refreshes it). Placement is
    /// refused once it is older than the checkout session timeout (CK-01 / CK-02). Null = never quoted.
    /// </summary>
    public DateTime? LastCheckoutActivityUtc { get; set; }

    /// <summary>
    /// The FFL dealer the buyer picked for the cart's firearms (FFL-41/52), by directory key. Only the key is
    /// kept: the dealer's address is read from the directory on every quote and again at placement, so a
    /// browser can never supply the ship-to address.
    /// </summary>
    public string? FflDealerKey { get; set; }

    /// <summary>
    /// Address verification of the buyer's ship-to (docs/shipstation-verification-requirements.md AV-06/13):
    /// the hash of the address last verified, its outcome, and whether the buyer chose to keep their own
    /// version over the provider's suggestion. A different ship-to at placement is verified again.
    /// </summary>
    public string? ShipToAddressHash { get; set; }
    public Enums.AddressVerificationStatus? ShipToVerifyStatus { get; set; }
    public bool ShipToAddressOverridden { get; set; }

    /// <summary>When a recovery email was sent for this abandoned cart; null = not yet notified (WO-31).</summary>
    public DateTime? AbandonmentNotifiedOnUtc { get; set; }

    /// <summary>
    /// Guest checkout A-43: the email a guest typed at checkout (captured on quote), so Abandoned Carts can show who
    /// to follow up with. Null for customer carts (the account has the email) and before the guest typed one.
    /// </summary>
    public string? ContactEmail { get; set; }

    /// <summary>A-43 / N-06: the guest ticked "Email me news and offers"; only then may a recovery email be sent.</summary>
    public bool MarketingOptIn { get; set; }

    public bool Deleted { get; set; }
    public DateTime? DeletedOnUtc { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

/// <summary>A line in a <see cref="Cart"/> with the unit price snapshotted when added (AC-CHK-001.1).</summary>
public class CartItem : AuditableEntity
{
    public Guid CartId { get; set; }
    public Cart? Cart { get; set; }

    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// The values the buyer typed into the product's CustomInput attributes, as a JSON array of
    /// { attributeId, name, value } (null when the product has none). Two lines for the same
    /// product/variant only merge when these match, so a second engraving is its own line.
    /// Read and written through <c>CustomAttributes</c> in Application.Common.Models.
    /// </summary>
    public string? CustomAttributesJson { get; set; }

    // Gift certificate purchase details (online certificates only).
    public string? GcSenderName { get; set; }
    public string? GcSenderEmail { get; set; }
    public string? GcRecipientName { get; set; }
    public string? GcRecipientEmail { get; set; }
    public string? GcMessage { get; set; }
}
