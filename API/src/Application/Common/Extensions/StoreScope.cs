using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Common.Extensions;

/// <summary>
/// Resolves the store a store-scoped request acts on. The storefront has no store context today, so it (and
/// any admin request without <c>?storeId=</c>) uses the <em>primary</em> store: the first-created enabled one.
/// In single-store mode (<see cref="Features.Stores.StoreMode"/>) the primary store is "the store" that the
/// Store Information page edits.
/// </summary>
public static class StoreScope
{
    /// <summary>Orders stores primary-first: enabled before disabled, then oldest first.</summary>
    public static IQueryable<Store> PrimaryFirst(this IQueryable<Store> stores)
        => stores.OrderByDescending(s => s.IsEnabled).ThenBy(s => s.CreatedOnUtc).ThenBy(s => s.Id);

    /// <summary>The primary store with its address (read-only), or null when no store exists.</summary>
    public static Task<Store?> PrimaryAsync(IApplicationDbContext db, CancellationToken ct)
        => db.Stores.AsNoTracking().Include(s => s.Address).PrimaryFirst().FirstOrDefaultAsync(ct);

    public static async Task<Guid> ResolveAsync(IApplicationDbContext db, Guid? requested, CancellationToken ct)
    {
        if (requested is Guid id)
        {
            if (await db.Stores.AsNoTracking().AnyAsync(s => s.Id == id, ct))
                return id;
            throw new NotFoundException(nameof(Store), id);
        }

        var primary = await db.Stores.AsNoTracking()
            .PrimaryFirst()
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(ct);
        return primary ?? throw new NotFoundException("No store is configured. Create a store first.");
    }
}
