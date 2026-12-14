using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;

namespace HKPartsEcommerce.Application.Features.FollowupEmails;

public class FollowupRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime? StartDateUtc { get; set; }
    public DateTime? EndDateUtc { get; set; }
    public int SendDays { get; set; }
    public int SendHours { get; set; }
    public int SendMinutes { get; set; }
    public string TemplateKey { get; set; } = string.Empty;
    public string? TemplateName { get; set; }
    public string? CopyEmail { get; set; }
    public string? SenderName { get; set; }
    public string? SenderEmail { get; set; }
    public string? Subject { get; set; }
    public Guid? DiscountId { get; set; }
    public string? DiscountName { get; set; }
    public string? CouponPrefix { get; set; }
    public bool CancelOnNewerOrder { get; set; }

    /// <summary>Emails sent by this rule.</summary>
    public int SentCount { get; set; }
    public DateTime? LastSentUtc { get; set; }

    /// <summary>PHP "Conversions": orders placed after the buyer came back through this rule's cart link.</summary>
    public int Conversions { get; set; }
}

public class FollowupLogDto
{
    public Guid Id { get; set; }
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime SentOnUtc { get; set; }
    public string Email { get; set; } = string.Empty;
    public Guid? CartId { get; set; }
    public Guid? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? CouponCode { get; set; }
}

/// <summary>Templates a rule may use: every Marketing template (the followup.* ones first).</summary>
public record FollowupTemplateOptionDto(string Key, string Name, bool Enabled);

/// <summary>Coupon promotions (PHP coupons) a rule can mint single-use codes from.</summary>
public record FollowupDiscountOptionDto(Guid Id, string Name, bool IsActive);

public record FollowupRuleOptionsDto(List<FollowupTemplateOptionDto> Templates, List<FollowupDiscountOptionDto> Discounts);

// ------------------------------------------------------------------ list / get

public record ListFollowupRulesQuery : IRequest<List<FollowupRuleDto>>;

public class ListFollowupRulesQueryHandler : IRequestHandler<ListFollowupRulesQuery, List<FollowupRuleDto>>
{
    private readonly IApplicationDbContext _db;
    public ListFollowupRulesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<FollowupRuleDto>> Handle(ListFollowupRulesQuery request, CancellationToken ct)
    {
        var rules = await _db.FollowupRules.AsNoTracking().Include(r => r.Discount).OrderBy(r => r.Name).ToListAsync(ct);
        return await FollowupRuleMapping.ToDtosAsync(_db, rules, ct);
    }
}

public record GetFollowupRuleQuery(Guid Id) : IRequest<FollowupRuleDto>;

public class GetFollowupRuleQueryHandler : IRequestHandler<GetFollowupRuleQuery, FollowupRuleDto>
{
    private readonly IApplicationDbContext _db;
    public GetFollowupRuleQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<FollowupRuleDto> Handle(GetFollowupRuleQuery request, CancellationToken ct)
    {
        var rule = await _db.FollowupRules.AsNoTracking().Include(r => r.Discount).FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(FollowupRule), request.Id);
        return (await FollowupRuleMapping.ToDtosAsync(_db, new List<FollowupRule> { rule }, ct))[0];
    }
}

public record GetFollowupRuleOptionsQuery : IRequest<FollowupRuleOptionsDto>;

public class GetFollowupRuleOptionsQueryHandler : IRequestHandler<GetFollowupRuleOptionsQuery, FollowupRuleOptionsDto>
{
    private readonly IApplicationDbContext _db;
    public GetFollowupRuleOptionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<FollowupRuleOptionsDto> Handle(GetFollowupRuleOptionsQuery request, CancellationToken ct)
    {
        var templates = (await _db.EmailTemplates.AsNoTracking()
                .Where(t => t.Category == NotificationCategory.Marketing || t.TemplateKey.StartsWith("followup."))
                .Select(t => new { t.TemplateKey, t.Name, t.Enabled })
                .ToListAsync(ct))
            .OrderBy(t => t.TemplateKey.StartsWith("followup.") ? 0 : 1).ThenBy(t => t.Name)
            .Select(t => new FollowupTemplateOptionDto(t.TemplateKey, t.Name, t.Enabled))
            .ToList();
        var discounts = await _db.Discounts.AsNoTracking().Where(d => d.RequiresCoupon)
            .OrderByDescending(d => d.IsActive).ThenBy(d => d.Name)
            .Select(d => new FollowupDiscountOptionDto(d.Id, d.Name, d.IsActive))
            .ToListAsync(ct);
        return new FollowupRuleOptionsDto(templates, discounts);
    }
}

internal static class FollowupRuleMapping
{
    public static async Task<List<FollowupRuleDto>> ToDtosAsync(IApplicationDbContext db, List<FollowupRule> rules, CancellationToken ct)
    {
        var ids = rules.Select(r => r.Id).ToList();
        var stats = await db.FollowupLogs.AsNoTracking().Where(l => ids.Contains(l.RuleId))
            .GroupBy(l => l.RuleId)
            .Select(g => new { RuleId = g.Key, Count = g.Count(), Last = g.Max(l => l.SentOnUtc) })
            .ToDictionaryAsync(x => x.RuleId, ct);
        var conversions = await db.Orders.AsNoTracking().Where(o => o.FollowupRuleId != null && ids.Contains(o.FollowupRuleId.Value))
            .GroupBy(o => o.FollowupRuleId!.Value)
            .Select(g => new { RuleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RuleId, x => x.Count, ct);
        var keys = rules.Select(r => r.TemplateKey).Distinct().ToList();
        var templates = await db.EmailTemplates.AsNoTracking().Where(t => keys.Contains(t.TemplateKey))
            .ToDictionaryAsync(t => t.TemplateKey, t => t.Name, ct);

        return rules.Select(r => new FollowupRuleDto
        {
            Id = r.Id,
            Name = r.Name,
            IsActive = r.IsActive,
            Type = r.Type.ToString(),
            StartDateUtc = r.StartDateUtc,
            EndDateUtc = r.EndDateUtc,
            SendDays = r.SendDays,
            SendHours = r.SendHours,
            SendMinutes = r.SendMinutes,
            TemplateKey = r.TemplateKey,
            TemplateName = templates.GetValueOrDefault(r.TemplateKey),
            CopyEmail = r.CopyEmail,
            SenderName = r.SenderName,
            SenderEmail = r.SenderEmail,
            Subject = r.Subject,
            DiscountId = r.DiscountId,
            DiscountName = r.Discount?.Name,
            CouponPrefix = r.CouponPrefix,
            CancelOnNewerOrder = r.CancelOnNewerOrder,
            SentCount = stats.TryGetValue(r.Id, out var s) ? s.Count : 0,
            LastSentUtc = stats.TryGetValue(r.Id, out var s2) ? s2.Last : null,
            Conversions = conversions.GetValueOrDefault(r.Id),
        }).ToList();
    }
}

// ------------------------------------------------------------------ save

/// <summary>Creates (Id null) or updates a followup rule (PHP FollowupController saveFollowup).</summary>
public record SaveFollowupRuleCommand(
    Guid? Id,
    string Name,
    bool IsActive,
    string Type,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    int SendDays,
    int SendHours,
    int SendMinutes,
    string TemplateKey,
    string? CopyEmail,
    string? SenderName,
    string? SenderEmail,
    string? Subject,
    Guid? DiscountId,
    string? CouponPrefix,
    bool CancelOnNewerOrder) : IRequest<FollowupRuleDto>;

public class SaveFollowupRuleCommandValidator : AbstractValidator<SaveFollowupRuleCommand>
{
    public SaveFollowupRuleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).Must(t => Enum.TryParse<FollowupRuleType>(t, true, out var v) && Enum.IsDefined(v))
            .WithMessage("Type must be AbandonedCart, OrderFollowup or Review.");
        // PHP dropdowns: 0–30 days, 0–23 hours, 0–59 minutes.
        RuleFor(x => x.SendDays).InclusiveBetween(0, 365);
        RuleFor(x => x.SendHours).InclusiveBetween(0, 23);
        RuleFor(x => x.SendMinutes).InclusiveBetween(0, 59);
        RuleFor(x => x).Must(x => x.SendDays + x.SendHours + x.SendMinutes > 0)
            .WithName("SendDays").WithMessage("Set a delay of at least one minute.");
        RuleFor(x => x.TemplateKey).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Subject).MaximumLength(500);
        RuleFor(x => x.SenderName).MaximumLength(200);
        RuleFor(x => x.SenderEmail).MaximumLength(255).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.SenderEmail));
        RuleFor(x => x.CopyEmail).MaximumLength(255)
            .Must(v => TemplatedStaffEmail.Split(v).All(e => e.Contains('@')))
            .When(x => !string.IsNullOrWhiteSpace(x.CopyEmail))
            .WithMessage("Copy Email must be one or more email addresses separated by commas.");
        RuleFor(x => x.CouponPrefix).MaximumLength(20).Matches("^[A-Za-z0-9_-]*$")
            .When(x => !string.IsNullOrEmpty(x.CouponPrefix))
            .WithMessage("The coupon prefix may only use letters, digits, - and _.");
        RuleFor(x => x).Must(x => x.EndDateUtc is null || x.StartDateUtc is null || x.EndDateUtc >= x.StartDateUtc)
            .WithName("EndDateUtc").WithMessage("The end date must be after the start date.");
    }
}

public class SaveFollowupRuleCommandHandler : IRequestHandler<SaveFollowupRuleCommand, FollowupRuleDto>
{
    private readonly IApplicationDbContext _db;
    public SaveFollowupRuleCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<FollowupRuleDto> Handle(SaveFollowupRuleCommand r, CancellationToken ct)
    {
        var templateKey = r.TemplateKey.Trim();
        if (!await _db.EmailTemplates.AnyAsync(t => t.TemplateKey == templateKey, ct))
            throw new NotFoundException(nameof(EmailTemplate), templateKey);
        if (r.DiscountId is { } discountId && !await _db.Discounts.AnyAsync(d => d.Id == discountId, ct))
            throw new NotFoundException(nameof(Discount), discountId);

        FollowupRule rule;
        if (r.Id is { } id)
        {
            rule = await _db.FollowupRules.FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException(nameof(FollowupRule), id);
        }
        else
        {
            rule = new FollowupRule();
            _db.FollowupRules.Add(rule);
        }

        static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        rule.Name = r.Name.Trim();
        rule.IsActive = r.IsActive;
        rule.Type = Enum.Parse<FollowupRuleType>(r.Type, true);
        rule.StartDateUtc = r.StartDateUtc;
        rule.EndDateUtc = r.EndDateUtc;
        rule.SendDays = r.SendDays;
        rule.SendHours = r.SendHours;
        rule.SendMinutes = r.SendMinutes;
        rule.TemplateKey = templateKey;
        rule.CopyEmail = Clean(r.CopyEmail)?.Replace(" ", string.Empty);
        rule.SenderName = Clean(r.SenderName);
        rule.SenderEmail = Clean(r.SenderEmail);
        rule.Subject = Clean(r.Subject);
        rule.DiscountId = r.DiscountId;
        rule.CouponPrefix = r.DiscountId is null ? null : Clean(r.CouponPrefix);
        rule.CancelOnNewerOrder = r.CancelOnNewerOrder;

        await _db.SaveChangesAsync(ct);
        rule.Discount = rule.DiscountId is null ? null : await _db.Discounts.AsNoTracking().FirstOrDefaultAsync(d => d.Id == rule.DiscountId, ct);
        return (await FollowupRuleMapping.ToDtosAsync(_db, new List<FollowupRule> { rule }, ct))[0];
    }
}

// ------------------------------------------------------------------ delete

/// <summary>Deletes a rule and its send log; orders and carts it brought back lose the link (their conversion count goes with the rule).</summary>
public record DeleteFollowupRuleCommand(Guid Id) : IRequest;

public class DeleteFollowupRuleCommandHandler : IRequestHandler<DeleteFollowupRuleCommand>
{
    private readonly IApplicationDbContext _db;
    public DeleteFollowupRuleCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteFollowupRuleCommand request, CancellationToken ct)
    {
        var rule = await _db.FollowupRules.FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(FollowupRule), request.Id);
        var id = rule.Id;
        foreach (var o in await _db.Orders.IgnoreQueryFilters().Where(o => o.FollowupRuleId == id).ToListAsync(ct)) o.FollowupRuleId = null;
        foreach (var c in await _db.Carts.Where(c => c.FollowupRuleId == id).ToListAsync(ct)) c.FollowupRuleId = null;
        _db.FollowupRules.Remove(rule);
        await _db.SaveChangesAsync(ct);
    }
}

// ------------------------------------------------------------------ test send

/// <summary>PHP "Test": sends the rule's email to an address with sample content (nothing is logged, no coupon minted).</summary>
public record SendFollowupTestCommand(Guid Id, string Email) : IRequest<bool>;

public class SendFollowupTestCommandValidator : AbstractValidator<SendFollowupTestCommand>
{
    public SendFollowupTestCommandValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
}

public class SendFollowupTestCommandHandler : IRequestHandler<SendFollowupTestCommand, bool>
{
    private readonly IApplicationDbContext _db;
    private readonly FollowupEmailComposer _composer;

    public SendFollowupTestCommandHandler(IApplicationDbContext db, IEmailTemplateSender templates, IFollowupLinkTokenService tokens, IStorefrontUrlBuilder urls)
    {
        _db = db;
        _composer = new FollowupEmailComposer(db, templates, tokens, urls);
    }

    public async Task<bool> Handle(SendFollowupTestCommand request, CancellationToken ct)
    {
        var rule = await _db.FollowupRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(FollowupRule), request.Id);
        if (!await _composer.SendTestAsync(rule, request.Email.Trim(), ct))
            throw new ConflictException($"The email template '{rule.TemplateKey}' is missing or switched off in Email Templates.");
        return true;
    }
}

// ------------------------------------------------------------------ log

public record ListFollowupLogsQuery(Guid? RuleId = null, string? Search = null, int Page = 1, int PageSize = 25) : IRequest<PaginatedList<FollowupLogDto>>;

public class ListFollowupLogsQueryHandler : IRequestHandler<ListFollowupLogsQuery, PaginatedList<FollowupLogDto>>
{
    private readonly IApplicationDbContext _db;
    public ListFollowupLogsQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<PaginatedList<FollowupLogDto>> Handle(ListFollowupLogsQuery request, CancellationToken ct)
    {
        var q = _db.FollowupLogs.AsNoTracking();
        if (request.RuleId is { } ruleId) q = q.Where(l => l.RuleId == ruleId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim();
            q = q.Where(l => l.Email.Contains(s) || (l.CouponCode != null && l.CouponCode.Contains(s)));
        }

        var projected = q.OrderByDescending(l => l.SentOnUtc).Select(l => new FollowupLogDto
        {
            Id = l.Id,
            RuleId = l.RuleId,
            RuleName = l.Rule!.Name,
            Type = l.Type.ToString(),
            SentOnUtc = l.SentOnUtc,
            Email = l.Email,
            CartId = l.CartId,
            OrderId = l.OrderId,
            OrderNumber = _db.Orders.Where(o => o.Id == l.OrderId).Select(o => o.OrderNumber).FirstOrDefault(),
            CouponCode = l.CouponCode,
        });
        return PaginatedList<FollowupLogDto>.CreateAsync(projected, Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, 200), ct);
    }
}
