using System.Globalization;
using System.Xml.Linq;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.DataPump;

// ---------------------------------------------------------------------------------------------------------
// Tools → Data Pump → Google Shopping (PHP parity: /echo/data/google-shopping + GoogleShopping feed class).
// PHP wrote an RSS file into the web root on demand; here the feed is served by the API at
// /api/storefront/feeds/{fileName}, built on request and cached for an hour ("Generate now" rebuilds it).
// ---------------------------------------------------------------------------------------------------------

public static class GoogleShoppingKeys
{
    public const string Enabled = "GoogleShopping.Enabled";
    public const string FileName = "GoogleShopping.FileName";
    public const string FeedTitle = "GoogleShopping.FeedTitle";
    public const string Description = "GoogleShopping.Description";
    public const string ItemIdField = "GoogleShopping.ItemIdField";
    public const string SendWeight = "GoogleShopping.SendWeight";
    public const string Condition = "GoogleShopping.Condition";
    public const string GoogleCategory = "GoogleShopping.GoogleCategory";
    public const string LastGeneratedUtc = "GoogleShopping.LastGeneratedUtc";
    public const string LastItemCount = "GoogleShopping.LastItemCount";

    public const string CacheKey = "feeds:google-shopping";
}

public class GoogleShoppingSettingsDto
{
    public bool Enabled { get; set; }
    public string FileName { get; set; } = "google-shopping.xml";
    public string? FeedTitle { get; set; }
    public string? Description { get; set; }
    /// <summary>SKU or ID (PHP "Item ID Field").</summary>
    public string ItemIdField { get; set; } = "SKU";
    public bool SendWeight { get; set; }
    /// <summary>new | refurbished | used.</summary>
    public string Condition { get; set; } = "new";
    /// <summary>Numeric Google product category id applied to every item.</summary>
    public string? GoogleCategory { get; set; }
    public DateTime? LastGeneratedUtc { get; set; }
    public int? LastItemCount { get; set; }
}

internal static class GoogleShoppingStore
{
    public static async Task<GoogleShoppingSettingsDto> ReadAsync(ISettingsService s, CancellationToken ct)
    {
        async Task<string?> V(string k) => await s.GetValueAsync(k, ct);
        return new GoogleShoppingSettingsDto
        {
            Enabled = (await V(GoogleShoppingKeys.Enabled)) == "true",
            FileName = await V(GoogleShoppingKeys.FileName) is { Length: > 0 } f ? f : "google-shopping.xml",
            FeedTitle = await V(GoogleShoppingKeys.FeedTitle),
            Description = await V(GoogleShoppingKeys.Description),
            ItemIdField = (await V(GoogleShoppingKeys.ItemIdField)) == "ID" ? "ID" : "SKU",
            SendWeight = (await V(GoogleShoppingKeys.SendWeight)) == "true",
            Condition = await V(GoogleShoppingKeys.Condition) is "refurbished" or "used" ? (await V(GoogleShoppingKeys.Condition))! : "new",
            GoogleCategory = await V(GoogleShoppingKeys.GoogleCategory),
            LastGeneratedUtc = DateTime.TryParse(await V(GoogleShoppingKeys.LastGeneratedUtc), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null,
            LastItemCount = int.TryParse(await V(GoogleShoppingKeys.LastItemCount), out var n) ? n : null,
        };
    }
}

public record GetGoogleShoppingSettingsQuery : IRequest<GoogleShoppingSettingsDto>;

public class GetGoogleShoppingSettingsQueryHandler : IRequestHandler<GetGoogleShoppingSettingsQuery, GoogleShoppingSettingsDto>
{
    private readonly ISettingsService _settings;
    public GetGoogleShoppingSettingsQueryHandler(ISettingsService settings) => _settings = settings;
    public Task<GoogleShoppingSettingsDto> Handle(GetGoogleShoppingSettingsQuery request, CancellationToken ct) => GoogleShoppingStore.ReadAsync(_settings, ct);
}

public record UpdateGoogleShoppingSettingsCommand(
    bool Enabled, string FileName, string? FeedTitle, string? Description, string ItemIdField, bool SendWeight, string Condition, string? GoogleCategory)
    : IRequest<GoogleShoppingSettingsDto>;

public class UpdateGoogleShoppingSettingsCommandValidator : AbstractValidator<UpdateGoogleShoppingSettingsCommand>
{
    public UpdateGoogleShoppingSettingsCommandValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(100)
            .Matches(@"^[A-Za-z0-9][A-Za-z0-9_\-]*\.xml$").WithMessage("File name must end in .xml and use only letters, digits, - and _.");
        RuleFor(x => x.FeedTitle).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.ItemIdField).Must(v => v is "SKU" or "ID");
        RuleFor(x => x.Condition).Must(v => v is "new" or "refurbished" or "used");
        RuleFor(x => x.GoogleCategory).Matches(@"^\d*$").WithMessage("Google product category must be a number.");
    }
}

public class UpdateGoogleShoppingSettingsCommandHandler : IRequestHandler<UpdateGoogleShoppingSettingsCommand, GoogleShoppingSettingsDto>
{
    private readonly ISettingsService _settings;
    private readonly IMemoryCache _cache;

    public UpdateGoogleShoppingSettingsCommandHandler(ISettingsService settings, IMemoryCache cache)
    {
        _settings = settings;
        _cache = cache;
    }

    public async Task<GoogleShoppingSettingsDto> Handle(UpdateGoogleShoppingSettingsCommand r, CancellationToken ct)
    {
        Task S(string k, string? v) => _settings.SetAsync(k, string.IsNullOrWhiteSpace(v) ? null : v.Trim(), ct);
        await S(GoogleShoppingKeys.Enabled, r.Enabled ? "true" : "false");
        await S(GoogleShoppingKeys.FileName, r.FileName);
        await S(GoogleShoppingKeys.FeedTitle, r.FeedTitle);
        await S(GoogleShoppingKeys.Description, r.Description);
        await S(GoogleShoppingKeys.ItemIdField, r.ItemIdField);
        await S(GoogleShoppingKeys.SendWeight, r.SendWeight ? "true" : "false");
        await S(GoogleShoppingKeys.Condition, r.Condition);
        await S(GoogleShoppingKeys.GoogleCategory, r.GoogleCategory);
        _cache.Remove(GoogleShoppingKeys.CacheKey);
        return await GoogleShoppingStore.ReadAsync(_settings, ct);
    }
}

public sealed record GoogleShoppingFeed(string Xml, int ItemCount, DateTime GeneratedUtc);

/// <summary>
/// Builds (or returns the cached) feed. <paramref name="FileName"/> must match the configured name; a disabled
/// feed or another name is 404. <paramref name="AssetBaseUrl"/> prefixes domain-less image URLs.
/// </summary>
public record GetGoogleShoppingFeedQuery(string? FileName, string AssetBaseUrl, bool Rebuild = false) : IRequest<GoogleShoppingFeed>;

public class GetGoogleShoppingFeedQueryHandler : IRequestHandler<GetGoogleShoppingFeedQuery, GoogleShoppingFeed>
{
    private static readonly XNamespace G = "http://base.google.com/ns/1.0";

    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly IMemoryCache _cache;
    private readonly IDateTimeProvider _clock;
    private readonly Microsoft.Extensions.Configuration.IConfiguration _config;

    public GetGoogleShoppingFeedQueryHandler(IApplicationDbContext db, ISettingsService settings, IMemoryCache cache, IDateTimeProvider clock,
        Microsoft.Extensions.Configuration.IConfiguration config)
    {
        _db = db;
        _settings = settings;
        _cache = cache;
        _clock = clock;
        _config = config;
    }

    public async Task<GoogleShoppingFeed> Handle(GetGoogleShoppingFeedQuery r, CancellationToken ct)
    {
        var s = await GoogleShoppingStore.ReadAsync(_settings, ct);
        if (!s.Enabled)
            throw new NotFoundException("The Google Shopping feed is disabled.");
        if (r.FileName is not null && !string.Equals(r.FileName, s.FileName, StringComparison.OrdinalIgnoreCase))
            throw new NotFoundException("Feed", r.FileName);

        if (!r.Rebuild && _cache.TryGetValue(GoogleShoppingKeys.CacheKey, out GoogleShoppingFeed? cached) && cached is not null)
            return cached;

        var feed = await BuildAsync(s, r.AssetBaseUrl.TrimEnd('/'), ct);
        _cache.Set(GoogleShoppingKeys.CacheKey, feed, TimeSpan.FromHours(1));
        await _settings.SetAsync(GoogleShoppingKeys.LastGeneratedUtc, feed.GeneratedUtc.ToString("o"), ct);
        await _settings.SetAsync(GoogleShoppingKeys.LastItemCount, feed.ItemCount.ToString(), ct);
        return feed;
    }

    private async Task<GoogleShoppingFeed> BuildAsync(GoogleShoppingSettingsDto s, string assetBase, CancellationToken ct)
    {
        var storefront = (_config["Storefront:PublicBaseUrl"] ?? string.Empty).TrimEnd('/');
        var useInventory = await Settings.CatalogSettingsReader.GetBoolAsync(_settings, Settings.CatalogSettingKeys.UseInventory, true, ct);
        var allowBackorders = await Settings.CatalogSettingsReader.GetBoolAsync(_settings, Settings.CatalogSettingKeys.AllowBackorders, false, ct);

        // PHP: simple products (type 1) with a price above zero.
        var products = await _db.Products.AsNoTracking()
            .Where(p => p.IsPublished && p.ProductType == ProductType.Simple && p.Price > 0)
            .Select(p => new
            {
                p.Id, p.Sku, p.Name, p.ShortDescription, p.Slug, p.Price, p.Gtin, p.Weight, p.AllowBackorder, p.StockStatusOverride,
                Brand = p.Manufacturer != null ? p.Manufacturer.Name : null,
                Image = p.Pictures.Where(x => x.ProductVariantId == null).OrderBy(x => x.DisplayOrder).Select(x => x.Media!.Url).FirstOrDefault(),
                Stock = p.InventoryLevels.Sum(l => (int?)(l.StockQuantity - l.ReservedQuantity)) ?? 0,
                Categories = p.ProductCategories.Select(pc => pc.Category!.Name).ToList(),
            })
            .OrderBy(p => p.Sku)
            .ToListAsync(ct);

        string Abs(string? url) => string.IsNullOrEmpty(url) ? string.Empty
            : url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? url : assetBase + "/" + url.TrimStart('/');

        var channel = new XElement("channel",
            new XElement("title", s.FeedTitle ?? string.Empty),
            new XElement("link", $"{storefront}/api/storefront/feeds/{s.FileName}"),
            new XElement("description", s.Description ?? string.Empty));

        foreach (var p in products)
        {
            var inStock = p.StockStatusOverride switch
            {
                StockStatus.InStock or StockStatus.Backordered => true,
                StockStatus.OutOfStock => false,
                _ => !useInventory || allowBackorders || p.AllowBackorder || p.Stock > 0,
            };
            var item = new XElement("item",
                new XElement(G + "id", new XCData(s.ItemIdField == "ID" ? p.Id.ToString() : p.Sku ?? p.Id.ToString())),
                new XElement("title", new XCData(p.Name)),
                new XElement("description", new XCData(p.ShortDescription ?? string.Empty)),
                new XElement("link", new XCData($"{storefront}/shop/product/{(string.IsNullOrEmpty(p.Slug) ? p.Id.ToString() : p.Slug)}")),
                new XElement(G + "image_link", new XCData(Abs(p.Image))),
                new XElement(G + "availability", new XCData(inStock ? "in stock" : "out of stock")),
                new XElement(G + "price", new XCData((p.Price ?? 0m).ToString("0.00", CultureInfo.InvariantCulture) + " USD")),
                new XElement(G + "brand", new XCData(p.Brand ?? string.Empty)),
                new XElement(G + "condition", new XCData(s.Condition)),
                new XElement(G + "mpn", new XCData(p.Sku ?? string.Empty)),
                new XElement(G + "gtin", new XCData(p.Gtin ?? string.Empty)));
            if (s.SendWeight && p.Weight is decimal w)
                item.Add(new XElement(G + "shipping_weight", w.ToString(CultureInfo.InvariantCulture) + " lb"));
            if (!string.IsNullOrWhiteSpace(s.GoogleCategory))
                item.Add(new XElement(G + "google_product_category", s.GoogleCategory));
            foreach (var c in p.Categories.Where(c => !string.IsNullOrEmpty(c)))
                item.Add(new XElement(G + "product_type", new XCData(c)));
            channel.Add(item);
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XElement("rss", new XAttribute("version", "2.0"), new XAttribute(XNamespace.Xmlns + "g", G), channel));
        var xml = doc.Declaration + Environment.NewLine + doc.Root!.ToString(SaveOptions.None);
        return new GoogleShoppingFeed(xml, products.Count, _clock.UtcNow);
    }
}
