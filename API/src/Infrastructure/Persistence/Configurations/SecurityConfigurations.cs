using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class TrustedLoginIpConfiguration : IEntityTypeConfiguration<TrustedLoginIp>
{
    public void Configure(EntityTypeBuilder<TrustedLoginIp> b)
    {
        b.ToTable("TrustedLoginIps");
        b.HasKey(x => x.Id);
        b.Property(x => x.IpAddress).HasMaxLength(50).IsRequired();
        b.Property(x => x.Note).HasMaxLength(200);

        b.HasOne(x => x.AuthenticatedUser).WithMany()
            .HasForeignKey(x => x.AuthenticatedUserId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.IpAddress);
    }
}

public class TwoFactorLoginCodeConfiguration : IEntityTypeConfiguration<TwoFactorLoginCode>
{
    public void Configure(EntityTypeBuilder<TwoFactorLoginCode> b)
    {
        b.ToTable("TwoFactorLoginCodes");
        b.HasKey(x => x.Id);
        b.Property(x => x.CodeHash).HasMaxLength(200).IsRequired();
        b.Property(x => x.IpAddress).HasMaxLength(50);

        // Short-lived rows: no FK to the soft-deleted Users table (avoids a required-relationship query-filter
        // mismatch); a deleted user's pending code simply expires.
        b.HasIndex(x => new { x.UserId, x.ExpiresOnUtc });
    }
}
