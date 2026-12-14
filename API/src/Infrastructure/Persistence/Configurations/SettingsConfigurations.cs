using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class PlatformSettingConfiguration : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> b)
    {
        b.ToTable("PlatformSettings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Key).HasMaxLength(200).IsRequired();
        b.Property(x => x.ValueType).HasMaxLength(50).IsRequired();
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.Description).HasMaxLength(500);

        b.HasIndex(x => x.Key).IsUnique();
    }
}

public class SettingsChangeHistoryConfiguration : IEntityTypeConfiguration<SettingsChangeHistory>
{
    public void Configure(EntityTypeBuilder<SettingsChangeHistory> b)
    {
        b.ToTable("SettingsChangeHistory");
        b.HasKey(x => x.Id);
        b.Property(x => x.SettingKey).HasMaxLength(200).IsRequired();
        b.Property(x => x.ActorName).HasMaxLength(200);

        b.HasIndex(x => new { x.SettingKey, x.ChangedOnUtc });
    }
}

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("SystemSettings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Tab).HasMaxLength(100).IsRequired();
        b.Property(x => x.Group).HasMaxLength(100).IsRequired();
        b.Property(x => x.GroupColor).HasMaxLength(20);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Code).HasMaxLength(100).IsRequired();
        b.Property(x => x.Helper).HasMaxLength(500);
        b.Property(x => x.Type).HasMaxLength(20).IsRequired();
        b.Property(x => x.Size).HasMaxLength(10).IsRequired();
        b.Property(x => x.Scope).HasMaxLength(20).IsRequired().HasDefaultValue(SystemSettingScopes.System);
        b.HasIndex(x => x.Scope);

        b.HasOne<Store>().WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Cascade);

        // One row per code per scope; the filtered index keeps the "all stores" (null) scope unique too.
        b.HasIndex(x => new { x.StoreId, x.Code }).IsUnique().HasFilter("[StoreId] IS NOT NULL");
        b.HasIndex(x => x.Code).IsUnique().HasFilter("[StoreId] IS NULL")
            .HasDatabaseName("IX_SystemSettings_Code_Default");
    }
}
