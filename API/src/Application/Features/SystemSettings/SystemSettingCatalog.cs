using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// The built-in system settings of the PHP site (<c>EzSeedCore</c> 3.4 and 6.1). They tune the admin editors of
/// CMS → Pages (and page drafts), Layout → Marketing Panels and Layout → CTAs: a <c>*_label</c> replaces a field's
/// label, a <c>*_helper</c> adds text under it, and a <c>*_hide_*</c> switch (0/1) hides the field. Blank = the
/// editor's own label. Seeded as "all stores" defaults at startup (and in db-script 59); admins can still add,
/// edit or delete definitions afterwards.
/// </summary>
public static class SystemSettingCatalog
{
    public const string ContentTab = "Content";
    public const string MarketingTab = "Marketing";

    /// <summary>Code prefixes the CMS / Layout editors read (see <see cref="GetEditorFieldSettingsQuery"/>).</summary>
    public static readonly string[] EditorPrefixes = { "page_", "panels_", "ctas_" };

    private const string YesNo = "0,No|1,Yes";

    public static IReadOnlyList<SystemSetting> Build()
    {
        var list = new List<SystemSetting>();

        // ---- Content tab: CMS → Pages editor (also the page draft dialog) ----
        const string pageLabels = "Page Labels / Helpers";
        var page = new (string Key, string Name, string Default)[]
        {
            ("class", "Class", "Custom class"),
            ("short", "Short", "Short description"),
            ("body", "Body", "Body"),
            ("image1", "Image 1", "Header image"),
            ("image2", "Image 2", "Secondary image"),
            ("embed", "Embed", "Embed object"),
        };
        var sort = 1;
        foreach (var f in page)
        {
            list.Add(Text(ContentTab, pageLabels, "blue", $"{f.Name} Label", $"page_{f.Key}_label", sort++,
                $"Pages editor. Blank = \"{f.Default}\"."));
            list.Add(Text(ContentTab, pageLabels, "blue", $"{f.Name} Helper", $"page_{f.Key}_helper", sort++,
                $"Pages editor: text shown under the {f.Default.ToLowerInvariant()} field."));
        }

        const string pageHide = "Page Hide Fields";
        sort = 1;
        foreach (var (key, name) in new[] { ("class", "Class"), ("short", "Short"), ("image1", "Image 1"), ("image2", "Image 2"), ("embed", "Embed") })
            list.Add(Switch(ContentTab, pageHide, $"Hide {name}", $"page_hide_{key}", sort++, "Hides the field on the Pages editor."));

        // ---- Marketing tab: Layout → Marketing Panels editor ----
        const string panelLabels = "Panels Labels / Helpers";
        var panel = new (string Key, string Name, string Default)[]
        {
            ("class", "Class", "Custom class"),
            ("caption", "Caption", "Caption"),
            ("image1", "Image 1", "Panel image"),
            ("image2", "Image 2", "Secondary image"),
            ("video", "Video", "Video URL"),
            ("upload", "Upload", "Downloadable file"),
        };
        sort = 1;
        foreach (var f in panel)
        {
            list.Add(Text(MarketingTab, panelLabels, "red", $"{f.Name} Label", $"panels_{f.Key}_label", sort++,
                $"Marketing Panels editor. Blank = \"{f.Default}\"."));
            list.Add(Text(MarketingTab, panelLabels, "red", $"{f.Name} Helper", $"panels_{f.Key}_helper", sort++,
                $"Marketing Panels editor: text shown under the {f.Default.ToLowerInvariant()} field."));
        }

        // ---- Marketing tab: Layout → CTAs editor ----
        const string ctaLabels = "CTAs Labels / Helpers";
        var cta = new (string Key, string Name, string Default)[]
        {
            ("class", "Class", "Custom class"),
            ("content", "Content", "Content"),
            ("image1", "Image 1", "Image"),
            ("image2", "Image 2", "Secondary image"),
        };
        sort = 1;
        foreach (var f in cta)
        {
            list.Add(Text(MarketingTab, ctaLabels, "orange", $"{f.Name} Label", $"ctas_{f.Key}_label", sort++,
                $"CTAs editor. Blank = \"{f.Default}\"."));
            list.Add(Text(MarketingTab, ctaLabels, "orange", $"{f.Name} Helper", $"ctas_{f.Key}_helper", sort++,
                $"CTAs editor: text shown under the {f.Default.ToLowerInvariant()} field."));
        }

        // PHP keeps both editors' hide switches in one group: CTAs first (sort 1-4), then panels (5-7).
        const string marketingHide = "Marketing Hide Fields";
        list.Add(Switch(MarketingTab, marketingHide, "Hide CTAs Class", "ctas_hide_class", 1, "Hides the field on the CTAs editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide CTAs Content", "ctas_hide_content", 2, "Hides the field on the CTAs editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide CTAs Image 1", "ctas_hide_image1", 3, "Hides the field on the CTAs editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide CTAs Image 2", "ctas_hide_image2", 4, "Hides the field on the CTAs editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide Panels Class", "panels_hide_class", 5, "Hides the field on the Marketing Panels editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide Panels Caption", "panels_hide_caption", 6, "Hides the field on the Marketing Panels editor."));
        list.Add(Switch(MarketingTab, marketingHide, "Hide Panels Image 2", "panels_hide_image2", 7, "Hides the field on the Marketing Panels editor."));

        return list;
    }

    private static SystemSetting Text(string tab, string group, string color, string name, string code, int sort, string helper) => new()
    {
        Tab = tab, Group = group, GroupColor = color, Name = name, Code = code,
        Type = SystemSettingTypes.Field, Size = SystemSettingSizes.Half, Sort = sort, Helper = helper,
    };

    private static SystemSetting Switch(string tab, string group, string name, string code, int sort, string helper) => new()
    {
        Tab = tab, Group = group, GroupColor = "purple", Name = name, Code = code, Value = "0",
        Type = SystemSettingTypes.Select, OptionsSelect = YesNo, Size = SystemSettingSizes.Half, Sort = sort, Helper = helper,
    };
}
