namespace HKPartsEcommerce.Application.Common.Interfaces;

/// <summary>
/// Signed, time-limited links in Followup Emails: "cart" (restore an abandoned cart, PHP
/// <c>/abandoned-cart/{encCartToken}/{rule_id}</c>) and "review" (review the items of an order, PHP the encrypted
/// order id posted by the review email). The token carries the entity id and the rule that sent it.
/// </summary>
public interface IFollowupLinkTokenService
{
    string Generate(string kind, Guid entityId, Guid? ruleId, TimeSpan lifetime);

    bool TryValidate(string? token, string kind, out Guid entityId, out Guid? ruleId);
}
