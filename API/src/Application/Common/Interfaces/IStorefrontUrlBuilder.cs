namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Builds public storefront links for outbound customer emails (verification, password reset) from
/// configuration, so links resolve correctly in every environment instead of a hard-coded localhost URL.
/// </summary>
public interface IStorefrontUrlBuilder
{
    string EmailVerificationUrl(string token);
    string PasswordResetUrl(string token);

    /// <summary>Admin/staff-facing password-reset link, targeting the admin SPA's <c>/auth/reset-password</c> route.</summary>
    string AdminPasswordResetUrl(string token);

    /// <summary>Guest checkout U-61: the read-only order page opened by a signed guest order token.</summary>
    string GuestOrderUrl(string token);

    /// <summary>Guest checkout U-60: the order lookup form (order number + email or ZIP).</summary>
    string GuestOrderLookupUrl();

    /// <summary>The public product page, by slug (or id when the product has no slug).</summary>
    string ProductUrl(string idOrSlug);

    /// <summary>Any storefront page by its path (e.g. "/shop/cart/restore?token=…"). Fakes may return the path as is.</summary>
    string PageUrl(string path) => path;
}
