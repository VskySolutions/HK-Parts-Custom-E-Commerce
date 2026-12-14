using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>Codes of the PHP global settings that .NET code reads (PHP <c>SettingsGlobal::getConfig</c>).</summary>
public static class GlobalSettingCodes
{
    public const string MetaTitleAppend = "meta_title_append";
    public const string MetaDescription = "meta_description";
    public const string MetaKeywords = "meta_keywords";
    public const string MetaImage = "meta_image";
    public const string OgSiteName = "og_site_name";

    public const string ContactFromName = "contact_from_name";
    public const string InternalFromEmail = "internal_from_email";
    public const string ExternalFromEmail = "external_from_email";
    public const string ContactToEmail = "contact_to_email";

    public const string ScriptsHead = "scripts_head";
    public const string ScriptsFooter = "scripts_footer";
    public const string ScriptsConfirm = "scripts_confirm";

    public const string GaEnabled = "ga_enabled";
    public const string GaId = "ga_id";
    public const string GaEcommerceEnabled = "ga_ecommerce_enabled";
    public const string GaEcommerceSkuLevel = "ga_ecommerce_sku_level";

    public const string ImageMaxWidth = "image_max_width";
    public const string Robots = GlobalSettingLinks.RobotsCode;

    /// <summary>PHP select value for "Enabled" in the GA dropdowns (2 = Disabled).</summary>
    public const string Enabled = "1";
}

/// <summary>
/// The 26 built-in global settings (the 25 live PHP rows plus og_site_name, which PHP added in core 3.2) of the PHP site (<c>settings_global</c>, Settings → Global), same groups,
/// colours, order, sizes, helpers and Restricted flags. Seeded as "all stores" definitions with blank values at
/// startup (and in the db-script); the PHP data migration (M01_Setup) copies the live values. Social URLs and robots.txt
/// are linked to Branding and SEO (see <see cref="GlobalSettingLinks"/>).
/// </summary>
public static class GlobalSettingCatalog
{
    private const string EnabledDisabled = "1,Enabled|2,Disabled";

    public static IReadOnlyList<SystemSetting> Build() => new List<SystemSetting>
    {
        Def("Default SEO", "red", 1, GlobalSettingCodes.MetaTitleAppend, "Meta Title Always Append", full: true,
            helper: "Added after every page title (with a space), e.g. \"| HK Parts Pro\"."),
        Def("Default SEO", null, 2, GlobalSettingCodes.MetaDescription, "Meta Description", full: true,
            helper: "Used on pages that have no meta description of their own."),
        Def("Default SEO", null, 3, GlobalSettingCodes.MetaKeywords, "Meta Keywords", full: true,
            helper: "Used on pages that have no meta keywords of their own."),
        Def("Default SEO", null, 4, GlobalSettingCodes.MetaImage, "Meta Image", full: true,
            helper: "Share image (og:image) for pages without one: an image URL or a site path such as /uploads/…"),
        Def("Default SEO", null, 5, GlobalSettingCodes.OgSiteName, "Open Graph Site Name", full: true,
            helper: "og:site_name on every page, e.g. the store name."),

        Def("General Contact", "green", 1, GlobalSettingCodes.ContactFromName, "Contact From Name", full: true,
            helper: "Sender name on the notification emails the website sends to staff."),
        Def("General Contact", null, 2, GlobalSettingCodes.InternalFromEmail, "Internal From Email Address",
            helper: "Use when receiving emails from the admin"),
        Def("General Contact", null, 3, GlobalSettingCodes.ExternalFromEmail, "External From Email Address",
            helper: "Use when sending emails to the public"),
        Def("General Contact", null, 4, GlobalSettingCodes.ContactToEmail, "Contact To Email Address",
            helper: "Who receives website notifications (contact form, comments). Separate several with commas."),

        Def("Global Script", "orange", 1, GlobalSettingCodes.ScriptsHead, "Head Scripts", type: SystemSettingTypes.Area, full: true, restricted: true,
            helper: "Available Variables: [google_analytics_id] (Always set below and use this variable for google tracking)"),
        Def("Global Script", null, 2, GlobalSettingCodes.ScriptsFooter, "Footer Scripts", type: SystemSettingTypes.Area, full: true, restricted: true,
            helper: "Available Variables: [google_analytics_id] (Always set below and use this variable for google tracking)"),
        Def("Global Script", null, 3, GlobalSettingCodes.ScriptsConfirm, "Order Confirmation Scripts", type: SystemSettingTypes.Area, full: true, restricted: true,
            helper: "Available Variables: [order_number], [customer_email], [sub_total], [grand_total], [tax_total], [discount_total], [coupon_code], [google_analytics_id]"),

        Def("Google Analytics", "purple", 1, GlobalSettingCodes.GaEnabled, "Enabled", type: SystemSettingTypes.Select, options: EnabledDisabled,
            helper: "Loads Google Analytics (gtag.js) with the ID below on every storefront page."),
        Def("Google Analytics", null, 2, GlobalSettingCodes.GaId, "ID", helper: "Measurement ID, e.g. G-XXXXXXXXXX"),
        Def("Google Analytics", null, 3, GlobalSettingCodes.GaEcommerceEnabled, "Ecommerce Tracking Enabled", type: SystemSettingTypes.Select, options: EnabledDisabled,
            helper: "Sends a purchase event with the order lines when an order is placed."),
        Def("Google Analytics", null, 4, GlobalSettingCodes.GaEcommerceSkuLevel, "Ecommerce Tracking SKU Level", type: SystemSettingTypes.Select,
            options: "master,Master SKU|sub,Subproduct SKU",
            helper: "For products with options, sets the SKU used to pass into analytics tracking"),

        Def("Image Default", null, 1, GlobalSettingCodes.ImageMaxWidth, "Max Image Width",
            helper: "1920 is the recommended max, 0 will not optimize images."),

        Def("Robots", "orange", 1, GlobalSettingCodes.Robots, "Robots.txt", type: SystemSettingTypes.Area, full: true,
            helper: "Served at /robots.txt (same as SEO → robots.txt). Blank = the built-in default."),

        Def("Social", "blue", 1, "social_facebook", "Facebook URL"),
        Def("Social", null, 2, "social_twitter", "Twitter URL"),
        Def("Social", null, 3, "social_google", "Google Plus URL"),
        Def("Social", null, 4, "social_youtube", "YouTube URL"),
        Def("Social", null, 5, "socail_instagram", "Instagram URL"),
        Def("Social", null, 6, "social_pinterest", "Pinterest URL"),
        Def("Social", null, 7, "social_linkedin", "LinkedIn URL"),
        Def("Social", null, 8, "social_flickr", "Flicker URL"),
    };

    private static SystemSetting Def(string group, string? color, int sort, string code, string name,
        string type = SystemSettingTypes.Field, bool full = false, bool restricted = false, string? helper = null, string? options = null) => new()
    {
        StoreId = null,
        Scope = SystemSettingScopes.Global,
        Tab = "Global",
        Group = group,
        GroupColor = color,
        Sort = sort,
        Code = code,
        Name = name,
        Type = type,
        Size = full ? SystemSettingSizes.Full : SystemSettingSizes.Half,
        Restricted = restricted,
        Helper = helper,
        OptionsSelect = options,
    };
}
