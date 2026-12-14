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

