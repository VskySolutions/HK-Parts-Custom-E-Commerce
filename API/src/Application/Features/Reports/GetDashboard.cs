using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.InventoryScanner;
using HKPartsEcommerce.Application.Features.Orders;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Reports;

public class DashboardDayDto
{
    /// <summary>Calendar day in the tenant's display time zone.</summary>
    public DateOnly Date { get; set; }
    public decimal Sales { get; set; }
}

public class DashboardOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime PlacedOnUtc { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
}

public class DashboardDto
{
    public decimal TodaySales { get; set; }
    public decimal LifetimeSales { get; set; }
    public decimal LifetimeOrderAverage { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public List<DashboardOrderDto> RecentOrders { get; set; } = new();
    /// <summary>Oldest first: the seven days before today, then today (eight points, as in PHP).</summary>
    public List<DashboardDayDto> DailySales { get; set; } = new();
}

/// <summary>
/// The PHP store dashboard (ecommcore DashboardController): sales are the order totals of every order except cancelled
/// ones (refunded orders still count, as in PHP). Unpaid redirect attempts and inquiries are not orders. Days are
/// calendar days in the tenant's display time zone.
/// </summary>
public record GetDashboardQuery : IRequest<DashboardDto>;

public class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private const int RecentOrderCount = 10;
    private const int DaysBeforeToday = 7;

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetDashboardQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var tz = GetInventoryScannerDashboardQueryHandler.ResolveTimeZone(
            await _db.TenantBrandings.AsNoTracking().Select(b => b.DisplayTimeZone).FirstOrDefaultAsync(cancellationToken));
        var today = DateOnly.FromDateTime(ToLocal(_clock.UtcNow, tz));
        var firstDay = today.AddDays(-DaysBeforeToday);

        var orders = _db.Orders.AsNoTracking().ExcludeUnpaidRedirect().ExcludeInquiries();
        var sales = orders.Where(o => o.Status != OrderStatus.Cancelled);

        // One day of slack before the window covers any zone offset; rows are then bucketed by local day.
        var sinceUtc = DateTime.SpecifyKind(firstDay.AddDays(-1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var recentSales = await sales.Where(o => o.PlacedOnUtc >= sinceUtc)
            .Select(o => new { o.PlacedOnUtc, o.TotalAmount })
            .ToListAsync(cancellationToken);
        var byDay = recentSales
            .GroupBy(o => DateOnly.FromDateTime(ToLocal(o.PlacedOnUtc, tz)))
            .ToDictionary(g => g.Key, g => g.Sum(o => o.TotalAmount));
        var daily = Enumerable.Range(0, DaysBeforeToday + 1)
            .Select(i => firstDay.AddDays(i))
            .Select(d => new DashboardDayDto { Date = d, Sales = byDay.GetValueOrDefault(d) })
            .ToList();

        var customerRole = nameof(RoleType.Customer);
        var recent = await orders
            .OrderByDescending(o => o.PlacedOnUtc)
            .Take(RecentOrderCount)
            .Select(o => new
            {
                o.Id, o.OrderNumber, o.PlacedOnUtc, o.Status, o.TotalAmount, o.CurrencyCode,
                // PHP shows the billing name; orders from before billing addresses fall back to shipping.
                First = o.BillingAddress != null ? o.BillingAddress.FirstName : o.ShippingAddress!.FirstName,
                Last = o.BillingAddress != null ? o.BillingAddress.LastName : o.ShippingAddress!.LastName,
            })
            .ToListAsync(cancellationToken);

        return new DashboardDto
        {
            TodaySales = daily[^1].Sales,
            LifetimeSales = await sales.SumAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m,
            LifetimeOrderAverage = Math.Round(
                await sales.AverageAsync(o => (decimal?)o.TotalAmount, cancellationToken) ?? 0m, 2, MidpointRounding.AwayFromZero),
            TotalCustomers = await _db.Customers.AsNoTracking()
                .CountAsync(c => c.User != null && c.User.UserRoles.Any(ur => ur.Role!.Name == customerRole), cancellationToken),
            TotalProducts = await _db.Products.AsNoTracking().CountAsync(cancellationToken),
            DailySales = daily,
            RecentOrders = recent.Select(o => new DashboardOrderDto
            {
                Id = o.Id,
                OrderNumber = o.OrderNumber,
                PlacedOnUtc = o.PlacedOnUtc,
                CustomerName = $"{o.First} {o.Last}".Trim(),
                Status = o.Status.ToString(),
                TotalAmount = o.TotalAmount,
                CurrencyCode = o.CurrencyCode,
            }).ToList(),
        };
    }

    private static DateTime ToLocal(DateTime utc, TimeZoneInfo tz)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);
}
