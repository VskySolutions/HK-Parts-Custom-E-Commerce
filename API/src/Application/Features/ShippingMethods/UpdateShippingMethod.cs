using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.ShippingMethods;

/// <summary>Updates a custom shipping method and reconciles its per-zone rate overrides.</summary>
public record UpdateShippingMethodCommand(
    Guid Id,
    string Name,
    ShippingMethodType MethodType,
    decimal? FlatRate = null,
    decimal? FreeShippingThreshold = null,
    string? TiersJson = null,
    int? TransitDays = null,
    bool IsEnabled = true,
    int DisplayOrder = 0,
    List<ShippingMethodZoneRateInput>? ZoneRates = null,
    bool FlatRatePerItem = false,
    decimal? FflFlatRate = null,
    bool InternationalViaUsps = false,
    decimal? InternationalFallbackRate = null,
    /// <summary>AD-04: added to the method's rate. Null = none.</summary>
    decimal? HandlingFee = null,
    /// <summary>AD-04: the method is offered only when the order subtotal is at least this. Null = no minimum.</summary>
    decimal? MinimumOrderAmount = null,
    /// <summary>AD-04: ISO country codes the method ships to. Null/empty = all countries.</summary>
    List<string>? ShipToCountries = null,
    /// <summary>Table rate only: "Weight" or "Price".</summary>
    string? TableRateBy = null) : IRequest<ShippingMethodDto>;

public class UpdateShippingMethodCommandValidator : AbstractValidator<UpdateShippingMethodCommand>
{
    public UpdateShippingMethodCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.MethodType).IsInEnum();
        RuleFor(x => x.FlatRate).GreaterThanOrEqualTo(0).When(x => x.FlatRate.HasValue);
        RuleFor(x => x.FreeShippingThreshold).GreaterThanOrEqualTo(0).When(x => x.FreeShippingThreshold.HasValue);
        RuleFor(x => x.TransitDays).InclusiveBetween(0, 365).When(x => x.TransitDays.HasValue);
        RuleFor(x => x.FflFlatRate).GreaterThanOrEqualTo(0).When(x => x.FflFlatRate.HasValue);
        RuleFor(x => x.InternationalFallbackRate).GreaterThanOrEqualTo(0).When(x => x.InternationalFallbackRate.HasValue);
        RuleFor(x => x.HandlingFee).GreaterThanOrEqualTo(0).When(x => x.HandlingFee.HasValue);
        RuleFor(x => x.MinimumOrderAmount).GreaterThanOrEqualTo(0).When(x => x.MinimumOrderAmount.HasValue);
        RuleForEach(x => x.ShipToCountries).Length(2).WithMessage("Use two-letter country codes, e.g. US.");
        RuleFor(x => x.TiersJson).Must(ShippingMethodRules.BeValidTierJson).WithMessage("Rate tiers are not valid JSON.");
        When(x => x.MethodType == ShippingMethodType.TableRate, () =>
        {
            RuleFor(x => x.TableRateBy).Must(t => t is ShippingMethodRules.ByWeight or ShippingMethodRules.ByPrice)
                .WithMessage("Choose whether the table is by weight or by price.");
            RuleFor(x => x.TiersJson).Must(j => ShippingMethodRules.TableRateError(j) is null)
                .WithMessage(x => ShippingMethodRules.TableRateError(x.TiersJson)!);
        });
        RuleForEach(x => x.ZoneRates).ChildRules(r =>
        {
            r.RuleFor(z => z.ShippingZoneId).NotEmpty();
            r.RuleFor(z => z.Rate).GreaterThanOrEqualTo(0);
        });
    }
}

public class UpdateShippingMethodCommandHandler : IRequestHandler<UpdateShippingMethodCommand, ShippingMethodDto>
{
    private readonly IApplicationDbContext _db;

    public UpdateShippingMethodCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<ShippingMethodDto> Handle(UpdateShippingMethodCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.ShippingMethods
            .Include(m => m.ZoneRates)
                .ThenInclude(r => r.ShippingZone)
            .FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ShippingMethod), request.Id);

        // Collect-in-store has one set of settings.
        if (request.MethodType == ShippingMethodType.Pickup
            && await _db.ShippingMethods.AnyAsync(m => m.MethodType == ShippingMethodType.Pickup && m.Id != request.Id, cancellationToken))
            throw new ConflictException("There is already a pickup method. Edit that one instead.");

        var zoneRateInputs = request.ZoneRates ?? new List<ShippingMethodZoneRateInput>();
        var zoneIds = zoneRateInputs.Select(i => i.ShippingZoneId).Distinct().ToList();
        var zones = zoneIds.Count == 0
            ? new List<ShippingZone>()
            : await _db.ShippingZones.Where(z => zoneIds.Contains(z.Id)).ToListAsync(cancellationToken);
        var missing = zoneIds.Except(zones.Select(z => z.Id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException(nameof(ShippingZone), missing[0]);
        var zonesById = zones.ToDictionary(z => z.Id);

        entity.Name = request.Name;
        entity.MethodType = request.MethodType;
        entity.FlatRate = request.FlatRate;
        entity.FreeShippingThreshold = request.FreeShippingThreshold;
        entity.TiersJson = request.TiersJson;
        entity.FlatRatePerItem = request.MethodType == ShippingMethodType.FlatRate && request.FlatRatePerItem;
        entity.FflFlatRate = request.MethodType == ShippingMethodType.SizeBased ? request.FflFlatRate : null;
        entity.InternationalViaUsps = request.MethodType == ShippingMethodType.SizeBased && request.InternationalViaUsps;
        entity.InternationalFallbackRate = entity.InternationalViaUsps ? request.InternationalFallbackRate : null;
        entity.TableRateBy = request.MethodType == ShippingMethodType.TableRate ? request.TableRateBy : null;
        entity.TransitDays = request.TransitDays;
        entity.HandlingFee = request.HandlingFee;
        entity.MinimumOrderAmount = request.MinimumOrderAmount;
        entity.ShipToCountries = ShippingMethodRules.JoinCountries(request.ShipToCountries);
        entity.IsEnabled = request.IsEnabled;
        entity.DisplayOrder = request.DisplayOrder;

        // Reconcile zone rates to exactly the requested set (drop removed, update kept, add new) so the
        // unique (method, zone) index is never transiently violated within a single SaveChanges.
        var desired = zoneRateInputs
            .GroupBy(i => i.ShippingZoneId)
            .ToDictionary(g => g.Key, g => g.Last().Rate);

        foreach (var existing in entity.ZoneRates.Where(r => !desired.ContainsKey(r.ShippingZoneId)).ToList())
            entity.ZoneRates.Remove(existing);

        foreach (var existing in entity.ZoneRates)
            existing.Rate = desired[existing.ShippingZoneId];

        var present = entity.ZoneRates.Select(r => r.ShippingZoneId).ToHashSet();
        foreach (var kvp in desired.Where(k => !present.Contains(k.Key)))
            entity.ZoneRates.Add(new ShippingMethodZoneRate { ShippingZone = zonesById[kvp.Key], Rate = kvp.Value });

        await _db.SaveChangesAsync(cancellationToken);
        return ShippingMethodDto.From(entity);
    }
}
