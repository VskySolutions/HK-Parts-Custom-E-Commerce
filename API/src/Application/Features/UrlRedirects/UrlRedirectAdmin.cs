using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.UrlRedirects;

/// <summary>Admin list of URL redirects (CMS → SEO → URL Redirects).</summary>
public record ListUrlRedirectsQuery(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    bool? IsActive = null,
    string? SortBy = null,
    bool SortDescending = false) : IRequest<PaginatedList<UrlRedirectDto>>;

public class ListUrlRedirectsQueryHandler : IRequestHandler<ListUrlRedirectsQuery, PaginatedList<UrlRedirectDto>>
{
    private static readonly IReadOnlyDictionary<string, string> SortMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["sourcePath"] = nameof(UrlRedirect.SourcePath),
        ["targetUrl"] = nameof(UrlRedirect.TargetUrl),
        ["statusCode"] = nameof(UrlRedirect.StatusCode),
        ["isActive"] = nameof(UrlRedirect.IsActive),
        ["createdOnUtc"] = nameof(UrlRedirect.CreatedOnUtc),
        ["updatedOnUtc"] = nameof(UrlRedirect.UpdatedOnUtc),
    };

    private readonly IApplicationDbContext _db;
    public ListUrlRedirectsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<UrlRedirectDto>> Handle(ListUrlRedirectsQuery request, CancellationToken ct)
    {
        IQueryable<UrlRedirect> q = _db.UrlRedirects.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            q = q.Where(r => r.SourcePath.Contains(term) || r.TargetUrl.Contains(term));
        }
        if (request.IsActive.HasValue) q = q.Where(r => r.IsActive == request.IsActive.Value);

        var ordered = q.ApplySort(request.SortBy, request.SortDescending, SortMap,
            defaultSort: x => x.OrderBy(r => r.SourcePath).ThenBy(r => r.Id));
        var page = await PaginatedList<UrlRedirect>.CreateAsync(ordered, request.Page, request.PageSize, ct);
        return new PaginatedList<UrlRedirectDto>(page.Items.Select(UrlRedirectDto.From).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

public record GetUrlRedirectQuery(Guid Id) : IRequest<UrlRedirectDto>;

public class GetUrlRedirectQueryHandler : IRequestHandler<GetUrlRedirectQuery, UrlRedirectDto>
{
    private readonly IApplicationDbContext _db;
    public GetUrlRedirectQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<UrlRedirectDto> Handle(GetUrlRedirectQuery request, CancellationToken ct)
    {
        var e = await _db.UrlRedirects.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(UrlRedirect), request.Id);
        return UrlRedirectDto.From(e);
    }
}

/// <summary>Creates (Id null) or updates a redirect. The old path is stored without leading/trailing slashes.</summary>
public record SaveUrlRedirectCommand(
    Guid? Id,
    string SourcePath,
    string TargetUrl,
    int StatusCode = 301,
    bool IsActive = true) : IRequest<UrlRedirectDto>;

public class SaveUrlRedirectCommandValidator : AbstractValidator<SaveUrlRedirectCommand>
{
    public SaveUrlRedirectCommandValidator()
    {
        RuleFor(x => x.SourcePath).NotEmpty().WithMessage("Old path is required").MaximumLength(450)
            .Must(p => !string.IsNullOrEmpty(UrlRedirectPaths.Normalize(p))).WithMessage("Old path is required")
            .Must(p => !(p ?? string.Empty).Contains("://")).WithMessage("Old path must be a path on this site, e.g. old-product-name.")
            .Must(p => !UrlRedirectPaths.Normalize(p).Any(char.IsWhiteSpace)).WithMessage("Old path cannot contain spaces.");
        RuleFor(x => x.TargetUrl).NotEmpty().WithMessage("New URL is required").MaximumLength(2000)
            .Must(UrlRedirectPaths.IsValidTarget)
            .WithMessage("New URL must be a site path (e.g. /shop/product/x or new-slug) or a full http(s):// URL.");
        RuleFor(x => x.StatusCode).Must(c => c is 301 or 302).WithMessage("Type must be 301 (permanent) or 302 (temporary).");
        RuleFor(x => x).Must(x => !string.Equals(UrlRedirectPaths.Normalize(x.SourcePath), UrlRedirectPaths.Normalize(x.TargetUrl), StringComparison.OrdinalIgnoreCase))
            .WithName("TargetUrl").WithMessage("New URL cannot be the same as the old path.");
    }
}

public class SaveUrlRedirectCommandHandler : IRequestHandler<SaveUrlRedirectCommand, UrlRedirectDto>
{
    private readonly IApplicationDbContext _db;
    public SaveUrlRedirectCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<UrlRedirectDto> Handle(SaveUrlRedirectCommand r, CancellationToken ct)
    {
        var source = UrlRedirectPaths.Normalize(r.SourcePath);
        // Compared case-insensitively by the database collation, like the unique index.
        if (await _db.UrlRedirects.AnyAsync(x => x.SourcePath == source && x.Id != r.Id, ct))
            throw new ConflictException($"A redirect for '/{source}' already exists.");

        UrlRedirect e;
        if (r.Id is { } id)
        {
            e = await _db.UrlRedirects.FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException(nameof(UrlRedirect), id);
        }
        else
        {
            e = new UrlRedirect();
            _db.UrlRedirects.Add(e);
        }

        e.SourcePath = source;
        e.TargetUrl = r.TargetUrl.Trim();
        e.StatusCode = r.StatusCode;
        e.IsActive = r.IsActive;
        e.IsAutoGenerated = r.Id is not null && e.IsAutoGenerated;

        await _db.SaveChangesAsync(ct);
        return UrlRedirectDto.From(e);
    }
}

public record DeleteUrlRedirectCommand(Guid Id) : IRequest;

public class DeleteUrlRedirectCommandHandler : IRequestHandler<DeleteUrlRedirectCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteUrlRedirectCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteUrlRedirectCommand request, CancellationToken ct)
    {
        var e = await _db.UrlRedirects.FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(UrlRedirect), request.Id);
        _db.UrlRedirects.Remove(e);
        await _db.SaveChangesAsync(ct);
    }
}
