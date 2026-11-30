using HKPartsEcommerce.Application.Features.Reports;
using HKPartsEcommerce.Application.Tests.Common;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using Xunit;

namespace HKPartsEcommerce.Application.Tests.Reports;

/// <summary>The PHP store dashboard numbers.</summary>
public class DashboardTests : CatalogTestBase
{
    // 02:00 UTC on the 25th is still the evening of the 24th in New York.
    private static readonly DateTime Now = new(2026, 11, 25, 2, 0, 0, DateTimeKind.Utc);

    private static Order NewOrder(string number, decimal total, DateTime placed, OrderStatus status = OrderStatus.Pending) => new()
    {
        OrderNumber = number, TotalAmount = total, PlacedOnUtc = placed, Status = status, PaymentStatus = PaymentStatus.Captured,
    };

    private async Task<DashboardDto> RunAsync(string timeZone, params Order[] orders)
    {
        await using (var db = NewContext())
        {
            foreach (var b in db.TenantBrandings.ToList()) db.TenantBrandings.Remove(b);
            db.TenantBrandings.Add(new TenantBranding { DisplayTimeZone = timeZone });
            db.Orders.AddRange(orders);
            await db.SaveChangesAsync();
        }
        await using var read = NewContext();
        return await new GetDashboardQueryHandler(read, new FixedClock(Now)).Handle(new GetDashboardQuery(), default);
    }

    [Fact]
    public async Task Sales_skip_cancelled_inquiry_and_unpaid_redirect_orders()
    {
        var inquiry = NewOrder("D-INQ", 1000m, Now.AddHours(-1), OrderStatus.Inquiry);
        inquiry.IsInquiry = true;
        var unpaid = NewOrder("D-UNPAID", 1000m, Now.AddHours(-1));
        unpaid.SourceCartId = Guid.NewGuid();
        unpaid.PaymentStatus = PaymentStatus.Pending;

        var dto = await RunAsync("UTC",
            NewOrder("D-1", 100m, Now.AddHours(-1)),
            NewOrder("D-2", 50m, Now.AddDays(-60), OrderStatus.Refunded),
            NewOrder("D-X", 1000m, Now.AddHours(-1), OrderStatus.Cancelled),
            inquiry, unpaid);

        Assert.Equal(100m, dto.TodaySales);
        Assert.Equal(150m, dto.LifetimeSales);
        Assert.Equal(75m, dto.LifetimeOrderAverage);
        // The recent list shows cancelled orders too, as in PHP, but never inquiries or unpaid attempts.
        Assert.Equal(new[] { "D-1", "D-2", "D-X" }, dto.RecentOrders.Select(o => o.OrderNumber).OrderBy(x => x));
    }

    [Fact]
    public async Task Days_follow_the_display_time_zone_and_include_empty_days()
    {
        var dto = await RunAsync("America/New_York",
            NewOrder("D-TODAY", 10m, Now.AddHours(-1)),                                        // 24th 20:00 local
            NewOrder("D-YDAY", 20m, new DateTime(2026, 11, 24, 4, 0, 0, DateTimeKind.Utc)),    // 23rd 23:00 local
            NewOrder("D-OLD", 40m, Now.AddDays(-10)));

        Assert.Equal(8, dto.DailySales.Count);
        Assert.Equal(new DateOnly(2026, 11, 17), dto.DailySales[0].Date);
        Assert.Equal(new DateOnly(2026, 11, 24), dto.DailySales[^1].Date);
        Assert.Equal(10m, dto.TodaySales);
        Assert.Equal(20m, dto.DailySales[^2].Sales);
        Assert.Equal(30m, dto.DailySales.Sum(d => d.Sales));
    }

    [Fact]
    public async Task Recent_orders_are_the_ten_newest_with_the_billing_name()
    {
        var orders = Enumerable.Range(0, 12).Select(i => NewOrder($"D-{i:00}", 1m, Now.AddHours(-i))).ToArray();
        orders[0].ShippingAddress = new Address { FirstName = "Ship", LastName = "To" };
        orders[0].BillingAddress = new Address { FirstName = "Bill", LastName = "Payer" };
        orders[1].ShippingAddress = new Address { FirstName = "Ship", LastName = "Only" };

        var dto = await RunAsync("UTC", orders);

        Assert.Equal(10, dto.RecentOrders.Count);
        Assert.Equal("D-00", dto.RecentOrders[0].OrderNumber);
        Assert.Equal("Bill Payer", dto.RecentOrders[0].CustomerName);
        Assert.Equal("Ship Only", dto.RecentOrders[1].CustomerName);
        Assert.Equal(string.Empty, dto.RecentOrders[2].CustomerName);
    }

    [Fact]
    public async Task No_orders_gives_zeros()
    {
        var dto = await RunAsync("UTC");
        Assert.Equal(0m, dto.LifetimeSales);
        Assert.Equal(0m, dto.LifetimeOrderAverage);
        Assert.All(dto.DailySales, d => Assert.Equal(0m, d.Sales));
    }
}
