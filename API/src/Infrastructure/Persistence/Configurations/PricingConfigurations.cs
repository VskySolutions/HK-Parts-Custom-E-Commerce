using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class DiscountConfiguration : IEntityTypeConfiguration<Discount>
{
    public void Configure(EntityTypeBuilder<Discount> b)
    {
        b.ToTable("Discounts");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Scope).HasConversion<int>();
        b.Property(x => x.Type).HasConversion<int>();
        b.Property(x => x.Value).HasPrecision(18, 2);
        b.Property(x => x.MinimumOrderValue).HasPrecision(18, 2);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.HasIndex(x => x.Scope);
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CouponCodeConfiguration : IEntityTypeConfiguration<CouponCode>
{
    public void Configure(EntityTypeBuilder<CouponCode> b)
    {
        b.ToTable("CouponCodes");
        b.HasKey(x => x.Id);
        b.Property(x => x.Code).HasMaxLength(64).IsRequired();
        b.Property(x => x.UsageType).HasConversion<int>();

        b.HasOne(x => x.Discount)
            .WithMany(d => d.CouponCodes)
            .HasForeignKey(x => x.DiscountId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.Code).IsUnique().HasFilter("[Deleted] = 0");
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class DiscountCustomerGroupConfiguration : IEntityTypeConfiguration<DiscountCustomerGroup>
{
    public void Configure(EntityTypeBuilder<DiscountCustomerGroup> b)
    {
        b.ToTable("DiscountCustomerGroups");
        b.HasKey(x => new { x.DiscountId, x.CustomerGroupId });
        b.HasOne(x => x.Discount).WithMany(d => d.CustomerGroups)
            .HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DiscountCategoryConfiguration : IEntityTypeConfiguration<DiscountCategory>
{
    public void Configure(EntityTypeBuilder<DiscountCategory> b)
    {
        b.ToTable("DiscountCategories");
        b.HasKey(x => new { x.DiscountId, x.CategoryId });
        b.HasOne(x => x.Discount).WithMany(d => d.Categories)
            .HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.CategoryId);
    }
}

public class DiscountManufacturerConfiguration : IEntityTypeConfiguration<DiscountManufacturer>
{
    public void Configure(EntityTypeBuilder<DiscountManufacturer> b)
    {
        b.ToTable("DiscountManufacturers");
        b.HasKey(x => new { x.DiscountId, x.ManufacturerId });
        b.HasOne(x => x.Discount).WithMany(d => d.Manufacturers)
            .HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Manufacturer>().WithMany().HasForeignKey(x => x.ManufacturerId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.ManufacturerId);
    }
}

public class DiscountProductConfiguration : IEntityTypeConfiguration<DiscountProduct>
{
    public void Configure(EntityTypeBuilder<DiscountProduct> b)
    {
        b.ToTable("DiscountProducts");
        b.HasKey(x => new { x.DiscountId, x.ProductId });
        b.HasOne(x => x.Discount).WithMany(d => d.Products)
            .HasForeignKey(x => x.DiscountId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.ProductId);
    }
}

public class CouponRedemptionConfiguration : IEntityTypeConfiguration<CouponRedemption>
{
    public void Configure(EntityTypeBuilder<CouponRedemption> b)
    {
        b.ToTable("CouponRedemptions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Email).HasMaxLength(256);
        // A log: plain ids, so deleting a coupon, order or customer never fails on it.
        b.HasIndex(x => new { x.DiscountId, x.CustomerId });
        b.HasIndex(x => new { x.DiscountId, x.Email });
        b.HasIndex(x => x.OrderId);
    }
}
