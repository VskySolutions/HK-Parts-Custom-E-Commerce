using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.ShippingMethods;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.Checkout;

/// <summary>A store a buyer can collect from, with address + operating hours (AC-SHP-004.1).</summary>
public class PickupStoreDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? StateProvince { get; set; }
    public string? PostalCode { get; set; }
    public string? CountryCode { get; set; }
    public string? OperatingHoursJson { get; set; }
    /// <summary>Free-text hours from Store Information, e.g. "Monday - Friday, 9am - 5pm EST".</summary>
    public string? Hours { get; set; }
}

/// <summary>Lists stores that offer pickup-in-store (enabled + pickup-enabled) for checkout (AC-SHP-004.1).</summary>
public record ListPickupStoresQuery : IRequest<List<PickupStoreDto>>;

public class ListPickupStoresQueryHandler : IRequestHandler<ListPickupStoresQuery, List<PickupStoreDto>>
{
    private readonly IApplicationDbContext _db;

    public ListPickupStoresQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PickupStoreDto>> Handle(ListPickupStoresQuery request, CancellationToken cancellationToken)
    {
        // Platform switch off → offer nothing, whatever the individual stores say. A missing configuration
        // row means the admin has never opened the page, which leaves pickup available (the row defaults on).
        var pickupAllowed = await _db.ShippingProviderConfigurations
            .AsNoTracking()
            .Select(c => (bool?)c.PickupEnabled)
            .FirstOrDefaultAsync(cancellationToken) ?? true;

        if (!pickupAllowed || !(await PickupMethodDto.LoadAsync(_db, cancellationToken)).Available)
            return new List<PickupStoreDto>();

        return await _db.Stores
            .Include(s => s.Address)
            .AsNoTracking()
            .Where(s => s.IsEnabled && s.PickupEnabled)
            .OrderBy(s => s.Name)
            .Select(s => new PickupStoreDto
            {
                Id = s.Id,
                Name = s.Name,
                AddressLine1 = s.AddressLine1,
                AddressLine2 = s.AddressLine2,
                City = s.City,
                StateProvince = s.StateProvince,
                PostalCode = s.PostalCode,
                CountryCode = s.CountryCode,
                OperatingHoursJson = s.OperatingHoursJson,
                Hours = s.Hours,
            })
            .ToListAsync(cancellationToken);
    }
}

/// <summary>
/// The PHP "Pickup" method settings behind collect-in-store: the one <see cref="ShippingMethodType.Pickup"/> row. Without
/// a row pickup is free and unrestricted; a switched-off row withdraws it.
/// </summary>
public class PickupMethodDto
{
    public bool Available { get; set; } = true;
    public string Name { get; set; } = "Pickup in store";
    public decimal HandlingFee { get; set; }
    public decimal? MinimumOrderAmount { get; set; }
    public List<string> ShipToCountries { get; set; } = new();

    public static async Task<PickupMethodDto> LoadAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var row = await db.ShippingMethods.AsNoTracking()
            .Where(m => m.MethodType == ShippingMethodType.Pickup)
            .OrderByDescending(m => m.IsEnabled).ThenBy(m => m.DisplayOrder)
            .FirstOrDefaultAsync(ct);
        return row is null ? new PickupMethodDto() : new PickupMethodDto
        {
            Available = row.IsEnabled,
            Name = row.Name,
            HandlingFee = row.HandlingFee ?? 0m,
            MinimumOrderAmount = row.MinimumOrderAmount,
            ShipToCountries = ShippingMethodRules.SplitCountries(row.ShipToCountries),
        };
    }
}

public record GetPickupMethodQuery : IRequest<PickupMethodDto>;

public class GetPickupMethodQueryHandler : IRequestHandler<GetPickupMethodQuery, PickupMethodDto>
{
    private readonly IApplicationDbContext _db;
    public GetPickupMethodQueryHandler(IApplicationDbContext db) => _db = db;
    public Task<PickupMethodDto> Handle(GetPickupMethodQuery request, CancellationToken ct) => PickupMethodDto.LoadAsync(_db, ct);
}
