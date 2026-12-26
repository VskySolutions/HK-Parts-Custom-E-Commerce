using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Stores;

/// <summary>
/// Single-store vs multi-store admin mode. The PHP site had one store, edited on "Store Information". With
/// <c>Stores.MultiStoreEnabled</c> off (the default) the admin shows that page instead of the Stores list, hides
/// the store pickers, and the routing engine sends every order to the primary store. The StoreId data model is
/// unchanged, so turning the setting on brings the multi-store screens back.
/// </summary>
public static class StoreMode
{
    public const string MultiStoreEnabledKey = "Stores.MultiStoreEnabled";

    public static async Task<bool> IsMultiStoreAsync(ISettingsService? settings, CancellationToken ct)
    {
        if (settings is null) return false;
        return IsOn(await settings.GetValueAsync(MultiStoreEnabledKey, ct));
    }

    /// <summary>Whether a stored <see cref="MultiStoreEnabledKey"/> value means multi-store mode.</summary>
    internal static bool IsOn(string? value)
        => value is not null && (value.Equals("true", StringComparison.OrdinalIgnoreCase) || value == "1");

    internal static Task<Guid?> PrimaryStoreIdAsync(IApplicationDbContext db, CancellationToken ct)
        => db.Stores.AsNoTracking().PrimaryFirst().Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct);

    /// <summary>The primary store's id in single-store mode (the store everything belongs to); null in multi-store mode.</summary>
    public static async Task<Guid?> SingleStoreIdAsync(ISettingsService? settings, IApplicationDbContext db, CancellationToken ct)
        => await IsMultiStoreAsync(settings, ct)
            ? null
            : await PrimaryStoreIdAsync(db, ct);
}

/// <summary>What every admin page needs to know about store mode (no module check: pickers on many pages read it).</summary>
public class StoreModeDto
{
    public bool MultiStoreEnabled { get; set; }
    public Guid? PrimaryStoreId { get; set; }
    public string? PrimaryStoreName { get; set; }
}

/// <summary>The Store Information page: the store mode plus the primary store it edits (null when none exists).</summary>
public class StoreInformationDto
{
    public bool MultiStoreEnabled { get; set; }
    public int StoreCount { get; set; }
    public StoreDto? Store { get; set; }
}

public record GetStoreModeQuery : IRequest<StoreModeDto>;

public class GetStoreModeQueryHandler : IRequestHandler<GetStoreModeQuery, StoreModeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;

    public GetStoreModeQueryHandler(IApplicationDbContext db, ISettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<StoreModeDto> Handle(GetStoreModeQuery request, CancellationToken cancellationToken)
    {
        var primary = await _db.Stores.AsNoTracking().PrimaryFirst()
            .Select(s => new { s.Id, s.Name })
            .FirstOrDefaultAsync(cancellationToken);
        return new StoreModeDto
        {
            MultiStoreEnabled = await StoreMode.IsMultiStoreAsync(_settings, cancellationToken),
            PrimaryStoreId = primary?.Id,
            PrimaryStoreName = primary?.Name,
        };
    }
}

public record GetStoreInformationQuery : IRequest<StoreInformationDto>;

public class GetStoreInformationQueryHandler : IRequestHandler<GetStoreInformationQuery, StoreInformationDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;

    public GetStoreInformationQueryHandler(IApplicationDbContext db, ISettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public Task<StoreInformationDto> Handle(GetStoreInformationQuery request, CancellationToken cancellationToken)
        => BuildAsync(_db, _settings, cancellationToken);

    internal static async Task<StoreInformationDto> BuildAsync(IApplicationDbContext db, ISettingsService settings, CancellationToken ct)
    {
        var primary = await StoreScope.PrimaryAsync(db, ct);
        return new StoreInformationDto
        {
            MultiStoreEnabled = await StoreMode.IsMultiStoreAsync(settings, ct),
            StoreCount = await db.Stores.CountAsync(ct),
            Store = primary is null ? null : StoreDto.From(primary),
        };
    }
}

/// <summary>Turns multi-store mode on or off. Only the admin screens and routing change; no store data is touched.</summary>
public record SetMultiStoreModeCommand(bool Enabled) : IRequest<StoreInformationDto>;

public class SetMultiStoreModeCommandHandler : IRequestHandler<SetMultiStoreModeCommand, StoreInformationDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;

    public SetMultiStoreModeCommandHandler(IApplicationDbContext db, ISettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<StoreInformationDto> Handle(SetMultiStoreModeCommand request, CancellationToken cancellationToken)
    {
        await _settings.SetAsync(StoreMode.MultiStoreEnabledKey, request.Enabled ? "true" : "false", cancellationToken);
        return await GetStoreInformationQueryHandler.BuildAsync(_db, _settings, cancellationToken);
    }
}
