using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

// PHP Tools / Settings parity: customer attributes, the spam filter log and Data Pump batches.

public class CustomerAttributeConfiguration : IEntityTypeConfiguration<CustomerAttribute>
{
    public void Configure(EntityTypeBuilder<CustomerAttribute> b)
    {
        b.ToTable("CustomerAttributes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(CustomerAttribute.NameMaxLength);
        b.Property(x => x.Code).IsRequired().HasMaxLength(CustomerAttribute.CodeMaxLength);
        b.Property(x => x.Type).HasConversion<int>();
        b.HasIndex(x => x.Code).IsUnique();
        b.HasMany(x => x.Choices).WithOne(c => c.CustomerAttribute).HasForeignKey(c => c.CustomerAttributeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CustomerAttributeChoiceConfiguration : IEntityTypeConfiguration<CustomerAttributeChoice>
{
    public void Configure(EntityTypeBuilder<CustomerAttributeChoice> b)
    {
        b.ToTable("CustomerAttributeChoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Value).IsRequired().HasMaxLength(CustomerAttributeChoice.ValueMaxLength);
        b.HasIndex(x => new { x.CustomerAttributeId, x.SortOrder });
    }
}

public class CustomerAttributeValueConfiguration : IEntityTypeConfiguration<CustomerAttributeValue>
{
    public void Configure(EntityTypeBuilder<CustomerAttributeValue> b)
    {
        b.ToTable("CustomerAttributeValues");
        b.HasKey(x => x.Id);
        b.Property(x => x.Value).IsRequired();
        // Owned by the customer; deleting an attribute clears its answers in the delete handler (one cascade path).
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.CustomerAttribute).WithMany().HasForeignKey(x => x.CustomerAttributeId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.CustomerId, x.CustomerAttributeId }).IsUnique();
        b.HasIndex(x => x.CustomerAttributeId);
    }
}

public class SpamLogEntryConfiguration : IEntityTypeConfiguration<SpamLogEntry>
{
    public void Configure(EntityTypeBuilder<SpamLogEntry> b)
    {
        b.ToTable("SpamLogEntries");
        b.HasKey(x => x.Id);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.FormType).IsRequired().HasMaxLength(50);
        b.Property(x => x.Reason).IsRequired().HasMaxLength(30);
        b.Property(x => x.ContentJson).IsRequired();
        b.HasIndex(x => x.CreatedOnUtc);
        b.HasIndex(x => new { x.Email, x.IpAddress, x.CreatedOnUtc });
    }
}

public class DataBatchConfiguration : IEntityTypeConfiguration<DataBatch>
{
    public void Configure(EntityTypeBuilder<DataBatch> b)
    {
        b.ToTable("DataBatches");
        b.HasKey(x => x.Id);
        b.Property(x => x.Type).IsRequired().HasMaxLength(50);
        b.Property(x => x.FileName).HasMaxLength(260);
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.Summary).HasMaxLength(500);
        b.Property(x => x.StartedBy).HasMaxLength(256);
        b.HasMany(x => x.Errors).WithOne(e => e.DataBatch).HasForeignKey(e => e.DataBatchId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.StartedOnUtc);
    }
}

public class DataBatchErrorConfiguration : IEntityTypeConfiguration<DataBatchError>
{
    public void Configure(EntityTypeBuilder<DataBatchError> b)
    {
        b.ToTable("DataBatchErrors");
        b.HasKey(x => x.Id);
        b.Property(x => x.Sku).HasMaxLength(100);
        b.Property(x => x.Message).IsRequired().HasMaxLength(1000);
        b.HasIndex(x => new { x.DataBatchId, x.Row });
    }
}
