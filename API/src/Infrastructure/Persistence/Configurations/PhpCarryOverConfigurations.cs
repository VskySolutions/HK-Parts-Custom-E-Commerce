using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class UrlRedirectConfiguration : IEntityTypeConfiguration<UrlRedirect>
{
    public void Configure(EntityTypeBuilder<UrlRedirect> b)
    {
        b.ToTable("UrlRedirects");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SourcePath).HasMaxLength(450).IsRequired();
        b.Property(x => x.TargetUrl).HasMaxLength(2000).IsRequired();
        b.Property(x => x.StatusCode).HasDefaultValue(301);
        b.Property(x => x.IsActive).HasDefaultValue(true);
        b.HasIndex(x => x.SourcePath).IsUnique();
    }
}

public class StockNotificationConfiguration : IEntityTypeConfiguration<StockNotification>
{
    public void Configure(EntityTypeBuilder<StockNotification> b)
    {
        b.ToTable("StockNotifications");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Status).HasMaxLength(20);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.ProductId, x.SentOnUtc });
        b.HasIndex(x => x.CustomerId);
    }
}

public class FollowUpRuleConfiguration : IEntityTypeConfiguration<FollowUpRule>
{
    public void Configure(EntityTypeBuilder<FollowUpRule> b)
    {
        b.ToTable("FollowUpRules");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Type).HasMaxLength(50).IsRequired();
        b.Property(x => x.TemplateKey).HasMaxLength(200);
        b.Property(x => x.SenderName).HasMaxLength(200);
        b.Property(x => x.SenderEmail).HasMaxLength(256);
        b.Property(x => x.Subject).HasMaxLength(500);
    }
}

public class FollowUpLogConfiguration : IEntityTypeConfiguration<FollowUpLog>
{
    public void Configure(EntityTypeBuilder<FollowUpLog> b)
    {
        b.ToTable("FollowUpLog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasMaxLength(50);
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.CartReference).HasMaxLength(100);
        b.HasOne(x => x.Rule).WithMany(x => x.Log).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.Email);
    }
}
