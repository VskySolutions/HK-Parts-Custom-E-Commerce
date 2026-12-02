using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class ReferralLinkConfiguration : IEntityTypeConfiguration<ReferralLink>
{
    public void Configure(EntityTypeBuilder<ReferralLink> b)
    {
        b.ToTable("ReferralLinks");
        b.HasKey(x => x.Id);
        b.Property(x => x.ProgramName).HasMaxLength(50).IsRequired();
        b.Property(x => x.LinkType).HasMaxLength(50).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(255).IsRequired();
        b.Property(x => x.RedirectTo).HasMaxLength(255).IsRequired();
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasIndex(x => x.LegacyId);
        // Deleting a coupon (soft delete in practice) must not take the program with it.
        b.HasOne(x => x.Discount).WithMany().HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class ReferralVisitConfiguration : IEntityTypeConfiguration<ReferralVisit>
{
    public void Configure(EntityTypeBuilder<ReferralVisit> b)
    {
        b.ToTable("ReferralVisits");
        b.HasKey(x => x.Id);
        b.Property(x => x.IpAddress).HasMaxLength(100);
        b.Property(x => x.VisitorId).HasMaxLength(100).IsRequired();
        b.HasOne(x => x.ReferralLink).WithMany(l => l.Visits).HasForeignKey(x => x.ReferralLinkId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.ReferralLinkId, x.VisitorId });
    }
}
