using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

// PHP component "Extra Fields" / "Extra Category Fields" tabs, entry hours, related components and security.
// The PHP table had one column per slot (alt5…alt20, alt_wysiwyg1…10, select1…10 …); here the slot settings are
// one JSON list on the component and the values one JSON object on the entry / category.

/// <summary>One extra-field slot of a component: on/off, label, help, and type-specific settings.</summary>
public class CmsExtraFieldDto
{
    public string Key { get; set; } = string.Empty;
    /// <summary>text | wysiwyg | yesno | select | upload | textarea (fixed per key).</summary>
    public string Type { get; set; } = "text";
    public bool Enabled { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Help { get; set; }
    /// <summary>Selects only: "dropdown" (one value) or "checkboxes" (several, stored comma-separated).</summary>
    public string? SelectType { get; set; }
    /// <summary>Selects only, PHP format: <c>VALUE, LABEL | VALUE, LABEL</c>.</summary>
    public string? Options { get; set; }
    /// <summary>WYSIWYG / text area only: the entry form also gets a heading input (PHP *_heading_show).</summary>
    public bool ShowHeading { get; set; }
}

public static class CmsExtraFields
{
    public const string Text = "text", Wysiwyg = "wysiwyg", YesNo = "yesno", Select = "select", Upload = "upload", TextArea = "textarea";

    private static IEnumerable<(string Key, string Type, string Label)> Range(string prefix, string type, string label, int from, int to)
        => Enumerable.Range(from, to - from + 1).Select(i => ($"{prefix}{i}", type, $"{label} {i}"));

    /// <summary>
    /// Entry slots. Alternative text 1–4 and Yes/No 1 are the long-standing entry columns (alt1–alt4, altYn in the
    /// field list), so the extra slots start at alt5 and yn2 — exactly as the PHP Extra Fields tab numbers them.
    /// </summary>
    public static readonly IReadOnlyList<(string Key, string Type, string Label)> EntryCatalog =
        Range("alt", Text, "Alternative", 5, 20)
            .Concat(Range("wysiwyg", Wysiwyg, "WYSIWYG", 1, 10))
            .Concat(Range("yn", YesNo, "Yes/No", 2, 5))
            .Concat(Range("select", Select, "Select", 1, 10))
            .Concat(Range("upload", Upload, "Upload", 1, 10))
            .Concat(Range("text", TextArea, "Text area", 1, 5))
            .ToList();

    /// <summary>Category slots (PHP components_category_config).</summary>
    public static readonly IReadOnlyList<(string Key, string Type, string Label)> CategoryCatalog =
        Range("alt", Text, "Alternative", 1, 10)
            .Concat(Range("wysiwyg", Wysiwyg, "WYSIWYG", 1, 10))
            .Concat(Range("select", Select, "Select", 1, 10))
            .Concat(Range("upload", Upload, "Upload", 1, 5))
            .Concat(Range("text", TextArea, "Text area", 1, 5))
            .ToList();

    /// <summary>CMS page attribute slots (PHP content_pages alt1–10, wysiwyg1–10, select1–10, text1–10, upload1–10),
    /// configured once for all pages under CMS → Pages → Page attributes.</summary>
    public static readonly IReadOnlyList<(string Key, string Type, string Label)> PageCatalog =
        Range("alt", Text, "Alternative", 1, 10)
            .Concat(Range("wysiwyg", Wysiwyg, "Alternative WYSIWYG", 1, 10))
            .Concat(Range("select", Select, "Select", 1, 10))
            .Concat(Range("text", TextArea, "Textarea", 1, 10))
            .Concat(Range("upload", Upload, "Upload", 1, 10))
            .ToList();

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Stored JSON merged over the catalog (unknown keys dropped, missing keys come back disabled).</summary>
    public static List<CmsExtraFieldDto> Parse(string? json, IReadOnlyList<(string Key, string Type, string Label)> catalog)
    {
        List<CmsExtraFieldDto>? stored = null;
        try { stored = JsonSerializer.Deserialize<List<CmsExtraFieldDto>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, Json); }
        catch (JsonException) { /* corrupt config → defaults */ }
        return Normalise(stored, catalog);
    }

    public static string Serialize(IEnumerable<CmsExtraFieldDto>? fields, IReadOnlyList<(string Key, string Type, string Label)> catalog)
        => JsonSerializer.Serialize(Normalise(fields, catalog), Json);

    private static List<CmsExtraFieldDto> Normalise(IEnumerable<CmsExtraFieldDto>? fields, IReadOnlyList<(string Key, string Type, string Label)> catalog)
    {
        var byKey = (fields ?? Enumerable.Empty<CmsExtraFieldDto>())
            .Where(f => !string.IsNullOrEmpty(f.Key))
            .GroupBy(f => f.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        return catalog.Select(c =>
        {
            byKey.TryGetValue(c.Key, out var f);
            return new CmsExtraFieldDto
            {
                Key = c.Key,
                Type = c.Type,
                Enabled = f?.Enabled ?? false,
                Label = string.IsNullOrWhiteSpace(f?.Label) ? c.Label : f!.Label.Trim(),
                Help = string.IsNullOrWhiteSpace(f?.Help) ? null : f!.Help!.Trim(),
                SelectType = c.Type == Select ? (f?.SelectType == "checkboxes" ? "checkboxes" : "dropdown") : null,
                Options = c.Type == Select && !string.IsNullOrWhiteSpace(f?.Options) ? f!.Options!.Trim() : null,
                ShowHeading = (c.Type == Wysiwyg || c.Type == TextArea) && (f?.ShowHeading ?? false),
            };
        }).ToList();
    }

    /// <summary>Parses PHP select options <c>VALUE, LABEL | VALUE, LABEL</c> (a bare VALUE is its own label).</summary>
    public static List<(string Value, string Label)> ParseOptions(string? options)
        => (options ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(o =>
            {
                var comma = o.IndexOf(',');
                return comma < 0 ? (o, o) : (o[..comma].Trim(), o[(comma + 1)..].Trim());
            })
            .Where(o => o.Item1.Length > 0)
            .ToList();

    // ---- values ---------------------------------------------------------------------------------------------

    public static Dictionary<string, string?> ParseValues(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(StringComparer.OrdinalIgnoreCase);
        try
        {
            var d = JsonSerializer.Deserialize<Dictionary<string, string?>>(json, Json);
            return d is null ? new(StringComparer.OrdinalIgnoreCase) : new(d, StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException) { return new(StringComparer.OrdinalIgnoreCase); }
    }

    /// <summary>
    /// Keeps only catalog keys (+ "{key}Heading" for WYSIWYG / text areas), trims, drops blanks. Values of disabled
    /// slots are kept so switching a slot off and on again loses nothing (as in PHP, where the column stayed).
    /// </summary>
    public static string? SerializeValues(IDictionary<string, string?>? values, IReadOnlyList<(string Key, string Type, string Label)> catalog)
    {
        if (values is null || values.Count == 0) return null;
        // incoming key (any case) → (stored key, type)
        var allowed = new Dictionary<string, (string Key, string Type)>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in catalog)
        {
            allowed[c.Key] = (c.Key, c.Type);
            if (c.Type is Wysiwyg or TextArea) allowed[c.Key + "Heading"] = (c.Key + "Heading", Text);
        }

        var clean = new SortedDictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (k, v) in values)
        {
            if (!allowed.TryGetValue(k, out var slot) || string.IsNullOrWhiteSpace(v)) continue;
            var value = v.Trim();
            if (slot.Type == YesNo) value = value is "1" or "true" or "True" or "yes" or "Yes" ? "1" : "0";
            if (slot.Type == Upload && !Guid.TryParse(value, out _)) continue;
            clean[slot.Key] = value;
        }
        return clean.Count == 0 ? null : JsonSerializer.Serialize(clean, Json);
    }

    /// <summary>Upload slot values → their Media rows, for every dictionary passed in (one DB round-trip).</summary>
    public static async Task<Dictionary<Guid, CmsUploadRefDto>> LoadUploadsAsync(
        IApplicationDbContext db, IEnumerable<IDictionary<string, string?>> valueSets, CancellationToken ct)
    {
        var ids = valueSets.SelectMany(v => v)
            .Where(kv => kv.Key.StartsWith("upload", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(kv.Value, out _))
            .Select(kv => Guid.Parse(kv.Value!)).Distinct().ToList();
        if (ids.Count == 0) return new();
        return await db.Media.AsNoTracking().Where(m => ids.Contains(m.Id))
            .Select(m => new CmsUploadRefDto { MediaId = m.Id, Url = m.Url, FileName = m.OriginalFileName, ContentType = m.MimeType })
            .ToDictionaryAsync(m => m.MediaId, ct);
    }

    /// <summary>Filled-in values of the enabled slots, ready for the website (select labels, Yes/No, upload URLs).</summary>
    public static List<CmsPublicExtraFieldDto> ToPublic(
        IEnumerable<CmsExtraFieldDto> enabled, IDictionary<string, string?> values, IReadOnlyDictionary<Guid, CmsUploadRefDto> media)
    {
        var list = new List<CmsPublicExtraFieldDto>();
        foreach (var x in enabled)
        {
            var raw = values.TryGetValue(x.Key, out var r) ? r : null;
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var item = new CmsPublicExtraFieldDto
            {
                Key = x.Key, Type = x.Type, Label = x.Label, Value = raw,
                Heading = x.ShowHeading && values.TryGetValue(x.Key + "Heading", out var hd) ? hd : null,
            };
            switch (x.Type)
            {
                case YesNo:
                    item.Display = raw == "1" ? "Yes" : "No";
                    break;
                case Select:
                    var options = ParseOptions(x.Options);
                    string LabelOf(string val) => options.Where(o => o.Value == val).Select(o => o.Label).FirstOrDefault() ?? val;
                    item.Display = string.Join(", ", raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(LabelOf));
                    break;
                case Upload:
                    if (!Guid.TryParse(raw, out var mid) || !media.TryGetValue(mid, out var m)) continue;
                    item.Value = null; item.Url = m.Url; item.FileName = m.FileName; item.ContentType = m.ContentType;
                    break;
                default:
                    item.Display = raw;
                    break;
            }
            list.Add(item);
        }
        return list;
    }

    public static Dictionary<string, CmsUploadRefDto> UploadsFor(IDictionary<string, string?> values, IReadOnlyDictionary<Guid, CmsUploadRefDto> media)
    {
        var result = new Dictionary<string, CmsUploadRefDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var (k, v) in values)
            if (k.StartsWith("upload", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(v, out var id) && media.TryGetValue(id, out var m))
                result[k] = m;
        return result;
    }
}

public class CmsUploadRefDto
{
    public Guid MediaId { get; set; }
    public string? Url { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
}

/// <summary>Opening hours for one day (PHP {day}_hours_start/_end, {day}_lunch_start/_end). Times are "HH:mm".</summary>
public class CmsHoursDto
{
    /// <summary>sunday … saturday.</summary>
    public string Day { get; set; } = string.Empty;
    public string? Start { get; set; }
    public string? End { get; set; }
    public string? LunchStart { get; set; }
    public string? LunchEnd { get; set; }
}

public static class CmsHours
{
    public static readonly string[] Days = { "sunday", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday" };

    public static List<CmsHoursDto> Parse(string? json)
    {
        List<CmsHoursDto>? stored = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            try { stored = JsonSerializer.Deserialize<List<CmsHoursDto>>(json, CmsExtraFields.Json); }
            catch (JsonException) { /* corrupt → empty week */ }
        }
        return Days.Select(d => stored?.FirstOrDefault(h => string.Equals(h.Day, d, StringComparison.OrdinalIgnoreCase)) is { } h
            ? new CmsHoursDto { Day = d, Start = h.Start, End = h.End, LunchStart = h.LunchStart, LunchEnd = h.LunchEnd }
            : new CmsHoursDto { Day = d }).ToList();
    }

    public static string? Serialize(IEnumerable<CmsHoursDto>? hours)
    {
        if (hours is null) return null;
        var week = Days.Select(d => hours.FirstOrDefault(h => string.Equals(h.Day, d, StringComparison.OrdinalIgnoreCase)) is { } h
            ? new CmsHoursDto { Day = d, Start = Time(h.Start), End = Time(h.End), LunchStart = Time(h.LunchStart), LunchEnd = Time(h.LunchEnd) }
            : new CmsHoursDto { Day = d }).ToList();
        return week.All(h => h.Start is null && h.End is null && h.LunchStart is null && h.LunchEnd is null)
            ? null : JsonSerializer.Serialize(week, CmsExtraFields.Json);
    }

    /// <summary>Accepts "9:00", "09:00" or "09:00:00"; anything else is dropped.</summary>
    public static string? Time(string? value)
        => TimeOnly.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out var t) ? t.ToString("HH:mm") : null;
}

/// <summary>A component related to this one (PHP components_siblings); its entries can be linked on the entry form.</summary>
public class CmsRelatedComponentDto
{
    public Guid ComponentId { get; set; }
    /// <summary>PHP is_sortable: the linked entries keep a manual order.</summary>
    public bool IsSortable { get; set; }
}

public static class CmsRelatedComponents
{
    public static List<CmsRelatedComponentDto> Parse(string? json)
    {
        try { return JsonSerializer.Deserialize<List<CmsRelatedComponentDto>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, CmsExtraFields.Json) ?? new(); }
        catch (JsonException) { return new(); }
    }

    public static List<Guid> ParseIds(string? json)
    {
        try { return JsonSerializer.Deserialize<List<Guid>>(string.IsNullOrWhiteSpace(json) ? "[]" : json, CmsExtraFields.Json) ?? new(); }
        catch (JsonException) { return new(); }
    }
}

/// <summary>
/// PHP component security (Classes/RestrictedFiles): a visitor passes when the named cookie exists and — if a value is
/// set — equals it. The .NET API has no server session, so the "session" type is checked against a cookie of the same
/// name as well (set it from whatever grants access, e.g. a login or gate page).
/// </summary>
public static class CmsComponentSecurity
{
    public const int None = 0, AllEntries = 1, FilesOnly = 2;

    public static bool Passes(CMSComponent c, IReadOnlyDictionary<string, string>? cookies)
    {
        if (c.SecurityLevel == None || string.IsNullOrWhiteSpace(c.SecurityCheckName)) return true;
        if (cookies is null || !cookies.TryGetValue(c.SecurityCheckName.Trim(), out var value)) return false;
        return string.IsNullOrEmpty(c.SecurityCheckValue) || value == c.SecurityCheckValue;
    }

    public static string DefaultMessage => "You do not have access to this content.";
}
