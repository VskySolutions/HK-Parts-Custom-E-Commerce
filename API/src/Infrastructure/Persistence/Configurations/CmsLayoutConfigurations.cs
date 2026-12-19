using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Infrastructure.Persistence.Configurations;

// CMS Layout area (PHP admin "Layout" menu): blocks, marketing panels, CTAs, components + entries, widgets
// and the overlay manager. Media / Page / Product / Category references are NoAction lookups; only owned
// children (page links, entries' link rows, overlays) cascade from their single parent.

internal static class LayoutConfig
{
    public static void MediaRef<T>(EntityTypeBuilder<T> b, System.Linq.Expressions.Expression<Func<T, Media?>> nav,
        System.Linq.Expressions.Expression<Func<T, object?>> fk) where T : class
        => b.HasOne(nav).WithMany().HasForeignKey(fk).OnDelete(DeleteBehavior.NoAction);
}

public class CMSContentBlockConfiguration : IEntityTypeConfiguration<CMSContentBlock>
{
    public void Configure(EntityTypeBuilder<CMSContentBlock> b)
    {
        b.ToTable("CMSContentBlocks");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Alias).HasMaxLength(150).IsRequired();
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        b.HasIndex(x => x.Alias).IsUnique().HasFilter("[Deleted] = 0");
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSMarketingPanelConfiguration : IEntityTypeConfiguration<CMSMarketingPanel>
{
    public void Configure(EntityTypeBuilder<CMSMarketingPanel> b)
    {
        b.ToTable("CMSMarketingPanels");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.Property(x => x.Url).HasMaxLength(1000);
        b.Property(x => x.UrlLabel).HasMaxLength(200);
        b.Property(x => x.UrlTarget).HasMaxLength(20);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        b.Property(x => x.VideoUrl).HasMaxLength(1000);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        LayoutConfig.MediaRef(b, x => x.UploadMedia, x => x.UploadMediaId);
        b.HasIndex(x => x.DisplayOrder);
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSCtaConfiguration : IEntityTypeConfiguration<CMSCta>
{
    public void Configure(EntityTypeBuilder<CMSCta> b)
    {
        b.ToTable("CMSCtas");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.Url).HasMaxLength(1000);
        b.Property(x => x.UrlLabel).HasMaxLength(200);
        b.Property(x => x.UrlTarget).HasMaxLength(20);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.Property(x => x.Location).HasMaxLength(100);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        b.HasIndex(x => x.DisplayOrder);
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSCtaPageConfiguration : IEntityTypeConfiguration<CMSCtaPage>
{
    public void Configure(EntityTypeBuilder<CMSCtaPage> b)
    {
        b.ToTable("CMSCtaPages");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Cta).WithMany(c => c.Pages).HasForeignKey(x => x.CtaId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Page).WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.CtaId, x.PageId }).IsUnique();
        b.HasIndex(x => new { x.PageId, x.DisplayOrder });
    }
}

public class CMSComponentConfiguration : IEntityTypeConfiguration<CMSComponent>
{
    public void Configure(EntityTypeBuilder<CMSComponent> b)
    {
        b.ToTable("CMSComponents");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Alias).HasMaxLength(150).IsRequired();
        b.Property(x => x.NameLabel).HasMaxLength(200);
        b.Property(x => x.MenuIcon).HasMaxLength(100);
        b.Property(x => x.FieldsJson).IsRequired();
        b.Property(x => x.OrderBy).HasMaxLength(20).IsRequired();
        b.Property(x => x.HoursTimezone).HasMaxLength(64);
        b.Property(x => x.ExtraFieldsJson).IsRequired().HasDefaultValue("[]");
        b.Property(x => x.CategoryFieldsJson).IsRequired().HasDefaultValue("[]");
        b.Property(x => x.RelatedComponentsJson).IsRequired().HasDefaultValue("[]");
        b.Property(x => x.CategoryRelatedComponentsJson).IsRequired().HasDefaultValue("[]");
        b.Property(x => x.SecurityType).HasMaxLength(20);
        b.Property(x => x.SecurityCheckName).HasMaxLength(200);
        b.Property(x => x.SecurityCheckValue).HasMaxLength(500);
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => x.Alias).IsUnique().HasFilter("[Deleted] = 0");
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSComponentCategoryConfiguration : IEntityTypeConfiguration<CMSComponentCategory>
{
    public void Configure(EntityTypeBuilder<CMSComponentCategory> b)
    {
        b.ToTable("CMSComponentCategories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(200);
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        b.HasOne(x => x.Component).WithMany(c => c.Categories).HasForeignKey(x => x.ComponentId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.ComponentId, x.DisplayOrder });
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSComponentEntryConfiguration : IEntityTypeConfiguration<CMSComponentEntry>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntry> b)
    {
        b.ToTable("CMSComponentEntries");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(300).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(300);
        b.Property(x => x.Subtitle).HasMaxLength(500);
        b.Property(x => x.VideoUrl).HasMaxLength(1000);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        b.Property(x => x.Url).HasMaxLength(1000);
        b.Property(x => x.UrlLabel).HasMaxLength(200);
        b.Property(x => x.UrlTarget).HasMaxLength(20);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.Alt1).HasMaxLength(500);
        b.Property(x => x.Alt2).HasMaxLength(500);
        b.Property(x => x.Alt3).HasMaxLength(500);
        b.Property(x => x.Alt4).HasMaxLength(500);
        b.Property(x => x.Tags).HasMaxLength(1000);
        b.Property(x => x.Alias).HasMaxLength(300);
        b.Property(x => x.H1Tag).HasMaxLength(300);
        b.Property(x => x.SummaryHeading).HasMaxLength(300);
        b.Property(x => x.BodyHeading).HasMaxLength(300);
        b.Property(x => x.Address1).HasMaxLength(300);
        b.Property(x => x.Address2).HasMaxLength(300);
        b.Property(x => x.City).HasMaxLength(150);
        b.Property(x => x.State).HasMaxLength(100);
        b.Property(x => x.Zip).HasMaxLength(20);
        b.Property(x => x.Latitude).HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasPrecision(9, 6);

        b.HasOne(x => x.Component).WithMany(c => c.Entries).HasForeignKey(x => x.ComponentId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.ParentEntry).WithMany().HasForeignKey(x => x.ParentEntryId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.ComponentId, x.ParentEntryId });
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        LayoutConfig.MediaRef(b, x => x.DocumentMedia, x => x.DocumentMediaId);

        b.HasIndex(x => new { x.ComponentId, x.DisplayOrder });
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSComponentEntryRelationConfiguration : IEntityTypeConfiguration<CMSComponentEntryRelation>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntryRelation> b)
    {
        b.ToTable("CMSComponentEntryRelations");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Entry).WithMany(e => e.Relations).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        // Second FK to the same table → NoAction (no multiple cascade paths).
        b.HasOne(x => x.RelatedEntry).WithMany().HasForeignKey(x => x.RelatedEntryId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.RelatedEntryId }).IsUnique();
        b.HasIndex(x => x.RelatedEntryId);
    }
}

public class CMSComponentEntryProductConfiguration : IEntityTypeConfiguration<CMSComponentEntryProduct>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntryProduct> b)
    {
        b.ToTable("CMSComponentEntryProducts");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Entry).WithMany(e => e.Products).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.ProductId }).IsUnique();
    }
}

public class CMSComponentEntryCategoryConfiguration : IEntityTypeConfiguration<CMSComponentEntryCategory>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntryCategory> b)
    {
        b.ToTable("CMSComponentEntryCategories");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Entry).WithMany(e => e.ProductCategories).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.CategoryId }).IsUnique();
        b.HasIndex(x => x.CategoryId);
    }
}

public class CMSComponentCategoryRelationConfiguration : IEntityTypeConfiguration<CMSComponentCategoryRelation>
{
    public void Configure(EntityTypeBuilder<CMSComponentCategoryRelation> b)
    {
        b.ToTable("CMSComponentCategoryRelations");
        b.HasKey(x => x.Id);
        b.Property(x => x.Kind).HasMaxLength(20).IsRequired();
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.CategoryId, x.Kind, x.TargetId }).IsUnique();
        b.HasIndex(x => new { x.Kind, x.TargetId });
    }
}

public class CMSComponentEntryPageConfiguration : IEntityTypeConfiguration<CMSComponentEntryPage>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntryPage> b)
    {
        b.ToTable("CMSComponentEntryPages");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Entry).WithMany(e => e.Pages).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Page).WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.PageId }).IsUnique();
        b.HasIndex(x => new { x.PageId, x.DisplayOrder });
    }
}

public class CMSComponentEntryComponentCategoryConfiguration : IEntityTypeConfiguration<CMSComponentEntryComponentCategory>
{
    public void Configure(EntityTypeBuilder<CMSComponentEntryComponentCategory> b)
    {
        b.ToTable("CMSComponentEntryComponentCategories");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Entry).WithMany(e => e.ComponentCategories).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.CategoryId }).IsUnique();
        b.HasIndex(x => x.CategoryId);
    }
}

public class CMSComponentCommentConfiguration : IEntityTypeConfiguration<CMSComponentComment>
{
    public void Configure(EntityTypeBuilder<CMSComponentComment> b)
    {
        b.ToTable("CMSComponentComments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Author).HasMaxLength(200).IsRequired();
        b.Property(x => x.Comment).IsRequired();
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.HasOne(x => x.Entry).WithMany(e => e.Comments).HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.ReplyTo).WithMany().HasForeignKey(x => x.ReplyToId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.EntryId, x.IsApproved });
        b.HasIndex(x => new { x.ComponentId, x.IsApproved });
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSWidgetConfiguration : IEntityTypeConfiguration<CMSWidget>
{
    public void Configure(EntityTypeBuilder<CMSWidget> b)
    {
        b.ToTable("CMSWidgets");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Title).HasMaxLength(300);
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.Property(x => x.Template).HasMaxLength(150);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        b.Property(x => x.OrderBy).HasMaxLength(20);
        b.HasOne(x => x.Component).WithMany().HasForeignKey(x => x.ComponentId).OnDelete(DeleteBehavior.NoAction);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        b.HasIndex(x => x.DisplayOrder);
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class CMSWidgetPageConfiguration : IEntityTypeConfiguration<CMSWidgetPage>
{
    public void Configure(EntityTypeBuilder<CMSWidgetPage> b)
    {
        b.ToTable("CMSWidgetPages");
        b.HasKey(x => x.Id);
        b.Property(x => x.Location).HasMaxLength(50).IsRequired().HasDefaultValue("after_content");
        b.Property(x => x.Heading).HasMaxLength(300);
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.Property(x => x.ImageAlt).HasMaxLength(300);
        b.Property(x => x.Image2Alt).HasMaxLength(300);
        LayoutConfig.MediaRef(b, x => x.ImageMedia, x => x.ImageMediaId);
        LayoutConfig.MediaRef(b, x => x.Image2Media, x => x.Image2MediaId);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne(x => x.Widget).WithMany(w => w.Pages).HasForeignKey(x => x.WidgetId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Page).WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.WidgetId, x.PageId }).IsUnique();
        b.HasIndex(x => new { x.PageId, x.DisplayOrder });
    }
}

public class OverlayCampaignConfiguration : IEntityTypeConfiguration<OverlayCampaign>
{
    public void Configure(EntityTypeBuilder<OverlayCampaign> b)
    {
        b.ToTable("OverlayCampaigns");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Type).HasMaxLength(30).IsRequired();
        b.Property(x => x.DelayType).HasMaxLength(30).IsRequired();
        b.Property(x => x.Sequence).HasMaxLength(500);
        b.Property(x => x.ActiveFlag).HasMaxLength(200);
        b.HasIndex(x => new { x.IsActive, x.ActiveAtUtc });
        b.HasQueryFilter(x => !x.Deleted);
    }
}

public class OverlayCampaignPageConfiguration : IEntityTypeConfiguration<OverlayCampaignPage>
{
    public void Configure(EntityTypeBuilder<OverlayCampaignPage> b)
    {
        b.ToTable("OverlayCampaignPages");
        b.HasKey(x => x.Id);
        b.HasOne(x => x.Campaign).WithMany(c => c.Pages).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Page).WithMany().HasForeignKey(x => x.PageId).OnDelete(DeleteBehavior.NoAction);
        b.HasIndex(x => new { x.CampaignId, x.PageId }).IsUnique();
    }
}

public class OverlayConfiguration : IEntityTypeConfiguration<Overlay>
{
    public void Configure(EntityTypeBuilder<Overlay> b)
    {
        b.Property(x => x.EmailzSaveTo).HasMaxLength(50);
        b.Property(x => x.EmailzListId).HasMaxLength(50);
        b.Property(x => x.EmailzGroupId).HasMaxLength(50);
        b.ToTable("Overlays");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Template).HasMaxLength(30).IsRequired();
        b.Property(x => x.CloseLinkText).HasMaxLength(200);
        b.Property(x => x.Trigger).HasMaxLength(200);
        b.Property(x => x.ScrollTo).HasMaxLength(50);
        b.Property(x => x.Screens).HasMaxLength(30).IsRequired();
        b.Property(x => x.BannerHeight).HasMaxLength(50);
        b.Property(x => x.MaskColor).HasMaxLength(50);
        b.Property(x => x.BodyColor).HasMaxLength(50);
        b.Property(x => x.BodyBorder).HasMaxLength(100);
        b.Property(x => x.BodyBorderRadius).HasMaxLength(50);
        b.Property(x => x.BodyMaxWidth).HasMaxLength(50);
        b.Property(x => x.BodyTextColor).HasMaxLength(50);
        b.Property(x => x.BodyHeadersColor).HasMaxLength(50);
        b.Property(x => x.BodyLinkColor).HasMaxLength(50);
        b.Property(x => x.Url).HasMaxLength(1000);
        b.Property(x => x.CssClass).HasMaxLength(200);
        b.HasOne(x => x.Campaign).WithMany(c => c.Overlays).HasForeignKey(x => x.CampaignId).OnDelete(DeleteBehavior.Cascade);
        LayoutConfig.MediaRef(b, x => x.BackgroundImageMedia, x => x.BackgroundImageMediaId);
        LayoutConfig.MediaRef(b, x => x.MainImageMedia, x => x.MainImageMediaId);
        b.HasQueryFilter(x => !x.Deleted);
    }
}
