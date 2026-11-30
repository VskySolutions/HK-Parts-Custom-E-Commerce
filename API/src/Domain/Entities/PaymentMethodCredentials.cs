using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// The payment-method settings every PHP payment method row carries (display name, sort, min / max order amount,
/// customer groups, default order status, transaction type), next to the gateway's own credentials.
/// </summary>
public abstract class PaymentMethodCredentialBase : IntegrationCredentialBase
{
    /// <summary>What the buyer sees at checkout; null = the storefront's default label.</summary>
    public string? DisplayName { get; set; }

    /// <summary>"AuthCapture" (PHP "Checkout": charge now) or "AuthOnly" (PHP "Delayed": hold, capture later).</summary>
    public string? TransactionType { get; set; }

    public decimal? MinOrderAmount { get; set; }
    public decimal? MaxOrderAmount { get; set; }

    /// <summary>Comma-separated customer-group ids allowed to use the method. Null/empty = everyone, guests included.</summary>
    public string? AllowedCustomerGroupIds { get; set; }

    /// <summary>Order status after an approved payment: "Pending" (default) or "Processing".</summary>
    public string? DefaultOrderStatus { get; set; }

    /// <summary>Position among the payment methods at checkout: lower shows first.</summary>
    public int SortOrder { get; set; }

    /// <summary>All the fields the gateway needs are present, so the method can be offered.</summary>
    public abstract bool IsConfigured { get; }

    protected static bool Has(params string?[] values) => values.All(v => !string.IsNullOrWhiteSpace(v));
}

/// <summary>Purchase order (PHP "po"): no gateway, the buyer enters a PO number and pays later. Table <c>Credentials_PurchaseOrder</c>.</summary>
public class PurchaseOrderCredential : PaymentMethodCredentialBase
{
    public override bool IsConfigured => true;
}

/// <summary>Affirm financing (table <c>Credentials_Affirm</c>).</summary>
public class AffirmCredential : PaymentMethodCredentialBase
{
    public string? PublicKey { get; set; }
    [Encrypted] public string? PrivateKey { get; set; }
    /// <summary>https://sandbox.affirm.com or https://api.affirm.com; empty = picked from the environment.</summary>
    public string? BaseUrl { get; set; }
    /// <summary>affirm.js for the environment; empty = picked from the environment.</summary>
    public string? JsUrl { get; set; }
    /// <summary>Where Affirm returns the buyer; empty = the storefront checkout page.</summary>
    public string? ConfirmationUrl { get; set; }
    public string? CancelUrl { get; set; }
    /// <summary>"Store Display Name" shown by Affirm.</summary>
    public string? MerchantName { get; set; }

    public override bool IsConfigured => Has(PublicKey, PrivateKey);
}

/// <summary>Hosted PCI card gateway (table <c>Credentials_HostedPci</c>).</summary>
public class HostedPciCredential : PaymentMethodCredentialBase
{
    public string? ApiUser { get; set; }
    [Encrypted] public string? ApiPassword { get; set; }
    public string? BaseUrl { get; set; }
    public string? SiteId { get; set; }
    public string? Location { get; set; }
    public string? PaymentProfile { get; set; }
    /// <summary>Comma-separated card types offered; null = all.</summary>
    public string? AcceptedCardTypes { get; set; }

    public override bool IsConfigured => Has(ApiUser, ApiPassword, BaseUrl, SiteId, Location, PaymentProfile);
}

/// <summary>FortisPay hosted pay form (table <c>Credentials_FortisPay</c>).</summary>
public class FortisPayCredential : PaymentMethodCredentialBase
{
    public string? LocationId { get; set; }
    public string? DeveloperId { get; set; }
    public string? UserId { get; set; }
    [Encrypted] public string? ApiKey { get; set; }
    [Encrypted] public string? HashKey { get; set; }
    public string? BaseUrl { get; set; }
    public string? StylesheetUrl { get; set; }

    public override bool IsConfigured => Has(LocationId, DeveloperId, UserId, ApiKey, HashKey, BaseUrl);
}

/// <summary>CardPointe (CardConnect) card gateway (table <c>Credentials_CardPointe</c>).</summary>
public class CardPointeCredential : PaymentMethodCredentialBase
{
    public string? ApiUsername { get; set; }
    [Encrypted] public string? ApiPassword { get; set; }
    public string? MerchantId { get; set; }
    /// <summary>The site name in the host, e.g. "fts": https://{site}.cardconnect.com ({site}-uat in sandbox).</summary>
    public string? Site { get; set; }
    /// <summary>CSS for the hosted card field.</summary>
    public string? CustomCss { get; set; }
    public bool LoggingEnabled { get; set; }

    /// <summary>The CardPointe host of this row's environment (PHP "Mode").</summary>
    public string Host => $"https://{Site?.Trim()}{(IsProduction ? string.Empty : "-uat")}.cardconnect.com";

    public override bool IsConfigured => Has(ApiUsername, ApiPassword, MerchantId, Site);
}
