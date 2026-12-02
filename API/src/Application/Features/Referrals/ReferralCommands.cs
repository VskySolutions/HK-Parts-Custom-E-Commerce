using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Utilities;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Referrals;

/// <summary>
/// Creates (Id null) or updates a referral program. As in PHP the URL (slug) is set once, on create, and ignored
/// on update; a blank slug is generated from the program name. Coupon Code programs must name a coupon.
/// </summary>
public record SaveReferralLinkCommand(
    Guid? Id,
    string ProgramName,
    string LinkType,
    string RedirectTo,
    string? Slug = null,
    Guid? DiscountId = null,
    bool IsActive = true) : IRequest<ReferralLinkDto>;

public class SaveReferralLinkCommandValidator : AbstractValidator<SaveReferralLinkCommand>
{
    public SaveReferralLinkCommandValidator()
    {
        RuleFor(x => x.ProgramName).NotEmpty().WithMessage("Program Name is required").MaximumLength(50);
        RuleFor(x => x.LinkType).NotEmpty().WithMessage("Program Type is required")
            .Must(t => ReferralLinkTypes.All.Contains(t)).WithMessage("Unknown program type.");
        RuleFor(x => x.RedirectTo).NotEmpty().WithMessage("Redirect URL is required").MaximumLength(255)
            .Must(ReferralUrls.IsValidRedirect)
            .WithMessage("Redirect URL must be a site path starting with / or a full http(s):// URL.");
        RuleFor(x => x.Slug).MaximumLength(255)
            .Must(s => string.IsNullOrWhiteSpace(s) || ReferralUrls.IsValidSlug(s.Trim()))
            .WithMessage("URL may use letters, numbers, hyphens and underscores only.")
            .When(x => x.Id is null);
        RuleFor(x => x.DiscountId).NotEmpty().When(x => x.LinkType == ReferralLinkTypes.Coupon)
            .WithMessage("Choose the coupon a Coupon Code program applies.");
    }
}

public class SaveReferralLinkCommandHandler : IRequestHandler<SaveReferralLinkCommand, ReferralLinkDto>
{
    private readonly IApplicationDbContext _db;
    public SaveReferralLinkCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralLinkDto> Handle(SaveReferralLinkCommand r, CancellationToken ct)
    {
        ReferralLink e;
        if (r.Id is { } id)
        {
            e = await _db.ReferralLinks.FirstOrDefaultAsync(l => l.Id == id, ct)
                ?? throw new NotFoundException(nameof(ReferralLink), id);
        }
        else
        {
            var slug = string.IsNullOrWhiteSpace(r.Slug) ? SlugGenerator.Generate(r.ProgramName) : r.Slug.Trim();
            if (ReferralUrls.IsReserved(slug))
                throw new ConflictException($"The URL '{slug}' is reserved by the site. Choose another.");
            // PHP: "URL already exists" (slugs are compared case-insensitively by the database collation).
            if (await _db.ReferralLinks.AnyAsync(l => l.Slug == slug, ct))
                throw new ConflictException("URL already exists");
            e = new ReferralLink { Slug = slug };
            _db.ReferralLinks.Add(e);
        }

        Guid? discountId = null;
        if (r.LinkType == ReferralLinkTypes.Coupon || r.DiscountId is not null)
        {
            if (r.DiscountId is { } did)
            {
                if (!await _db.Discounts.AnyAsync(d => d.Id == did && d.RequiresCoupon, ct))
                    throw new NotFoundException("Coupon", did);
                discountId = did;
            }
        }

        e.ProgramName = r.ProgramName.Trim();
        e.LinkType = r.LinkType;
        e.RedirectTo = r.RedirectTo.Trim();
        e.DiscountId = discountId;
        e.IsActive = r.IsActive;

        await _db.SaveChangesAsync(ct);
        return await new GetReferralLinkQueryHandler(_db).Handle(new GetReferralLinkQuery(e.Id), ct);
    }
}

/// <summary>Deletes a program and its visit log (PHP hard delete). Orders keep their referral id, as in PHP.</summary>
public record DeleteReferralLinkCommand(Guid Id) : IRequest;

public class DeleteReferralLinkCommandHandler : IRequestHandler<DeleteReferralLinkCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteReferralLinkCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteReferralLinkCommand request, CancellationToken ct)
    {
        var e = await _db.ReferralLinks.FirstOrDefaultAsync(l => l.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ReferralLink), request.Id);
        _db.ReferralLinks.Remove(e); // visits cascade
        // Carts still pointing at it would otherwise convert into a program that no longer exists.
        await _db.Carts.Where(c => c.ReferralLinkId == e.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ReferralLinkId, (Guid?)null), ct);
        await _db.SaveChangesAsync(ct);
    }
}

/// <summary>Zeroes a program's visit, unique-visit and conversion counters and clears its visit log.</summary>
public record ResetReferralStatsCommand(Guid Id) : IRequest<ReferralLinkDto>;

public class ResetReferralStatsCommandHandler : IRequestHandler<ResetReferralStatsCommand, ReferralLinkDto>
{
    private readonly IApplicationDbContext _db;
    public ResetReferralStatsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<ReferralLinkDto> Handle(ResetReferralStatsCommand request, CancellationToken ct)
    {
        var e = await _db.ReferralLinks.FirstOrDefaultAsync(l => l.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(ReferralLink), request.Id);
        await _db.ReferralVisits.Where(v => v.ReferralLinkId == e.Id).ExecuteDeleteAsync(ct);
        e.Clicks = 0;
        e.UniqueClicks = 0;
        e.Conversions = 0;
        await _db.SaveChangesAsync(ct);
        return await new GetReferralLinkQueryHandler(_db).Handle(new GetReferralLinkQuery(e.Id), ct);
    }
}

internal static partial class ReferralUrls
{
    // First-segment paths the SPA already owns; a referral URL with one of these would never be reached at /{slug}.
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "r", "shop", "auth", "api", "admin", "dashboard", "not-authorized", "order", "ffl-search", "scalar", "uploads",
    };

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$")]
    private static partial Regex SlugPattern();

    public static bool IsValidSlug(string slug) => SlugPattern().IsMatch(slug);

    public static bool IsReserved(string slug) => Reserved.Contains(slug);

    public static bool IsValidRedirect(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var u = url.Trim();
        if (u.StartsWith('/')) return !u.StartsWith("//") && !u.StartsWith("/\\");
        return Uri.TryCreate(u, UriKind.Absolute, out var abs) && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps);
    }
}
