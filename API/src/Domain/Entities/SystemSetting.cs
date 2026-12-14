using HKPartsEcommerce.Domain.Common;

namespace HKPartsEcommerce.Domain.Entities;

/// <summary>
/// An admin-defined system setting (PHP <c>settings_system</c>). Each row carries both its definition
/// (label, tab, group, input type, dropdown options, layout) and its value, so super-admins can add
/// new settings from the UI and code reads them by <see cref="Code"/>.
/// <para><see cref="StoreId"/> null = the default for every store; a store row with the same code
/// overrides it for that store.</para>
/// </summary>
public class SystemSetting : AuditableEntity
{
    public Guid? StoreId { get; set; }

    /// <summary>
    /// Which settings page the row belongs to: <see cref="SystemSettingScopes.System"/> (PHP <c>settings_system</c>,
    /// Settings → System) or <see cref="SystemSettingScopes.Global"/> (PHP <c>settings_global</c>, Settings → Global).
    /// Codes are unique across both, so code reads them the same way.
    /// </summary>
    public string Scope { get; set; } = SystemSettingScopes.System;

    /// <summary>PHP "Restricted": only a SuperAdmin may change the value (others see it read-only).</summary>
    public bool Restricted { get; set; }

    /// <summary>Tab the setting is shown on.</summary>
    public string Tab { get; set; } = string.Empty;

    /// <summary>Group (sub-header) inside the tab.</summary>
    public string Group { get; set; } = string.Empty;

    /// <summary>Header colour of the group: empty (black), green, blue, red, orange or purple.</summary>
    public string? GroupColor { get; set; }

    /// <summary>Label shown to admins.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Stable key code reads the value by (lowercase letters, digits, underscores).</summary>
    public string Code { get; set; } = string.Empty;

    public string? Value { get; set; }

    /// <summary>Helper text under the input.</summary>
    public string? Helper { get; set; }

    /// <summary>field (single-line text), area (multi-line text) or select (dropdown).</summary>
    public string Type { get; set; } = SystemSettingTypes.Field;

    /// <summary>Dropdown options for <c>select</c>: <c>VALUE, LABEL | VALUE, LABEL</c>.</summary>
    public string? OptionsSelect { get; set; }

    /// <summary>half or full width.</summary>
    public string Size { get; set; } = SystemSettingSizes.Half;

    public int Sort { get; set; }
}

public static class SystemSettingScopes
{
    public const string System = "system";
    public const string Global = "global";
    public static readonly string[] All = { System, Global };
}

public static class SystemSettingTypes
{
    public const string Field = "field";
    public const string Area = "area";
    public const string Select = "select";
    public static readonly string[] All = { Field, Area, Select };
}

public static class SystemSettingSizes
{
    public const string Half = "half";
    public const string Full = "full";
    public static readonly string[] All = { Half, Full };
}
