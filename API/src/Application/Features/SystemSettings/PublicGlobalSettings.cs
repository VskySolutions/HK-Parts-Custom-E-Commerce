using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>
/// What every storefront page needs from Settings → Global (PHP master layout + GlobalScriptsComposer): the title
/// suffix, default meta tags, og:site_name, Google Analytics and the head/footer scripts with
/// <c>[google_analytics_id]</c> already replaced. Public: contains nothing the page source would not show anyway.
/// </summary>
public class PublicGlobalConfigDto
{
    public string? MetaTitleAppend { get; set; }
    public string? MetaDescription { get; set; }
    public string? MetaKeywords { get; set; }
    public string? MetaImage { get; set; }
    public string? OgSiteName { get; set; }

    /// <summary>Load gtag.js for <see cref="GaId"/> (only when the head scripts do not load it already).</summary>
    public bool GaEnabled { get; set; }
    public string? GaId { get; set; }

    /// <summary>Send a GA4 purchase event on the order confirmation.</summary>
    public bool GaEcommerceEnabled { get; set; }

    public string? HeadScripts { get; set; }
    public string? FooterScripts { get; set; }
}

public record GetPublicGlobalConfigQuery : IRequest<PublicGlobalConfigDto>;

public class GetPublicGlobalConfigQueryHandler : IRequestHandler<GetPublicGlobalConfigQuery, PublicGlobalConfigDto>
{
    private readonly ISystemSettingsService _settings;

    public GetPublicGlobalConfigQueryHandler(ISystemSettingsService settings) => _settings = settings;

    public async Task<PublicGlobalConfigDto> Handle(GetPublicGlobalConfigQuery request, CancellationToken cancellationToken)
    {
        var all = await _settings.GetAllAsync(null, cancellationToken);
        string? Get(string code) => all.TryGetValue(code, out var v) && !string.IsNullOrWhiteSpace(v) ? v : null;

        var gaId = Get(GlobalSettingCodes.GaId)?.Trim();
        var head = GlobalScripts.WithGaId(Get(GlobalSettingCodes.ScriptsHead), gaId);
        var footer = GlobalScripts.WithGaId(Get(GlobalSettingCodes.ScriptsFooter), gaId);

        return new PublicGlobalConfigDto
        {
            // Added after the page title with a space (PHP: $metaTitle . ' ' . append).
            MetaTitleAppend = Get(GlobalSettingCodes.MetaTitleAppend)?.Trim(),
            MetaDescription = Get(GlobalSettingCodes.MetaDescription),
            MetaKeywords = Get(GlobalSettingCodes.MetaKeywords),
            MetaImage = Get(GlobalSettingCodes.MetaImage),
            OgSiteName = Get(GlobalSettingCodes.OgSiteName),
            GaEnabled = Get(GlobalSettingCodes.GaEnabled) == GlobalSettingCodes.Enabled && gaId is not null,
            GaId = gaId,
            GaEcommerceEnabled = Get(GlobalSettingCodes.GaEcommerceEnabled) == GlobalSettingCodes.Enabled,
            HeadScripts = head,
            FooterScripts = footer,
        };
    }
}

/// <summary>
/// The order confirmation's tracking (PHP checkout/confirmation.blade.php): "Order Confirmation Scripts" with the
/// order variables filled in, and the GA purchase event data (SKU per "Ecommerce Tracking SKU Level").
/// Only for an order placed in the last day, so an old order id cannot be replayed into analytics.
/// </summary>
public class OrderConfirmationTrackingDto
{
    public string? Scripts { get; set; }
    public GaPurchaseDto? Purchase { get; set; }
}

public class GaPurchaseDto
{
    public string TransactionId { get; set; } = string.Empty;
    public string? Affiliation { get; set; }
    public decimal Value { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal Tax { get; set; }
    public decimal Shipping { get; set; }
    public string? Coupon { get; set; }
    public List<GaPurchaseItemDto> Items { get; set; } = new();
}

public class GaPurchaseItemDto
{
    public string? ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public record GetOrderConfirmationTrackingQuery(Guid OrderId) : IRequest<OrderConfirmationTrackingDto>;

public class GetOrderConfirmationTrackingQueryHandler : IRequestHandler<GetOrderConfirmationTrackingQuery, OrderConfirmationTrackingDto>
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(1);

    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _settings;
    private readonly IDateTimeProvider _clock;

    public GetOrderConfirmationTrackingQueryHandler(IApplicationDbContext db, ISystemSettingsService settings, IDateTimeProvider clock)
    {
        _db = db;
        _settings = settings;
        _clock = clock;
    }

    public async Task<OrderConfirmationTrackingDto> Handle(GetOrderConfirmationTrackingQuery request, CancellationToken cancellationToken)
    {
        var since = _clock.UtcNow - Window;
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.ShippingAddress)
            .Include(o => o.Guest)
            .Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.PlacedOnUtc >= since, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), request.OrderId);

        var all = await _settings.GetAllAsync(null, cancellationToken);
        string? Get(string code) => all.TryGetValue(code, out var v) && !string.IsNullOrWhiteSpace(v) ? v : null;
        var gaId = Get(GlobalSettingCodes.GaId)?.Trim();

        var result = new OrderConfirmationTrackingDto();
        var template = Get(GlobalSettingCodes.ScriptsConfirm);
        if (template is not null)
        {
            var email = order.ContactEmail ?? order.Guest?.EmailNormalized;
            result.Scripts = GlobalScripts.Fill(template, new Dictionary<string, string?>
            {
                ["[order_number]"] = order.OrderNumber,
                ["[customer_email]"] = email,
                ["[sub_total]"] = Money(order.Subtotal),
                ["[grand_total]"] = Money(order.TotalAmount),
                ["[tax_total]"] = Money(order.TaxTotal),
                ["[discount_total]"] = Money(order.DiscountTotal),
                ["[coupon_code]"] = order.AppliedCouponCode,
                ["[google_analytics_id]"] = gaId,
            });
        }

        if (Get(GlobalSettingCodes.GaEcommerceEnabled) == GlobalSettingCodes.Enabled)
        {
            var master = string.Equals(Get(GlobalSettingCodes.GaEcommerceSkuLevel), "master", StringComparison.OrdinalIgnoreCase);
            var productSkus = new Dictionary<Guid, string?>();
            if (master)
            {
                var ids = order.Lines.Select(l => l.ProductId).Distinct().ToList();
                productSkus = await _db.Products.AsNoTracking().IgnoreQueryFilters()
                    .Where(p => ids.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id, p => p.Sku, cancellationToken);
            }

            result.Purchase = new GaPurchaseDto
            {
                TransactionId = order.OrderNumber,
                Affiliation = Get(GlobalSettingCodes.OgSiteName),
                Value = order.TotalAmount,
                Currency = order.CurrencyCode,
                Tax = order.TaxTotal,
                Shipping = order.ShippingTotal,
                Coupon = order.AppliedCouponCode,
                Items = order.Lines.Select(l => new GaPurchaseItemDto
                {
                    ItemId = master && productSkus.TryGetValue(l.ProductId, out var sku) && !string.IsNullOrWhiteSpace(sku) ? sku : l.Sku,
                    ItemName = l.ProductName,
                    Price = l.UnitPrice,
                    Quantity = l.Quantity,
                }).ToList(),
            };
        }

        return result;
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

internal static class GlobalScripts
{
    public static string? WithGaId(string? script, string? gaId)
        => script is null ? null : script.Replace("[google_analytics_id]", gaId ?? string.Empty, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Fills the [variable] placeholders. Values are buyer-influenced (email, coupon) and land inside admin
    /// script markup, so quotes, angle brackets and backslashes are dropped to keep them from breaking out.
    /// </summary>
    public static string Fill(string template, IReadOnlyDictionary<string, string?> values)
    {
        var text = template;
        foreach (var (token, value) in values)
            text = text.Replace(token, Safe(value), StringComparison.OrdinalIgnoreCase);
        return text;
    }

    private static string Safe(string? value)
        => new((value ?? string.Empty).Where(c => c is not ('"' or '\'' or '<' or '>' or '\\' or '`') && !char.IsControl(c)).ToArray());
}

/// <summary>Admin upload settings: Settings → Global → Max Image Width (0 = images are uploaded as they are).</summary>
public class ImageUploadSettingsDto
{
    public int MaxImageWidth { get; set; }
}

public record GetImageUploadSettingsQuery : IRequest<ImageUploadSettingsDto>;

public class GetImageUploadSettingsQueryHandler : IRequestHandler<GetImageUploadSettingsQuery, ImageUploadSettingsDto>
{
    private readonly ISystemSettingsService _settings;

    public GetImageUploadSettingsQueryHandler(ISystemSettingsService settings) => _settings = settings;

    public async Task<ImageUploadSettingsDto> Handle(GetImageUploadSettingsQuery request, CancellationToken cancellationToken)
    {
        var raw = await _settings.GetAsync(GlobalSettingCodes.ImageMaxWidth, null, cancellationToken);
        var width = int.TryParse(raw?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var w) && w > 0 ? w : 0;
        return new ImageUploadSettingsDto { MaxImageWidth = width };
    }
}
