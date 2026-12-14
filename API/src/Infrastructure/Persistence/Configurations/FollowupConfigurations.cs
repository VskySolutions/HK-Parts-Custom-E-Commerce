using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

/// <summary>
/// Followup Emails live in the tables the PHP data import created (FollowUpRules / FollowUpLog), so imported rules,
/// their send log and order conversions carry straight over. The type is stored as PHP's text ("abandoned", "followup",
/// "review").
/// </summary>
internal static class FollowupTypeColumn
{
    public static readonly ValueConverter<FollowupRuleType, string> Converter = new(
        v => v == FollowupRuleType.Review ? "review" : v == FollowupRuleType.OrderFollowup ? "followup" : "abandoned",
        s => s == "review" ? FollowupRuleType.Review : s == "followup" ? FollowupRuleType.OrderFollowup : FollowupRuleType.AbandonedCart);
}

public class FollowupRuleConfiguration : IEntityTypeConfiguration<FollowupRule>
{
    public void Configure(EntityTypeBuilder<FollowupRule> b)
    {
        b.ToTable("FollowUpRules");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Type).HasConversion(FollowupTypeColumn.Converter).HasMaxLength(50).IsRequired();
        b.Property(x => x.TemplateKey).HasMaxLength(200).IsRequired();
        b.Property(x => x.CopyEmail).HasMaxLength(255);
        b.Property(x => x.SenderName).HasMaxLength(200);
        b.Property(x => x.SenderEmail).HasMaxLength(256);
        b.Property(x => x.Subject).HasMaxLength(500);
        b.Property(x => x.CouponPrefix).HasMaxLength(20);
        b.Ignore(x => x.Delay);
        // The promotion is a lookup: deleting it is refused while a rule offers it.
        b.HasOne(x => x.Discount).WithMany().HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.IsActive);
    }
}

public class FollowupLogConfiguration : IEntityTypeConfiguration<FollowupLog>
{
    public void Configure(EntityTypeBuilder<FollowupLog> b)
    {
        b.ToTable("FollowUpLog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasConversion(FollowupTypeColumn.Converter).HasMaxLength(50).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.CouponCode).HasMaxLength(100);
        b.Property(x => x.CartReference).HasMaxLength(100);
        b.HasOne(x => x.Rule).WithMany(r => r.Logs).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Cascade);
        // Cart / order ids are plain columns (no FK): carts are purged and PHP rows point at PHP quotes.
        b.HasIndex(x => x.Email);
        b.HasIndex(x => new { x.RuleId, x.CartId });
        b.HasIndex(x => new { x.RuleId, x.OrderId });
        b.HasIndex(x => x.SentOnUtc);
    }
}
