using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

/// <summary>Order attributes (PHP parity): the attribute, its dropdown choices and the answers stored per order.</summary>
public class OrderAttributeConfiguration : IEntityTypeConfiguration<OrderAttribute>
{
    public void Configure(EntityTypeBuilder<OrderAttribute> b)
    {
        b.ToTable("OrderAttributes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(OrderAttribute.NameMaxLength);
        b.Property(x => x.Code).IsRequired().HasMaxLength(OrderAttribute.CodeMaxLength);
        b.Property(x => x.Type).HasConversion<int>();
        b.HasIndex(x => x.Code).IsUnique();

        b.HasMany(x => x.Choices)
            .WithOne(c => c.OrderAttribute)
            .HasForeignKey(c => c.OrderAttributeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class OrderAttributeChoiceConfiguration : IEntityTypeConfiguration<OrderAttributeChoice>
{
    public void Configure(EntityTypeBuilder<OrderAttributeChoice> b)
    {
        b.ToTable("OrderAttributeChoices");
        b.HasKey(x => x.Id);
        b.Property(x => x.Value).IsRequired().HasMaxLength(OrderAttributeChoice.ValueMaxLength);
        b.HasIndex(x => new { x.OrderAttributeId, x.SortOrder });
    }
}

public class OrderAttributeValueConfiguration : IEntityTypeConfiguration<OrderAttributeValue>
{
    public void Configure(EntityTypeBuilder<OrderAttributeValue> b)
    {
        b.ToTable("OrderAttributeValues");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).IsRequired().HasMaxLength(OrderAttribute.NameMaxLength);
        b.Property(x => x.Value).IsRequired().HasMaxLength(OrderAttributeValue.ValueMaxLength);

        // Owned by the order. Deleting an attribute clears its answers (PHP nulled the order column),
        // done in the delete handler so the two FKs never form a second cascade path.
        b.HasOne(x => x.Order)
            .WithMany(o => o.AttributeValues)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.OrderAttribute)
            .WithMany()
            .HasForeignKey(x => x.OrderAttributeId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasIndex(x => new { x.OrderId, x.OrderAttributeId }).IsUnique();
        b.HasIndex(x => x.OrderAttributeId);
    }
}
