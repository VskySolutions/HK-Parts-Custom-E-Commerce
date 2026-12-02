using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Referrals;

/// <summary>Referral Programs list (PHP: 25 a page ordered by program name).</summary>
public record ListReferralLinksQuery(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    string? LinkType = null,
    bool? IsActive = null,
    string? SortBy = null,
    bool SortDescending = false) : IRequest<PaginatedList<ReferralLinkDto>>;

public class ListReferralLinksQueryHandler : IRequestHandler<ListReferralLinksQuery, PaginatedList<ReferralLinkDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["programName"] = nameof(ReferralLink.ProgramName),
        ["linkType"] = nameof(ReferralLink.LinkType),
        ["slug"] = nameof(ReferralLink.Slug),
        ["clicks"] = nameof(ReferralLink.Clicks),
        ["uniqueClicks"] = nameof(ReferralLink.UniqueClicks),
        ["conversions"] = nameof(ReferralLink.Conversions),
        ["isActive"] = nameof(ReferralLink.IsActive),
        ["createdOnUtc"] = nameof(ReferralLink.CreatedOnUtc),
    };

    private readonly IApplicationDbContext _db;
    public ListReferralLinksQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<ReferralLinkDto>> Handle(ListReferralLinksQuery request, CancellationToken ct)
    {
        IQueryable<ReferralLink> q = _db.ReferralLinks.AsNoTracking().Include(l => l.Discount);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(l => l.ProgramName.Contains(term) || l.Slug.Contains(term) || l.RedirectTo.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(request.LinkType)) q = q.Where(l => l.LinkType == request.LinkType);
        if (request.IsActive.HasValue) q = q.Where(l => l.IsActive == request.IsActive.Value);

        var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: x => x.OrderBy(l => l.ProgramName).ThenBy(l => l.Id));
        var page = await PaginatedList<ReferralLink>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<ReferralLinkDto>(page.Items.Select(ReferralLinkDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

public record GetReferralLinkQuery(Guid Id) : IRequest<ReferralLinkDto>;

public class GetReferralLinkQueryHandler : IRequestHandler<GetReferralLinkQuery, ReferralLinkDto>
{
    private readonly IApplicationDbContext _db;
    public GetReferralLinkQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralLinkDto> Handle(GetReferralLinkQuery request, CancellationToken ct)
    {
        var e = await _db.ReferralLinks.AsNoTracking().Include(l => l.Discount).FirstOrDefaultAsync(l => l.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ReferralLink), request.Id);
        return ReferralLinkDto.From(e);
    }
}

/// <summary>Program Type choices and the coupons (Promotions → Coupons) a Coupon Code program can apply.</summary>
public record GetReferralOptionsQuery : IRequest<ReferralOptionsDto>;

public class GetReferralOptionsQueryHandler : IRequestHandler<GetReferralOptionsQuery, ReferralOptionsDto>
{
    private readonly IApplicationDbContext _db;
    public GetReferralOptionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralOptionsDto> Handle(GetReferralOptionsQuery request, CancellationToken ct)
    {
        var discounts = await _db.Discounts.AsNoTracking()
            .Where(d => d.RequiresCoupon)
            .OrderBy(d => d.Name)
            .Select(d => new { d.Id, d.Name, d.IsActive })
            .ToListAsync(ct);
        var ids = discounts.Select(d => d.Id).ToList();
        var codes = (await _db.CouponCodes.AsNoTracking().Where(c => ids.Contains(c.DiscountId)).ToListAsync(ct))
            .GroupBy(c => c.DiscountId)
            .ToDictionary(g => g.Key, g => Promotions.PromotionWriter.PrimaryCode(g)?.Code);

        var coupons = discounts
            .Select(d => new ReferralCouponOption(d.Id, d.Name, codes.GetValueOrDefault(d.Id), d.IsActive))
            .ToList();
        var types = ReferralLinkTypes.All.Select(t => new ReferralTypeOption(t, ReferralLabels.TypeLabel(t))).ToList();
        return new ReferralOptionsDto(types, coupons);
    }
}

/// <summary>
/// A program's Conversions report: the orders placed through it within a date range (PHP default: the start of
/// this month to today). Dates are whole days, both ends inclusive. Inquiries are not sales and are left out.
/// </summary>
public record GetReferralConversionsQuery(Guid Id, DateTime? StartDate = null, DateTime? EndDate = null) : IRequest<ReferralConversionReportDto>;

public class GetReferralConversionsQueryHandler : IRequestHandler<GetReferralConversionsQuery, ReferralConversionReportDto>
{
    private readonly IApplicationDbContext _db;
    public GetReferralConversionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralConversionReportDto> Handle(GetReferralConversionsQuery request, CancellationToken ct)
    {
        var link = await _db.ReferralLinks.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ReferralLink), request.Id);

        var today = DateTime.UtcNow.Date;
        var start = (request.StartDate ?? new DateTime(today.Year, today.Month, 1)).Date;
        var end = (request.EndDate ?? today).Date;
        if (end < start) (start, end) = (end, start);
        var endExclusive = end.AddDays(1);

        var rows = await _db.Orders.AsNoTracking()
            .Where(o => o.ReferralLinkId == link.Id && !o.IsInquiry && o.PlacedOnUtc >= start && o.PlacedOnUtc < endExclusive)
            .OrderByDescending(o => o.PlacedOnUtc)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.PlacedOnUtc,
                BillFirst = o.BillingAddress != null ? o.BillingAddress.FirstName : null,
                BillLast = o.BillingAddress != null ? o.BillingAddress.LastName : null,
                ShipFirst = o.ShippingAddress != null ? o.ShippingAddress.FirstName : null,
                ShipLast = o.ShippingAddress != null ? o.ShippingAddress.LastName : null,
                o.TotalAmount,
                o.CurrencyCode,
                o.PaymentStatus,
                o.Status,
            })
            .ToListAsync(ct);

        var items = rows.Select(o => new ReferralConversionDto
        {
            OrderId = o.Id,
            OrderNumber = o.OrderNumber,
            PlacedOnUtc = o.PlacedOnUtc,
            BillTo = Name(o.BillFirst, o.BillLast),
            ShipTo = Name(o.ShipFirst, o.ShipLast),
            Amount = o.TotalAmount,
            CurrencyCode = o.CurrencyCode,
            Paid = o.PaymentStatus is PaymentStatus.Captured or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded,
            Status = o.Status.ToString(),
        }).ToList();

        return new ReferralConversionReportDto
        {
            ReferralLinkId = link.Id,
            ProgramName = link.ProgramName,
            StartDate = start,
            EndDate = end,
            OrderCount = items.Count,
            TotalAmount = items.Sum(i => i.Amount),
            Items = items,
        };
    }

    private static string? Name(string? first, string? last)
    {
        var n = $"{first} {last}".Trim();
        return n.Length == 0 ? null : n;
    }
}

/// <summary>The Conversions report as a CSV or Excel download (PHP CSV / Excel buttons).</summary>
public record ExportReferralConversionsQuery(Guid Id, DateTime? StartDate, DateTime? EndDate, ReferralExportFormat Format)
    : IRequest<ReferralExportFile>;

public record ReferralExportFile(byte[] Content, string ContentType, string FileName);

public class ExportReferralConversionsQueryHandler : IRequestHandler<ExportReferralConversionsQuery, ReferralExportFile>
{
    private static readonly string[] Header = { "Order #", "Date (UTC)", "Bill To", "Ship To", "Amount", "Currency", "Paid", "Status" };

    private readonly IApplicationDbContext _db;
    public ExportReferralConversionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralExportFile> Handle(ExportReferralConversionsQuery request, CancellationToken ct)
    {
        var report = await new GetReferralConversionsQueryHandler(_db)
            .Handle(new GetReferralConversionsQuery(request.Id, request.StartDate, request.EndDate), ct);

        var baseName = SlugGenerator.Generate(report.ProgramName) + "-conversions";
        if (request.Format == ReferralExportFormat.Xlsx)
        {
            var rows = report.Items.Select(i => (IReadOnlyList<object?>)new object?[]
            {
                i.OrderNumber, i.PlacedOnUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), i.BillTo, i.ShipTo,
                i.Amount, i.CurrencyCode, i.Paid ? "Paid" : "Unpaid", i.Status,
            });
            return new ReferralExportFile(Xlsx.Write("Conversions", Header, rows),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", baseName + ".xlsx");
        }

        var csv = Csv.Write(Header, report.Items.Select(i => (IEnumerable<string?>)new[]
        {
            i.OrderNumber, i.PlacedOnUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), i.BillTo, i.ShipTo,
            i.Amount.ToString("0.00", CultureInfo.InvariantCulture), i.CurrencyCode, i.Paid ? "Paid" : "Unpaid", i.Status,
        }));
        return new ReferralExportFile(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", baseName + ".csv");
    }
}
