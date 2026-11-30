using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// The authenticated customer's own order history (WO-45 buyer view), newest first. Scoped strictly to
/// orders owned by the caller's customer profile — a buyer can never see another customer's orders.
/// </summary>
/// <param name="Recent">Only the orders from the last Order Settings → "customer dashboard" days (PHP dashboard). 0 days = all.</param>
public record ListMyOrdersQuery(int Page = 1, int PageSize = 20, bool Recent = false) : IRequest<PaginatedList<OrderSummaryDto>>;

public class ListMyOrdersQueryHandler : IRequestHandler<ListMyOrdersQuery, PaginatedList<OrderSummaryDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _current;
    private readonly ISettingsService? _settings;
    private readonly IDateTimeProvider? _clock;

    public ListMyOrdersQueryHandler(IApplicationDbContext db, ICurrentUserService current,
        ISettingsService? settings = null, IDateTimeProvider? clock = null)
    {
        _db = db;
        _current = current;
        _settings = settings;
        _clock = clock;
    }

    public async Task<PaginatedList<OrderSummaryDto>> Handle(ListMyOrdersQuery request, CancellationToken cancellationToken)
    {
        if (_current.UserId is not Guid userId)
            throw new UnauthorizedException();

        var customerId = await _db.Customers
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new ForbiddenAccessException("The current user does not have a customer profile.");

        var query = _db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .Where(o => o.CustomerId == customerId);
        if (request.Recent && (await OrderSettingsStore.LoadAsync(_settings, cancellationToken)).CustomerDashboardDays is int days and > 0)
        {
            var since = (_clock?.UtcNow ?? DateTime.UtcNow).AddDays(-days);
            query = query.Where(o => o.PlacedOnUtc >= since);
        }

        var ordered = query
            // Don't surface the buyer's own cancelled/abandoned redirect-payment attempts as orders.
            .ExcludeUnpaidRedirect()
            .ExcludeInquiries()
            .OrderByDescending(o => o.PlacedOnUtc);

        var page = await PaginatedList<Order>.CreateAsync(ordered, request.Page, request.PageSize, cancellationToken);
        var items = page.Items.Select(OrderSummaryDto.From).ToList();
        return new PaginatedList<OrderSummaryDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}
