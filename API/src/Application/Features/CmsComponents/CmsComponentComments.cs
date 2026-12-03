using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Application.Features.Spam;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.CmsComponents;

// Entry comments (PHP components_comments + admin "Comments" / "All Comments" screens). Only components with the
// "comments" field switched on accept them. Visitor comments wait for approval; staff replies are approved at once.

public class CmsComponentCommentDto
{
    public Guid Id { get; set; }
    public Guid EntryId { get; set; }
    public string EntryName { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public bool IsAdminReply { get; set; }
    public Guid? ReplyToId { get; set; }
    public string? ReplyToAuthor { get; set; }
    public DateTime CreatedOnUtc { get; set; }
}

public record ListCmsComponentCommentsQuery(
    Guid ComponentId,
    Guid? EntryId = null,
    bool? IsApproved = null,
    int Page = 1,
    int PageSize = 25) : IRequest<PaginatedList<CmsComponentCommentDto>>;

public class ListCmsComponentCommentsQueryHandler : IRequestHandler<ListCmsComponentCommentsQuery, PaginatedList<CmsComponentCommentDto>>
{
    private readonly IApplicationDbContext _db;
    public ListCmsComponentCommentsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<CmsComponentCommentDto>> Handle(ListCmsComponentCommentsQuery r, CancellationToken ct)
    {
        var q = _db.CMSComponentComments.AsNoTracking().Where(c => c.ComponentId == r.ComponentId);
        if (r.EntryId.HasValue) q = q.Where(c => c.EntryId == r.EntryId);
        if (r.IsApproved.HasValue) q = q.Where(c => c.IsApproved == r.IsApproved.Value);

        var ordered = q.OrderByDescending(c => c.CreatedOnUtc);
        var total = await ordered.CountAsync(ct);
        var page = Math.Max(1, r.Page);
        var size = Math.Clamp(r.PageSize, 1, 200);
        var items = await ordered.Skip((page - 1) * size).Take(size)
            .Select(c => new CmsComponentCommentDto
            {
                Id = c.Id,
                EntryId = c.EntryId,
                EntryName = c.Entry != null ? c.Entry.Name : string.Empty,
                Author = c.Author,
                Comment = c.Comment,
                IsApproved = c.IsApproved,
                IsAdminReply = c.IsAdminReply,
                ReplyToId = c.ReplyToId,
                ReplyToAuthor = c.ReplyTo != null ? c.ReplyTo.Author : null,
                CreatedOnUtc = c.CreatedOnUtc,
            })
            .ToListAsync(ct);
        return new PaginatedList<CmsComponentCommentDto>(items, total, page, size);
    }
}

public record SetCmsComponentCommentApprovedCommand(Guid Id, bool IsApproved) : IRequest;

public class SetCmsComponentCommentApprovedCommandHandler : IRequestHandler<SetCmsComponentCommentApprovedCommand>
{
    private readonly IApplicationDbContext _db;
    public SetCmsComponentCommentApprovedCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(SetCmsComponentCommentApprovedCommand r, CancellationToken ct)
    {
        var c = await _db.CMSComponentComments.FirstOrDefaultAsync(x => x.Id == r.Id, ct)
            ?? throw new NotFoundException(nameof(CMSComponentComment), r.Id);
        c.IsApproved = r.IsApproved;
        await _db.SaveChangesAsync(ct);
    }
}

/// <summary>Staff reply to a comment (PHP add_comment_reply). The reply is approved, and so is the comment it answers.</summary>
public record ReplyCmsComponentCommentCommand(Guid Id, string Author, string Comment) : IRequest<Guid>;

public class ReplyCmsComponentCommentCommandValidator : AbstractValidator<ReplyCmsComponentCommentCommand>
{
    public ReplyCmsComponentCommentCommandValidator()
    {
        RuleFor(x => x.Author).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(5000);
    }
}

public class ReplyCmsComponentCommentCommandHandler : IRequestHandler<ReplyCmsComponentCommentCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    public ReplyCmsComponentCommentCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(ReplyCmsComponentCommentCommand r, CancellationToken ct)
    {
        var parent = await _db.CMSComponentComments.FirstOrDefaultAsync(x => x.Id == r.Id, ct)
            ?? throw new NotFoundException(nameof(CMSComponentComment), r.Id);
        parent.IsApproved = true;
        var reply = new CMSComponentComment
        {
            ComponentId = parent.ComponentId,
            EntryId = parent.EntryId,
            ReplyToId = parent.Id,
            Author = r.Author.Trim(),
            Comment = r.Comment.Trim(),
            IsApproved = true,
            IsAdminReply = true,
        };
        _db.CMSComponentComments.Add(reply);
        await _db.SaveChangesAsync(ct);
        return reply.Id;
    }
}

/// <summary>Deletes a comment together with the replies to it.</summary>
public record DeleteCmsComponentCommentCommand(Guid Id) : IRequest;

public class DeleteCmsComponentCommentCommandHandler : IRequestHandler<DeleteCmsComponentCommentCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteCmsComponentCommentCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCmsComponentCommentCommand r, CancellationToken ct)
    {
        var c = await _db.CMSComponentComments.FirstOrDefaultAsync(x => x.Id == r.Id, ct);
        if (c is null) return;
        var replies = await _db.CMSComponentComments.Where(x => x.ReplyToId == c.Id).ToListAsync(ct);
        _db.CMSComponentComments.RemoveRange(replies);
        _db.CMSComponentComments.Remove(c);
        await _db.SaveChangesAsync(ct);
    }
}

// ---- Storefront ----

public class CmsCommentPublicDto
{
    public Guid Id { get; set; }
    public string Author { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public bool IsAdminReply { get; set; }
    public DateTime CreatedOnUtc { get; set; }
    public List<CmsCommentPublicDto> Replies { get; set; } = new();
}

internal static class PublicEntryLookup
{
    /// <summary>The live entry of an active component with comments switched on, or a 404.</summary>
    public static async Task<CMSComponentEntry> FindCommentableAsync(IApplicationDbContext db, string alias, string slug, DateTime now, CancellationToken ct)
    {
        var s = (slug ?? string.Empty).Trim();
        var entry = await db.CMSComponentEntries.Include(e => e.Component)
            .FirstOrDefaultAsync(e => e.Component!.Alias == alias && e.Component.IsActive
                && e.Slug == s && e.IsActive
                && (e.ActiveAtUtc == null || e.ActiveAtUtc <= now)
                && (e.ExpireAtUtc == null || e.ExpireAtUtc > now), ct)
            ?? throw new NotFoundException(nameof(CMSComponentEntry), s);
        if (!CmsComponentFields.Parse(entry.Component!.FieldsJson).Any(f => f.Key == "comments" && f.Enabled))
            throw new NotFoundException(nameof(CMSComponentComment), s);
        return entry;
    }
}

/// <summary>Storefront: approved comments of an entry, oldest first, with their approved replies nested.</summary>
public record GetPublicEntryCommentsQuery(string Alias, string Slug) : IRequest<IReadOnlyList<CmsCommentPublicDto>>;

public class GetPublicEntryCommentsQueryHandler : IRequestHandler<GetPublicEntryCommentsQuery, IReadOnlyList<CmsCommentPublicDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public GetPublicEntryCommentsQueryHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CmsCommentPublicDto>> Handle(GetPublicEntryCommentsQuery r, CancellationToken ct)
    {
        var entry = await PublicEntryLookup.FindCommentableAsync(_db, r.Alias, r.Slug, _clock.UtcNow, ct);
        var rows = await _db.CMSComponentComments.AsNoTracking()
            .Where(c => c.EntryId == entry.Id && c.IsApproved)
            .OrderBy(c => c.CreatedOnUtc)
            .ToListAsync(ct);

        static CmsCommentPublicDto Map(CMSComponentComment c) => new()
        {
            Id = c.Id, Author = c.Author, Comment = c.Comment, IsAdminReply = c.IsAdminReply, CreatedOnUtc = c.CreatedOnUtc,
        };

        var top = rows.Where(c => c.ReplyToId == null || rows.All(p => p.Id != c.ReplyToId)).Select(Map).ToList();
        foreach (var t in top)
            t.Replies = rows.Where(c => c.ReplyToId == t.Id).Select(Map).ToList();
        return top;
    }
}

/// <summary>Storefront: a visitor comment on an entry. It is held for approval; the spam filter screens it first.</summary>
public record PostPublicEntryCommentCommand(string Alias, string Slug, string Author, string Comment, string? Email = null, string? IpAddress = null) : IRequest;

public class PostPublicEntryCommentCommandValidator : AbstractValidator<PostPublicEntryCommentCommand>
{
    public PostPublicEntryCommentCommandValidator()
    {
        RuleFor(x => x.Author).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(5000);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public class PostPublicEntryCommentCommandHandler : IRequestHandler<PostPublicEntryCommentCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ISpamFilter _spam;

    public PostPublicEntryCommentCommandHandler(IApplicationDbContext db, IDateTimeProvider clock, ISpamFilter spam)
    {
        _db = db;
        _clock = clock;
        _spam = spam;
    }

    public async Task Handle(PostPublicEntryCommentCommand r, CancellationToken ct)
    {
        var entry = await PublicEntryLookup.FindCommentableAsync(_db, r.Alias, r.Slug, _clock.UtcNow, ct);
        await _spam.EnsureNotSpamAsync(new SpamCheckRequest(SpamForms.Comment, r.Email, r.Author, r.Comment,
            new Dictionary<string, string?> { ["author"] = r.Author, ["email"] = r.Email, ["comment"] = r.Comment }), ct);

        _db.CMSComponentComments.Add(new CMSComponentComment
        {
            ComponentId = entry.ComponentId,
            EntryId = entry.Id,
            Author = r.Author.Trim(),
            Comment = r.Comment.Trim(),
            IsApproved = false,
            IpAddress = r.IpAddress,
        });
        await _db.SaveChangesAsync(ct);
    }
}
