using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>What a followup rule reacts to (PHP <c>ecomm_followup_rule.type</c>).</summary>
public enum FollowupRuleType
{
    /// <summary>PHP "abandoned": a cart with items and an email that sat idle for the delay and was not ordered.</summary>
    AbandonedCart = 1,

    /// <summary>PHP "followup": an order placed the delay ago (within a 14-day window).</summary>
    OrderFollowup = 2,

    /// <summary>PHP "review": a shipped order placed the delay ago; the email links to a page to review its items.</summary>
    Review = 3,
}

/// <summary>
/// Followup Emails (PHP Marketing → Followup Emails, <c>ecomm_followup_rule</c>): an automatic email sent a set time
/// after a cart is abandoned or an order is placed / shipped. The FollowupEmailWorker checks active rules every few
/// minutes and sends each cart / order one email per rule (<see cref="FollowupLog"/>).
/// </summary>
public class FollowupRule : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public FollowupRuleType Type { get; set; } = FollowupRuleType.AbandonedCart;

    /// <summary>Optional window: before <see cref="StartDateUtc"/> / after <see cref="EndDateUtc"/> the rule sends nothing.</summary>
    public DateTime? StartDateUtc { get; set; }
    public DateTime? EndDateUtc { get; set; }

    /// <summary>Delay after the cart's last activity / the order, as PHP days + hours + minutes.</summary>
    public int SendDays { get; set; }
    public int SendHours { get; set; }
    public int SendMinutes { get; set; }

    /// <summary>Email template (Email Templates key) the message is rendered from (PHP template file).</summary>
    public string TemplateKey { get; set; } = string.Empty;

    /// <summary>PHP "Copy Email": a blind copy of every message goes here.</summary>
    public string? CopyEmail { get; set; }

    /// <summary>PHP sender name / email / subject. Blank = the template's (or the SMTP account's).</summary>
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public string? Subject { get; set; }

    /// <summary>
    /// PHP coupon: when set, every email gets its own single-use code of this promotion (<see cref="CouponPrefix"/> +
    /// a unique part), offered as <c>{{couponCode}}</c>.
    /// </summary>
    public Guid? DiscountId { get; set; }
    public Discount? Discount { get; set; }
    public string? CouponPrefix { get; set; }

    /// <summary>PHP "Order Cancels": skip an order when the same email has placed a newer order since.</summary>
    public bool CancelOnNewerOrder { get; set; }

    public TimeSpan Delay => TimeSpan.FromDays(SendDays) + TimeSpan.FromHours(SendHours) + TimeSpan.FromMinutes(SendMinutes);

    public ICollection<FollowupLog> Logs { get; set; } = new List<FollowupLog>();
}

/// <summary>One followup email sent (PHP <c>ecomm_followup_log</c>); also what stops a second send for the same cart / order.</summary>
public class FollowupLog : BaseEntity
{
    public Guid RuleId { get; set; }
    public FollowupRule? Rule { get; set; }
    public FollowupRuleType Type { get; set; }
    public DateTime SentOnUtc { get; set; }
    public string Email { get; set; } = string.Empty;
    public Guid? CartId { get; set; }
    public Guid? OrderId { get; set; }

    /// <summary>The single-use coupon code minted for this email, if the rule offers one.</summary>
    public string? CouponCode { get; set; }

    /// <summary>Imported PHP rows: the PHP quote (cart) id the email was about.</summary>
    public string? CartReference { get; set; }
}
