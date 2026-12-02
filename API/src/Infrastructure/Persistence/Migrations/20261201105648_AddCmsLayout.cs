using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HKPartsEcommerce.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCmsLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CMSComponents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Alias = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MenuIcon = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OrderBy = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrderDescending = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CMSContentBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Alias = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAlt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSContentBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSContentBlocks_Media_ImageMediaId",
                        column: x => x.ImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSCtas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UrlLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UrlTarget = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAlt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Image2MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Image2Alt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CssClass = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ActiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpireAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSCtas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSCtas_Media_Image2MediaId",
                        column: x => x.Image2MediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSCtas_Media_ImageMediaId",
                        column: x => x.ImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSMarketingPanels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CssClass = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Caption = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UrlLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UrlTarget = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAlt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Image2MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Image2Alt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    VideoUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Embed = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpireAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSMarketingPanels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSMarketingPanels_Media_Image2MediaId",
                        column: x => x.Image2MediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSMarketingPanels_Media_ImageMediaId",
                        column: x => x.ImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSMarketingPanels_Media_UploadMediaId",
                        column: x => x.UploadMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OverlayCampaigns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CookieLifeDays = table.Column<int>(type: "int", nullable: false),
                    DelayType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DelaySeconds = table.Column<int>(type: "int", nullable: false),
                    DelayPageViews = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LoginRequired = table.Column<bool>(type: "bit", nullable: false),
                    Targeting = table.Column<int>(type: "int", nullable: false),
                    ActiveFlag = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UrlWhitelist = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UrlBlacklist = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpireAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OverlayCampaigns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentCategories_CMSComponents_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "CMSComponents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CMSWidgets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CssClass = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Template = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FeaturedOnly = table.Column<bool>(type: "bit", nullable: false),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAlt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Image2MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Image2Alt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Embed = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Styles = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Scripts = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OrderBy = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    OrderDescending = table.Column<bool>(type: "bit", nullable: false),
                    Limit = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSWidgets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSWidgets_CMSComponents_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "CMSComponents",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSWidgets_Media_Image2MediaId",
                        column: x => x.Image2MediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSWidgets_Media_ImageMediaId",
                        column: x => x.ImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSCtaPages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CtaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSCtaPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSCtaPages_CMSCtas_CtaId",
                        column: x => x.CtaId,
                        principalTable: "CMSCtas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSCtaPages_CMSPages_PageId",
                        column: x => x.PageId,
                        principalTable: "CMSPages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OverlayCampaignPages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OverlayCampaignPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OverlayCampaignPages_CMSPages_PageId",
                        column: x => x.PageId,
                        principalTable: "CMSPages",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OverlayCampaignPages_OverlayCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "OverlayCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Overlays",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Template = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CloseShow = table.Column<bool>(type: "bit", nullable: false),
                    CloseOffClick = table.Column<bool>(type: "bit", nullable: false),
                    CloseLinkText = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Trigger = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ScrollTo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClickTracking = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Screens = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AgeRestriction = table.Column<int>(type: "int", nullable: true),
                    BannerHeight = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MaskColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyBorder = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BodyBorderRadius = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyMaxWidth = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyTextColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyHeadersColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BodyLinkColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Styles = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CssClass = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BackgroundImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MainImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Views = table.Column<int>(type: "int", nullable: false),
                    Conversions = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Overlays", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Overlays_Media_BackgroundImageMediaId",
                        column: x => x.BackgroundImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Overlays_Media_MainImageMediaId",
                        column: x => x.MainImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Overlays_OverlayCampaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalTable: "OverlayCampaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Subtitle = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Date2 = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VideoUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ImageMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImageAlt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Image2MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Image2Alt = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UrlLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UrlTarget = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DocumentMediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AltYn = table.Column<bool>(type: "bit", nullable: false),
                    Alt1 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Alt2 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Alt3 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Alt4 = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tags = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsFeatured = table.Column<bool>(type: "bit", nullable: false),
                    ActiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ExpireAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Deleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntries_CMSComponentCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CMSComponentCategories",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSComponentEntries_CMSComponents_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "CMSComponents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntries_Media_DocumentMediaId",
                        column: x => x.DocumentMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSComponentEntries_Media_Image2MediaId",
                        column: x => x.Image2MediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSComponentEntries_Media_ImageMediaId",
                        column: x => x.ImageMediaId,
                        principalTable: "Media",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSWidgetPages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WidgetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Heading = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CssClass = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSWidgetPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSWidgetPages_CMSPages_PageId",
                        column: x => x.PageId,
                        principalTable: "CMSPages",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CMSWidgetPages_CMSWidgets_WidgetId",
                        column: x => x.WidgetId,
                        principalTable: "CMSWidgets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentEntryCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntryCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryCategories_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryCategories_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentEntryPages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntryPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryPages_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryPages_CMSPages_PageId",
                        column: x => x.PageId,
                        principalTable: "CMSPages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CMSComponentEntryProducts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CMSComponentEntryProducts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryProducts_CMSComponentEntries_EntryId",
                        column: x => x.EntryId,
                        principalTable: "CMSComponentEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CMSComponentEntryProducts_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentCategories_ComponentId_DisplayOrder",
                table: "CMSComponentCategories",
                columns: new[] { "ComponentId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_CategoryId",
                table: "CMSComponentEntries",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_ComponentId_DisplayOrder",
                table: "CMSComponentEntries",
                columns: new[] { "ComponentId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_DocumentMediaId",
                table: "CMSComponentEntries",
                column: "DocumentMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_Image2MediaId",
                table: "CMSComponentEntries",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntries_ImageMediaId",
                table: "CMSComponentEntries",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryCategories_CategoryId",
                table: "CMSComponentEntryCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryCategories_EntryId_CategoryId",
                table: "CMSComponentEntryCategories",
                columns: new[] { "EntryId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryPages_EntryId_PageId",
                table: "CMSComponentEntryPages",
                columns: new[] { "EntryId", "PageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryPages_PageId_DisplayOrder",
                table: "CMSComponentEntryPages",
                columns: new[] { "PageId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryProducts_EntryId_ProductId",
                table: "CMSComponentEntryProducts",
                columns: new[] { "EntryId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponentEntryProducts_ProductId",
                table: "CMSComponentEntryProducts",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSComponents_Alias",
                table: "CMSComponents",
                column: "Alias",
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CMSContentBlocks_Alias",
                table: "CMSContentBlocks",
                column: "Alias",
                unique: true,
                filter: "[Deleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CMSContentBlocks_ImageMediaId",
                table: "CMSContentBlocks",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSCtaPages_CtaId_PageId",
                table: "CMSCtaPages",
                columns: new[] { "CtaId", "PageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSCtaPages_PageId_DisplayOrder",
                table: "CMSCtaPages",
                columns: new[] { "PageId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSCtas_DisplayOrder",
                table: "CMSCtas",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_CMSCtas_Image2MediaId",
                table: "CMSCtas",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSCtas_ImageMediaId",
                table: "CMSCtas",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSMarketingPanels_DisplayOrder",
                table: "CMSMarketingPanels",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_CMSMarketingPanels_Image2MediaId",
                table: "CMSMarketingPanels",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSMarketingPanels_ImageMediaId",
                table: "CMSMarketingPanels",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSMarketingPanels_UploadMediaId",
                table: "CMSMarketingPanels",
                column: "UploadMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgetPages_PageId_DisplayOrder",
                table: "CMSWidgetPages",
                columns: new[] { "PageId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgetPages_WidgetId_PageId",
                table: "CMSWidgetPages",
                columns: new[] { "WidgetId", "PageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgets_ComponentId",
                table: "CMSWidgets",
                column: "ComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgets_DisplayOrder",
                table: "CMSWidgets",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgets_Image2MediaId",
                table: "CMSWidgets",
                column: "Image2MediaId");

            migrationBuilder.CreateIndex(
                name: "IX_CMSWidgets_ImageMediaId",
                table: "CMSWidgets",
                column: "ImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_OverlayCampaignPages_CampaignId_PageId",
                table: "OverlayCampaignPages",
                columns: new[] { "CampaignId", "PageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OverlayCampaignPages_PageId",
                table: "OverlayCampaignPages",
                column: "PageId");

            migrationBuilder.CreateIndex(
                name: "IX_OverlayCampaigns_IsActive_ActiveAtUtc",
                table: "OverlayCampaigns",
                columns: new[] { "IsActive", "ActiveAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Overlays_BackgroundImageMediaId",
                table: "Overlays",
                column: "BackgroundImageMediaId");

            migrationBuilder.CreateIndex(
                name: "IX_Overlays_CampaignId",
                table: "Overlays",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_Overlays_MainImageMediaId",
                table: "Overlays",
                column: "MainImageMediaId");

            // Seed the five PHP Layout components (Media, Features, Testimonials, Product Blocks, Category
            // Banners) as definitions only — no entries. Idempotent on Alias. FieldsJson lists only the
            // enabled fields; the app merges the rest of the catalog in as disabled.
            SeedComponent(migrationBuilder, "3f6c1a10-5b1e-4c1e-9a01-000000000001", "Media", "media", "Title", "o_perm_media", "date", true, 0,
                "[{\"key\":\"slug\",\"enabled\":true,\"label\":\"URL slug\"},{\"key\":\"date\",\"enabled\":true,\"label\":\"Date\"},{\"key\":\"category\",\"enabled\":true,\"label\":\"Category\"},{\"key\":\"summary\",\"enabled\":true,\"label\":\"Summary\"},{\"key\":\"body\",\"enabled\":true,\"label\":\"Detail\"},{\"key\":\"image\",\"enabled\":true,\"label\":\"Image\"},{\"key\":\"video\",\"enabled\":true,\"label\":\"Video URL\"},{\"key\":\"url\",\"enabled\":true,\"label\":\"Link URL\"},{\"key\":\"document\",\"enabled\":true,\"label\":\"Document\"},{\"key\":\"tags\",\"enabled\":true,\"label\":\"Tags\"},{\"key\":\"featured\",\"enabled\":true,\"label\":\"Featured\"}]");
            SeedComponent(migrationBuilder, "3f6c1a10-5b1e-4c1e-9a01-000000000002", "Features", "features", "Feature", "o_push_pin", "sort", false, 1,
                "[{\"key\":\"summary\",\"enabled\":true,\"label\":\"Summary\"},{\"key\":\"image\",\"enabled\":true,\"label\":\"Image\"},{\"key\":\"alt1\",\"enabled\":true,\"label\":\"Icon class\",\"help\":\"Font Awesome class shown beside the feature, e.g. fa-truck\"},{\"key\":\"url\",\"enabled\":true,\"label\":\"Link URL\"}]");
            SeedComponent(migrationBuilder, "3f6c1a10-5b1e-4c1e-9a01-000000000003", "Testimonials", "testimonials", "Customer name", "o_chat", "sort", false, 2,
                "[{\"key\":\"subtitle\",\"enabled\":true,\"label\":\"Location / company\"},{\"key\":\"date\",\"enabled\":true,\"label\":\"Date\"},{\"key\":\"body\",\"enabled\":true,\"label\":\"Testimonial\"},{\"key\":\"image\",\"enabled\":true,\"label\":\"Photo\"},{\"key\":\"featured\",\"enabled\":true,\"label\":\"Featured\"}]");
            SeedComponent(migrationBuilder, "3f6c1a10-5b1e-4c1e-9a01-000000000004", "Product Blocks", "product-blocks", "Block name", "o_sell", "sort", false, 3,
                "[{\"key\":\"subtitle\",\"enabled\":true,\"label\":\"Heading\",\"help\":\"Shown above the products on the page\"},{\"key\":\"summary\",\"enabled\":true,\"label\":\"Summary\"},{\"key\":\"products\",\"enabled\":true,\"label\":\"Products\"},{\"key\":\"pages\",\"enabled\":true,\"label\":\"Pages\",\"help\":\"CMS pages this block of products appears on\"}]");
            SeedComponent(migrationBuilder, "3f6c1a10-5b1e-4c1e-9a01-000000000005", "Category Banners", "category-banners", "Banner name", "o_bookmark_border", "sort", false, 4,
                "[{\"key\":\"summary\",\"enabled\":true,\"label\":\"Caption\"},{\"key\":\"image\",\"enabled\":true,\"label\":\"Banner image\"},{\"key\":\"image2\",\"enabled\":true,\"label\":\"Mobile image\"},{\"key\":\"url\",\"enabled\":true,\"label\":\"Link URL\"},{\"key\":\"productCategories\",\"enabled\":true,\"label\":\"Show on categories\"}]");
        }

        private static void SeedComponent(MigrationBuilder mb, string id, string name, string alias, string nameLabel,
            string icon, string orderBy, bool orderDesc, int displayOrder, string fieldsJson)
        {
            static string Q(string s) => s.Replace("'", "''");
            mb.Sql($@"IF NOT EXISTS (SELECT 1 FROM [CMSComponents] WHERE [Alias] = N'{Q(alias)}' AND [Deleted] = 0)
INSERT INTO [CMSComponents] ([Id],[Name],[Alias],[NameLabel],[MenuIcon],[FieldsJson],[OrderBy],[OrderDescending],[DisplayOrder],[IsActive],[Deleted],[CreatedOnUtc],[UpdatedOnUtc])
VALUES ('{id}', N'{Q(name)}', N'{Q(alias)}', N'{Q(nameLabel)}', N'{Q(icon)}', N'{Q(fieldsJson)}', N'{Q(orderBy)}', {(orderDesc ? 1 : 0)}, {displayOrder}, 1, 0, SYSUTCDATETIME(), SYSUTCDATETIME());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CMSComponentEntryCategories");

            migrationBuilder.DropTable(
                name: "CMSComponentEntryPages");

            migrationBuilder.DropTable(
                name: "CMSComponentEntryProducts");

            migrationBuilder.DropTable(
                name: "CMSContentBlocks");

            migrationBuilder.DropTable(
                name: "CMSCtaPages");

            migrationBuilder.DropTable(
                name: "CMSMarketingPanels");

            migrationBuilder.DropTable(
                name: "CMSWidgetPages");

            migrationBuilder.DropTable(
                name: "OverlayCampaignPages");

            migrationBuilder.DropTable(
                name: "Overlays");

            migrationBuilder.DropTable(
                name: "CMSComponentEntries");

            migrationBuilder.DropTable(
                name: "CMSCtas");

            migrationBuilder.DropTable(
                name: "CMSWidgets");

            migrationBuilder.DropTable(
                name: "OverlayCampaigns");

            migrationBuilder.DropTable(
                name: "CMSComponentCategories");

            migrationBuilder.DropTable(
                name: "CMSComponents");
        }
    }
}
