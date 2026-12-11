using FluentValidation;
using MediatR;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Settings;

// ---------------------------------------------------------------------------------------------------------
// Catalog Config (PHP parity: Settings → Catalog → Catalog Config, /echo/settings/catalog). One page, four
// groups: general catalog, reviews, search, admin product list. Stored as PlatformSettings; the Yotpo key and
// secret are encrypted with the credential vault.
// ---------------------------------------------------------------------------------------------------------

public static class CatalogSettingKeys
{
    public const string UseInventory = "Catalog.UseInventory"; // shared with Checkout Settings
    public const string ShowOutOfStock = "Catalog.ShowOutOfStock";
    public const string LowStockNotify = "Catalog.LowStockNotify";
    public const string LowStockEmail = "Catalog.LowStockEmail";
    public const string BackInStockNotify = "Catalog.BackInStockNotify";
    public const string BrandPages = "Catalog.BrandPages";
    public const string AllowBackorders = "Catalog.AllowBackorders";
    public const string BackorderMessage = "Catalog.BackorderMessage";
    public const string CartExpirationMinutes = "Catalog.CartExpirationMinutes";
    public const string RemoveCartOnLogout = "Catalog.RemoveCartOnLogout";
    public const string ShowYouMayAlsoLike = "Catalog.ShowYouMayAlsoLike"; // storefront "You May Also Like" rows

    public const string ReviewRequireApproval = "Reviews.RequireApproval";
    public const string ReviewNotify = "Reviews.Notify";
    public const string ReviewNotifyEmail = "Reviews.NotifyEmail";
    public const string ReviewAllowImages = "Reviews.AllowImages";
    public const string ReviewAllowVideo = "Reviews.AllowVideo";

    public const string YotpoEnabled = "Yotpo.Enabled";
    public const string YotpoStartingOrderId = "Yotpo.StartingOrderId";
    public const string YotpoApiKey = "Yotpo.ApiKey";
    public const string YotpoApiSecret = "Yotpo.ApiSecret";

    public const string SearchType = "Search.Type";
    public const string SearchFuzziness = "Search.Fuzziness";
    public const string SearchFields = "Search.Fields";
    public const string SearchMaxResults = "Search.MaxResults";

    public const string AdminDefaultSort = "Admin.Products.DefaultSort";
    public const string AdminDefaultSortDir = "Admin.Products.DefaultSortDir";
    public const string AdminGridFields = "Admin.Products.GridFields";
}

public class CatalogSettingsDto
{
    // General
    public bool UseInventory { get; set; } = true;
    public bool ShowOutOfStock { get; set; } = true;
    public bool LowStockNotify { get; set; }
    public string? LowStockEmail { get; set; }
    public bool BackInStockNotify { get; set; }
    public bool BrandPages { get; set; } = true;
    public bool AllowBackorders { get; set; }
    public string? BackorderMessage { get; set; }
    public int? CartExpirationMinutes { get; set; }
    public bool RemoveCartOnLogout { get; set; }
    /// <summary>Show the "You May Also Like" row on category and product pages.</summary>
    public bool ShowYouMayAlsoLike { get; set; } = true;

    // Reviews
    public bool ReviewRequireApproval { get; set; } = true;
    public bool ReviewNotify { get; set; }
    public string? ReviewNotifyEmail { get; set; }
    public bool ReviewAllowImages { get; set; }
    public bool ReviewAllowVideo { get; set; }

    // Yotpo
    public bool YotpoEnabled { get; set; }
    public string? YotpoStartingOrderId { get; set; }
    public bool HasYotpoApiKey { get; set; }
    public bool HasYotpoApiSecret { get; set; }

    // Search
    public string SearchType { get; set; } = "standard";
    public int? SearchFuzziness { get; set; }
    public string? SearchFields { get; set; }
    public int? SearchMaxResults { get; set; }

    // Admin product list
    public string AdminDefaultSort { get; set; } = "name";
    public string AdminDefaultSortDir { get; set; } = "asc";
    public List<string> AdminGridFields { get; set; } = new();
}

/// <summary>Reads the catalog settings with their defaults (used by the page and by the code they steer).</summary>
public static class CatalogSettingsReader
{
    public static readonly string[] GridFieldOptions =
        { "sku", "name", "stock", "ebay", "type", "status", "images", "variants", "attachments", "created", "updated", "link" };
    public static readonly string[] SortOptions = { "name", "sku", "price", "stock", "created", "updated" };
    public static readonly string[] SearchTypes = { "standard", "fuzzy" };

    public static async Task<CatalogSettingsDto> ReadAsync(ISettingsService s, CancellationToken ct)
    {
        async Task<string?> V(string k) => await s.GetValueAsync(k, ct);
        async Task<bool> B(string k, bool def)
        {
            var v = await V(k);
            return v is null ? def : v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
        }
        async Task<int?> I(string k) => int.TryParse(await V(k), out var n) ? n : null;

        var grid = await V(CatalogSettingKeys.AdminGridFields);
        return new CatalogSettingsDto
        {
            UseInventory = await B(CatalogSettingKeys.UseInventory, true),
            ShowOutOfStock = await B(CatalogSettingKeys.ShowOutOfStock, true),
            LowStockNotify = await B(CatalogSettingKeys.LowStockNotify, false),
            LowStockEmail = await V(CatalogSettingKeys.LowStockEmail),
            BackInStockNotify = await B(CatalogSettingKeys.BackInStockNotify, false),
            BrandPages = await B(CatalogSettingKeys.BrandPages, true),
            AllowBackorders = await B(CatalogSettingKeys.AllowBackorders, false),
            BackorderMessage = await V(CatalogSettingKeys.BackorderMessage),
            CartExpirationMinutes = await I(CatalogSettingKeys.CartExpirationMinutes),
            RemoveCartOnLogout = await B(CatalogSettingKeys.RemoveCartOnLogout, false),
            ShowYouMayAlsoLike = await B(CatalogSettingKeys.ShowYouMayAlsoLike, true),
            ReviewRequireApproval = await B(CatalogSettingKeys.ReviewRequireApproval, true),
            ReviewNotify = await B(CatalogSettingKeys.ReviewNotify, false),
            ReviewNotifyEmail = await V(CatalogSettingKeys.ReviewNotifyEmail),
            ReviewAllowImages = await B(CatalogSettingKeys.ReviewAllowImages, false),
            ReviewAllowVideo = await B(CatalogSettingKeys.ReviewAllowVideo, false),
            YotpoEnabled = await B(CatalogSettingKeys.YotpoEnabled, false),
            YotpoStartingOrderId = await V(CatalogSettingKeys.YotpoStartingOrderId),
            HasYotpoApiKey = !string.IsNullOrWhiteSpace(await V(CatalogSettingKeys.YotpoApiKey)),
            HasYotpoApiSecret = !string.IsNullOrWhiteSpace(await V(CatalogSettingKeys.YotpoApiSecret)),
            SearchType = await V(CatalogSettingKeys.SearchType) is { Length: > 0 } st ? st : "standard",
            SearchFuzziness = await I(CatalogSettingKeys.SearchFuzziness),
            SearchFields = await V(CatalogSettingKeys.SearchFields),
            SearchMaxResults = await I(CatalogSettingKeys.SearchMaxResults),
            AdminDefaultSort = await V(CatalogSettingKeys.AdminDefaultSort) is { Length: > 0 } so ? so : "name",
            AdminDefaultSortDir = await V(CatalogSettingKeys.AdminDefaultSortDir) is "desc" ? "desc" : "asc",
            AdminGridFields = string.IsNullOrWhiteSpace(grid)
                ? new List<string>()
                : grid.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        };
    }

    /// <summary>A bool setting with its default; a missing settings service (some callers run without one) gives the default.</summary>
    public static async Task<bool> GetBoolAsync(ISettingsService? s, string key, bool defaultValue, CancellationToken ct)
    {
        if (s is null) return defaultValue;
        var v = await s.GetValueAsync(key, ct);
        return v is null ? defaultValue : v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
    }
}

public record GetCatalogSettingsQuery : IRequest<CatalogSettingsDto>;

public class GetCatalogSettingsQueryHandler : IRequestHandler<GetCatalogSettingsQuery, CatalogSettingsDto>
{
    private readonly ISettingsService _settings;
    public GetCatalogSettingsQueryHandler(ISettingsService settings) => _settings = settings;

    public Task<CatalogSettingsDto> Handle(GetCatalogSettingsQuery request, CancellationToken ct) => CatalogSettingsReader.ReadAsync(_settings, ct);
}

/// <param name="YotpoApiKey">null = keep; "" = remove; otherwise stored encrypted. Same for the secret.</param>
public record UpdateCatalogSettingsCommand(
    bool UseInventory,
    bool ShowOutOfStock,
    bool LowStockNotify,
    string? LowStockEmail,
    bool BackInStockNotify,
    bool BrandPages,
    bool AllowBackorders,
    string? BackorderMessage,
    int? CartExpirationMinutes,
    bool RemoveCartOnLogout,
    bool ReviewRequireApproval,
    bool ReviewNotify,
    string? ReviewNotifyEmail,
    bool ReviewAllowImages,
    bool ReviewAllowVideo,
    bool YotpoEnabled,
    string? YotpoStartingOrderId,
    string? YotpoApiKey,
    string? YotpoApiSecret,
    string SearchType,
    int? SearchFuzziness,
    string? SearchFields,
    int? SearchMaxResults,
    string AdminDefaultSort,
    string AdminDefaultSortDir,
    List<string>? AdminGridFields,
    bool ShowYouMayAlsoLike = true) : IRequest<CatalogSettingsDto>;

public class UpdateCatalogSettingsCommandValidator : AbstractValidator<UpdateCatalogSettingsCommand>
{
    public UpdateCatalogSettingsCommandValidator()
    {
        RuleFor(x => x.LowStockEmail).NotEmpty().When(x => x.LowStockNotify).WithMessage("Enter the low stock notification email.");
        RuleFor(x => x.LowStockEmail).Must(BeEmails!).When(x => !string.IsNullOrWhiteSpace(x.LowStockEmail)).WithMessage("Enter valid email addresses, separated by commas.");
        RuleFor(x => x.ReviewNotifyEmail).NotEmpty().When(x => x.ReviewNotify).WithMessage("Enter the new review notification email.");
        RuleFor(x => x.ReviewNotifyEmail).Must(BeEmails!).When(x => !string.IsNullOrWhiteSpace(x.ReviewNotifyEmail)).WithMessage("Enter valid email addresses, separated by commas.");
        RuleFor(x => x.BackorderMessage).MaximumLength(500);
        RuleFor(x => x.CartExpirationMinutes).InclusiveBetween(1, 525600).When(x => x.CartExpirationMinutes.HasValue);
        RuleFor(x => x.SearchType).Must(t => CatalogSettingsReader.SearchTypes.Contains(t)).WithMessage("Search type must be standard or fuzzy.");
        RuleFor(x => x.SearchFuzziness).InclusiveBetween(0, 5).When(x => x.SearchFuzziness.HasValue);
        RuleFor(x => x.SearchMaxResults).InclusiveBetween(1, 10000).When(x => x.SearchMaxResults.HasValue);
        RuleFor(x => x.SearchFields).MaximumLength(500);
        RuleFor(x => x.AdminDefaultSort).Must(s => CatalogSettingsReader.SortOptions.Contains(s)).WithMessage("Unknown sort field.");
        RuleFor(x => x.AdminDefaultSortDir).Must(d => d is "asc" or "desc");
        RuleForEach(x => x.AdminGridFields).Must(f => CatalogSettingsReader.GridFieldOptions.Contains(f)).WithMessage("Unknown grid field.");
        RuleFor(x => x.YotpoStartingOrderId).MaximumLength(50);
    }

    private static bool BeEmails(string value) =>
        value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(e => System.Text.RegularExpressions.Regex.IsMatch(e, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
}

public class UpdateCatalogSettingsCommandHandler : IRequestHandler<UpdateCatalogSettingsCommand, CatalogSettingsDto>
{
    private readonly ISettingsService _settings;
    private readonly ICredentialVault _vault;

    public UpdateCatalogSettingsCommandHandler(ISettingsService settings, ICredentialVault vault)
    {
        _settings = settings;
        _vault = vault;
    }

    public async Task<CatalogSettingsDto> Handle(UpdateCatalogSettingsCommand r, CancellationToken ct)
    {
        Task B(string k, bool v) => _settings.SetAsync(k, v ? "true" : "false", ct);
        Task S(string k, string? v) => _settings.SetAsync(k, string.IsNullOrWhiteSpace(v) ? null : v.Trim(), ct);
        Task I(string k, int? v) => _settings.SetAsync(k, v?.ToString(), ct);

        await B(CatalogSettingKeys.UseInventory, r.UseInventory);
        await B(CatalogSettingKeys.ShowOutOfStock, r.ShowOutOfStock);
        await B(CatalogSettingKeys.LowStockNotify, r.LowStockNotify);
        await S(CatalogSettingKeys.LowStockEmail, r.LowStockEmail);
        await B(CatalogSettingKeys.BackInStockNotify, r.BackInStockNotify);
        await B(CatalogSettingKeys.BrandPages, r.BrandPages);
        await B(CatalogSettingKeys.AllowBackorders, r.AllowBackorders);
        await S(CatalogSettingKeys.BackorderMessage, r.BackorderMessage);
        await I(CatalogSettingKeys.CartExpirationMinutes, r.CartExpirationMinutes);
        await B(CatalogSettingKeys.RemoveCartOnLogout, r.RemoveCartOnLogout);
        await B(CatalogSettingKeys.ShowYouMayAlsoLike, r.ShowYouMayAlsoLike);
        await B(CatalogSettingKeys.ReviewRequireApproval, r.ReviewRequireApproval);
        await B(CatalogSettingKeys.ReviewNotify, r.ReviewNotify);
        await S(CatalogSettingKeys.ReviewNotifyEmail, r.ReviewNotifyEmail);
        await B(CatalogSettingKeys.ReviewAllowImages, r.ReviewAllowImages);
        await B(CatalogSettingKeys.ReviewAllowVideo, r.ReviewAllowVideo);
        await B(CatalogSettingKeys.YotpoEnabled, r.YotpoEnabled);
        await S(CatalogSettingKeys.YotpoStartingOrderId, r.YotpoStartingOrderId);
        if (r.YotpoApiKey is not null)
            await _settings.SetAsync(CatalogSettingKeys.YotpoApiKey, r.YotpoApiKey.Trim().Length == 0 ? null : _vault.Encrypt(r.YotpoApiKey.Trim()), ct);
        if (r.YotpoApiSecret is not null)
            await _settings.SetAsync(CatalogSettingKeys.YotpoApiSecret, r.YotpoApiSecret.Trim().Length == 0 ? null : _vault.Encrypt(r.YotpoApiSecret.Trim()), ct);
        await S(CatalogSettingKeys.SearchType, r.SearchType);
        await I(CatalogSettingKeys.SearchFuzziness, r.SearchFuzziness);
        await S(CatalogSettingKeys.SearchFields, r.SearchFields);
        await I(CatalogSettingKeys.SearchMaxResults, r.SearchMaxResults);
        await S(CatalogSettingKeys.AdminDefaultSort, r.AdminDefaultSort);
        await S(CatalogSettingKeys.AdminDefaultSortDir, r.AdminDefaultSortDir);
        await S(CatalogSettingKeys.AdminGridFields, string.Join(',', (r.AdminGridFields ?? new()).Distinct()));

        return await CatalogSettingsReader.ReadAsync(_settings, ct);
    }
}

/// <summary>
/// Catalog Config "Show Out of Stock Products on Front End" = off: storefront listings leave out products a
/// shopper could not buy — marked out of stock, or (with inventory tracking on) no available stock and no
/// backorders allowed. Mirrors the checkout stock rule in <c>TotalStockCheck</c>.
/// </summary>
public static class CatalogVisibility
{
    public static async Task<IQueryable<Domain.Entities.Product>> ApplyAsync(
        IQueryable<Domain.Entities.Product> query, ISettingsService settings, CancellationToken ct)
    {
        if (await CatalogSettingsReader.GetBoolAsync(settings, CatalogSettingKeys.ShowOutOfStock, true, ct))
            return query;

        var useInventory = await CatalogSettingsReader.GetBoolAsync(settings, CatalogSettingKeys.UseInventory, true, ct);
        var allowBackorders = await CatalogSettingsReader.GetBoolAsync(settings, CatalogSettingKeys.AllowBackorders, false, ct);

        query = query.Where(p => p.StockStatusOverride != Domain.Enums.StockStatus.OutOfStock);
        if (!useInventory || allowBackorders)
            return query;

        return query.Where(p =>
            p.AllowBackorder
            || p.StockStatusOverride == Domain.Enums.StockStatus.Backordered
            || p.StockStatusOverride == Domain.Enums.StockStatus.InStock
            || p.Variants.Any(v => v.AllowBackorder)
            || p.InventoryLevels.Sum(l => (int?)(l.StockQuantity - l.ReservedQuantity)) > 0);
    }
}
