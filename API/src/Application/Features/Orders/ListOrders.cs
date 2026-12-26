using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Analytics;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// Admin list of all orders, newest first, optionally filtered by status name (e.g. "Unrouted" to
/// surface orders that no store could fulfil) and/or an order-number / contact search term.
/// </summary>
public record ListOrdersQuery(string? Status, int Page = 1, int PageSize = 20, string? Search = null,
    string? SortBy = null, bool SortDescending = false,
    /// <summary>Guest checkout A-20: "Guest", "Registered", or null / "All".</summary>
    string? CustomerType = null,
    /// <summary>PHP order list "Customer Group" filter: the group recorded on the order.</summary>
    Guid? CustomerGroupId = null,
    bool? HasFflItems = null,
    DateTime? DateFrom = null,
    DateTime? DateTo = null)
    : IRequest<PaginatedList<OrderSummaryDto>>;

public class ListOrdersQueryHandler : IRequestHandler<ListOrdersQuery, PaginatedList<OrderSummaryDto>>
{
    // Column name (from the grid) -> entity property path. Anything else falls back to CreatedOnUtc desc.
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["orderNumber"] = "OrderNumber",
        ["status"] = "Status",
        ["placedOnUtc"] = "PlacedOnUtc",
        ["totalAmount"] = "TotalAmount",
    };

    private readonly IApplicationDbContext _db;

    public ListOrdersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<OrderSummaryDto>> Handle(ListOrdersQuery request, CancellationToken cancellationToken)
    {
        IQueryable<Order> query = _db.Orders.Include(o => o.ShippingAddress)
            .AsNoTracking()
            .Include(o => o.Lines)
            // Hide orders still awaiting an off-site redirect payment (cancelled/abandoned Stripe attempts).
            .ExcludeUnpaidRedirect()
            .ExcludeInquiries();

        if (!string.IsNullOrWhiteSpace(request.Status)
            && Enum.TryParse<OrderStatus>(request.Status, ignoreCase: true, out var status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (request.CustomerGroupId is Guid groupId)
            query = query.Where(o => o.CustomerGroupId == groupId);

        // Guest checkout A-20: placed through guest checkout or with an account (eBay imports are neither).
        if (string.Equals(request.CustomerType, "Guest", StringComparison.OrdinalIgnoreCase))
            query = query.PlacedAsGuest();
        else if (string.Equals(request.CustomerType, "Registered", StringComparison.OrdinalIgnoreCase))
            query = query.PlacedAsRegistered();

        if (request.HasFflItems is bool hasFfl)
        {
            var fflProductIds = _db.Products
                .AsNoTracking()
                .Where(p => p.IsFflRequired)
                .Select(p => p.Id);

            query = hasFfl
                ? query.Where(o => o.Lines.Any(l => fflProductIds.Contains(l.ProductId)))
                : query.Where(o => !o.Lines.Any(l => fflProductIds.Contains(l.ProductId)));
        }

        if (request.DateFrom.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(request.DateFrom.Value.Date, DateTimeKind.Utc);
            query = query.Where(o => o.PlacedOnUtc >= fromUtc);
        }

        if (request.DateTo.HasValue)
        {
            var toExclusiveUtc = DateTime.SpecifyKind(request.DateTo.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(o => o.PlacedOnUtc < toExclusiveUtc);
        }

        //if (!string.IsNullOrWhiteSpace(request.Search))
        //{
        //    var term = request.Search.Trim();
        //    // Search the linked Address directly: Order.ContactName and ContactEmail are [NotMapped]
        //    // read-throughs over it, so EF cannot translate them and the query throws at runtime.
        //    query = query.Where(o => o.OrderNumber.Contains(term)
        //        || (o.ShippingAddress != null &&
        //            ((o.ShippingAddress.FirstName != null && o.ShippingAddress.FirstName.Contains(term))
        //             || (o.ShippingAddress.LastName != null && o.ShippingAddress.LastName.Contains(term))
        //             || (o.ShippingAddress.Email != null && o.ShippingAddress.Email.Contains(term)))));
        //}

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            var terms = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            query = query.Where(o => o.OrderNumber.Contains(search)
                || (o.ShippingAddress != null &&
                    // Email must contain the whole search text
                    ((o.ShippingAddress.Email != null && o.ShippingAddress.Email.Contains(search))
                    // Or every word must be in the first or last name
                    || terms.All(term =>
                        (o.ShippingAddress.FirstName != null && o.ShippingAddress.FirstName.Contains(term)) ||
                        (o.ShippingAddress.LastName != null && o.ShippingAddress.LastName.Contains(term))))));
        }

        var ordered = query.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: q => q.OrderByDescending(o => o.PlacedOnUtc));
        var page = await PaginatedList<Order>.CreateAsync(ordered, request.Page, request.PageSize, cancellationToken);
        var items = page.Items.Select(OrderSummaryDto.From).ToList();
        return new PaginatedList<OrderSummaryDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }
}
