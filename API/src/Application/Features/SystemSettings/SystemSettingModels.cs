using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

public class SystemSettingDto
{
    public Guid Id { get; set; }
    public Guid? StoreId { get; set; }
    public string Scope { get; set; } = SystemSettingScopes.System;
    public string Tab { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public string? GroupColor { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Value { get; set; }
    public string? Helper { get; set; }
    public string Type { get; set; } = SystemSettingTypes.Field;
    public string? OptionsSelect { get; set; }
    /// <summary>Parsed <see cref="OptionsSelect"/> for dropdowns.</summary>
    public IReadOnlyList<SystemSettingOptionDto> Options { get; set; } = Array.Empty<SystemSettingOptionDto>();
    public string Size { get; set; } = SystemSettingSizes.Half;
    public int Sort { get; set; }
    public bool Restricted { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>True when the current admin may not change the value (Restricted and not a SuperAdmin).</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Where the value really lives when another admin page owns it (e.g. "Branding → Social links"); null otherwise.</summary>
    public string? LinkedTo { get; set; }

    /// <summary>Store view only: no store row exists, so the "all stores" value shown here applies.</summary>
    public bool Inherited { get; set; }

    /// <summary>Store view only: this store row overrides an "all stores" default (it can be reset).</summary>
    public bool OverridesDefault { get; set; }

    public static SystemSettingDto From(SystemSetting s) => new()
    {
        Id = s.Id,
        StoreId = s.StoreId,
        Scope = s.Scope,
        Tab = s.Tab,
        Group = s.Group,
        GroupColor = s.GroupColor,
        Name = s.Name,
        Code = s.Code,
        Value = s.Value,
        Helper = s.Helper,
        Type = s.Type,
        OptionsSelect = s.OptionsSelect,
        Options = SystemSettingOptions.Parse(s.OptionsSelect),
        Size = s.Size,
        Sort = s.Sort,
        Restricted = s.Restricted,
        UpdatedAtUtc = s.UpdatedOnUtc,
    };
}

public record SystemSettingOptionDto(string Value, string Label);

public static class SystemSettingOptions
{
    /// <summary>Allowed group header colours; empty = black (PHP default).</summary>
    public static readonly string[] GroupColors = { "", "green", "blue", "red", "orange", "purple" };

    /// <summary>Parses the PHP format <c>VALUE, LABEL | VALUE, LABEL</c>; a bare VALUE is its own label.</summary>
    public static IReadOnlyList<SystemSettingOptionDto> Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<SystemSettingOptionDto>();
        return raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(opt =>
            {
                var comma = opt.IndexOf(',');
                return comma < 0
                    ? new SystemSettingOptionDto(opt, opt)
                    : new SystemSettingOptionDto(opt[..comma].Trim(), opt[(comma + 1)..].Trim());
            })
            .Where(o => o.Value.Length > 0)
            .ToList();
    }

    /// <summary>Key used in the settings change history for a system setting value.</summary>
    public static string HistoryKey(string code, Guid? storeId, string scope = SystemSettingScopes.System)
        => storeId is { } id ? $"{scope}.{code}#{id:N}" : $"{scope}.{code}";

    public static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
