using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.Property(x => x.CheckoutMethod).HasMaxLength(20);
        b.Property(x => x.CustomerIp).HasMaxLength(45);
        b.Property(x => x.SiteDomain).HasMaxLength(255);
        b.Property(x => x.CreditTotal).HasPrecision(18, 2);
        b.Property(x => x.Referer).HasMaxLength(2000);
        // Followup Emails conversion (column name kept from the PHP data import).
        b.Property(x => x.FollowupRuleId).HasColumnName("FollowUpRuleId");
        b.HasOne<FollowupRule>().WithMany().HasForeignKey(x => x.FollowupRuleId).OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Orders_FollowUpRules_FollowUpRuleId");
        b.HasIndex(x => x.FollowupRuleId).HasDatabaseName("IX_Orders_FollowUpRuleId");
        b.ToTable("Orders");
        b.HasIndex(x => x.ReferralLinkId);
        b.HasIndex(x => x.CustomerGroupId);
        b.Property(x => x.CustomerGroupName).HasMaxLength(200);
        b.HasKey(x => x.Id);
        b.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.EbayOrderId).HasMaxLength(50);
        b.Property(x => x.TaxDocumentCode).HasMaxLength(50);
        b.Property(x => x.TaxReturnDocumentCodes).HasMaxLength(2000);
        b.Property(x => x.TaxRefundedTotal).HasPrecision(18, 2).HasDefaultValue(0m);
        b.HasIndex(x => x.EbayOrderId).IsUnique().HasFilter("[EbayOrderId] IS NOT NULL");
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.TotalAmount).HasPrecision(18, 2);
        b.Property(x => x.Subtotal).HasPrecision(18, 2);
        b.Property(x => x.DiscountTotal).HasPrecision(18, 2);
        b.Property(x => x.ShippingTotal).HasPrecision(18, 2);
        b.Property(x => x.TaxTotal).HasPrecision(18, 2);
        b.Property(x => x.PaymentFeePercent).HasPrecision(5, 2);
        b.Property(x => x.PaymentFeeTotal).HasPrecision(18, 2);
        b.Property(x => x.PointsDiscountAmount).HasPrecision(18, 2);
        b.Property(x => x.GiftCertificateCode).HasMaxLength(50);
        b.Property(x => x.GiftCertificateAppliedAmount).HasPrecision(18, 2).HasDefaultValue(0m);
        b.HasIndex(x => x.GiftCertificateId);
        b.Property(x => x.CurrencyCode).HasMaxLength(3);
        b.Property(x => x.AppliedCouponCode).HasMaxLength(64);
        b.Property(x => x.ShippingMethodId).HasMaxLength(200);
        b.Property(x => x.ShippingMethodName).HasMaxLength(200);
        b.Property(x => x.ShippingCarrier).HasMaxLength(100);
        b.Property(x => x.TrackingNumber).HasMaxLength(100);
        b.Property(x => x.PaymentStatus).HasConversion<int>();
        b.Property(x => x.InquiryStatus).HasConversion<int>();
        b.Property(x => x.PreferredContact).HasConversion<int>();
        b.Property(x => x.CustomerNote).HasMaxLength(4000);
        b.Property(x => x.InternalNotes).HasMaxLength(4000);
        b.Property(x => x.CompanyName).HasMaxLength(200);
        b.Property(x => x.CancelRequestReason).HasMaxLength(500);

        // Inquiries are listed on their own admin page and excluded from every order/revenue query;
        // both sides of the flag are queried, so index it.
        b.HasIndex(x => x.IsInquiry);

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.NoAction);

        // Guest checkout §5.2: the guest record (lookup FK, never cascades).
        b.HasOne(x => x.Guest)
            .WithMany(g => g.Orders)
            .HasForeignKey(x => x.GuestId)
            .OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.GuestId);

        b.HasOne(x => x.AssignedStore)
            .WithMany()
            .HasForeignKey(x => x.AssignedStoreId)
            .OnDelete(DeleteBehavior.NoAction);

        // Shared delivery address (never cascade-deleted with the order).
        b.HasOne(x => x.ShippingAddress)
            .WithMany()
            .HasForeignKey(x => x.ShippingAddressId)
            .OnDelete(DeleteBehavior.NoAction);

        // Bill-to address confirmed at checkout (a second FK to Addresses → NoAction).
        b.HasOne(x => x.BillingAddress)
            .WithMany()
            .HasForeignKey(x => x.BillingAddressId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasIndex(x => x.OrderNumber).IsUnique();
        b.HasIndex(x => new { x.AssignedStoreId, x.Status });
        b.HasIndex(x => x.Status);
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class OrderLineItemConfiguration : IEntityTypeConfiguration<OrderLineItem>
{
    public void Configure(EntityTypeBuilder<OrderLineItem> b)
    {
        b.Property(x => x.Weight).HasPrecision(18, 4);
        b.ToTable("OrderLineItems");
        b.Property(x => x.GcSenderName).HasMaxLength(75);
        b.Property(x => x.GcSenderEmail).HasMaxLength(75);
        b.Property(x => x.GcRecipientName).HasMaxLength(75);
        b.Property(x => x.GcRecipientEmail).HasMaxLength(75);
        b.Property(x => x.GcMessage).HasMaxLength(1000);
        b.Property(x => x.EbayLineItemId).HasMaxLength(50);
        b.HasKey(x => x.Id);
        b.Property(x => x.ProductName).HasMaxLength(400).IsRequired();
        b.Property(x => x.Sku).HasMaxLength(100);
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Property(x => x.OriginalUnitPrice).HasPrecision(18, 2);
        b.Property(x => x.DiscountAmount).HasPrecision(18, 2);
        b.Property(x => x.LineTotal).HasPrecision(18, 2);

        b.HasOne(x => x.Order)
            .WithMany(o => o.Lines)
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.OrderId);
        b.HasIndex(x => x.ProductId);
    }
}

public class StoreManagerAssignmentConfiguration : IEntityTypeConfiguration<StoreManagerAssignment>
{
    public void Configure(EntityTypeBuilder<StoreManagerAssignment> b)
    {
        b.ToTable("StoreManagerAssignments");
        b.HasKey(x => x.Id);

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        b.HasOne(x => x.Store)
            .WithMany()
            .HasForeignKey(x => x.StoreId)
            .OnDelete(DeleteBehavior.NoAction);

        // One store per manager.
        b.HasIndex(x => x.UserId).IsUnique();
        b.HasIndex(x => x.StoreId);
    }
}
