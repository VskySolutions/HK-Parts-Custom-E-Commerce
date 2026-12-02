using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// A storefront form submission the spam filter blocked (Tools → Spam Filter). Ported from the PHP
/// spam-protect package's <c>spam_protect_data</c> table: IP, email, form type and the posted content as JSON.
/// </summary>
public class SpamLogEntry : BaseEntity
{
    public string? IpAddress { get; set; }
    public string? Email { get; set; }

    /// <summary>contact-us | register | checkout-register | review | question …</summary>
    public string FormType { get; set; } = string.Empty;

    /// <summary>Why it was blocked: akismet | duplicate.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>The submitted fields as JSON (passwords never included).</summary>
    public string ContentJson { get; set; } = "{}";

    public DateTime CreatedOnUtc { get; set; }
}
