using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Common.Models;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.Spam;

// ---------------------------------------------------------------------------------------------------------
// Spam Filter (PHP parity: Tools → Spam Filter, the spam-protect package). Settings (on/off, Akismet key,
// duplicate window, which forms) live in PlatformSettings; blocked submissions are listed in the spam log.
// ---------------------------------------------------------------------------------------------------------

/// <summary>Storefront forms the filter can screen.</summary>
public static class SpamForms
{
    public const string ContactUs = "contact-us";
    public const string Register = "register";
    public const string CheckoutRegister = "checkout-register";
    public const string Review = "review";
    public const string Question = "question";
    public const string Comment = "comment";

    public static readonly string[] All = { ContactUs, Register, CheckoutRegister, Review, Question, Comment };
}

/// <summary>Resolved settings (the API key decrypted) for the filter itself.</summary>
public sealed record SpamFilterSettings(bool Enabled, string? ApiKey, int DuplicateWindowMinutes, IReadOnlyList<string> Forms)
{
    public const string EnabledKey = "Spam.Enabled";
    public const string ApiKeyKey = "Spam.AkismetApiKey";
    public const string WindowKey = "Spam.DuplicateWindowMinutes";
    public const string FormsKey = "Spam.Forms";

    public static async Task<SpamFilterSettings> ReadAsync(ISettingsService settings, ICredentialVault vault, CancellationToken ct)
    {
        var enabled = string.Equals(await settings.GetValueAsync(EnabledKey, ct), "true", StringComparison.OrdinalIgnoreCase);
        var cipher = await settings.GetValueAsync(ApiKeyKey, ct);
        var key = string.IsNullOrWhiteSpace(cipher) ? null : vault.Decrypt(cipher);
        var window = int.TryParse(await settings.GetValueAsync(WindowKey, ct), out var w) ? w : 1;
        var formsRaw = await settings.GetValueAsync(FormsKey, ct);
        var forms = string.IsNullOrWhiteSpace(formsRaw)
            ? new[] { SpamForms.ContactUs, SpamForms.Register }
            : formsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new SpamFilterSettings(enabled, key, window, forms);
    }
}

public class SpamFilterSettingsDto
{
    public bool Enabled { get; set; }
    public bool HasApiKey { get; set; }
    /// <summary>Last 4 characters of the key, for recognition.</summary>
    public string? ApiKeyHint { get; set; }
    public int DuplicateWindowMinutes { get; set; }
    public List<string> Forms { get; set; } = new();
    public int BlockedLast30Days { get; set; }
}

public record GetSpamFilterSettingsQuery : IRequest<SpamFilterSettingsDto>;

public class GetSpamFilterSettingsQueryHandler : IRequestHandler<GetSpamFilterSettingsQuery, SpamFilterSettingsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly ICredentialVault _vault;
    private readonly IDateTimeProvider _clock;

    public GetSpamFilterSettingsQueryHandler(IApplicationDbContext db, ISettingsService settings, ICredentialVault vault, IDateTimeProvider clock)
    {
        _db = db;
        _settings = settings;
        _vault = vault;
        _clock = clock;
    }

    public async Task<SpamFilterSettingsDto> Handle(GetSpamFilterSettingsQuery request, CancellationToken ct)
    {
        var s = await SpamFilterSettings.ReadAsync(_settings, _vault, ct);
        var since = _clock.UtcNow.AddDays(-30);
        return new SpamFilterSettingsDto
        {
            Enabled = s.Enabled,
            HasApiKey = !string.IsNullOrWhiteSpace(s.ApiKey),
            ApiKeyHint = string.IsNullOrWhiteSpace(s.ApiKey) ? null : "…" + s.ApiKey![^Math.Min(4, s.ApiKey.Length)..],
            DuplicateWindowMinutes = s.DuplicateWindowMinutes,
            Forms = s.Forms.ToList(),
            BlockedLast30Days = await _db.SpamLogEntries.CountAsync(e => e.CreatedOnUtc >= since, ct),
        };
    }
}

/// <param name="ApiKey">null = keep the stored key; "" = remove it; otherwise the new key (stored encrypted).</param>
public record UpdateSpamFilterSettingsCommand(bool Enabled, string? ApiKey, int DuplicateWindowMinutes, List<string>? Forms)
    : IRequest<SpamFilterSettingsDto>;

public class UpdateSpamFilterSettingsCommandValidator : AbstractValidator<UpdateSpamFilterSettingsCommand>
{
    public UpdateSpamFilterSettingsCommandValidator()
    {
        RuleFor(x => x.DuplicateWindowMinutes).InclusiveBetween(0, 1440);
        RuleFor(x => x.ApiKey).MaximumLength(100);
        RuleForEach(x => x.Forms).Must(f => SpamForms.All.Contains(f)).WithMessage("Unknown form type.");
    }
}

public class UpdateSpamFilterSettingsCommandHandler : IRequestHandler<UpdateSpamFilterSettingsCommand, SpamFilterSettingsDto>
{
    private readonly ISettingsService _settings;
    private readonly ICredentialVault _vault;
    private readonly IMediator _mediator;

    public UpdateSpamFilterSettingsCommandHandler(ISettingsService settings, ICredentialVault vault, IMediator mediator)
    {
        _settings = settings;
        _vault = vault;
        _mediator = mediator;
    }

    public async Task<SpamFilterSettingsDto> Handle(UpdateSpamFilterSettingsCommand r, CancellationToken ct)
    {
        await _settings.SetAsync(SpamFilterSettings.EnabledKey, r.Enabled ? "true" : "false", ct);
        await _settings.SetAsync(SpamFilterSettings.WindowKey, r.DuplicateWindowMinutes.ToString(), ct);
        await _settings.SetAsync(SpamFilterSettings.FormsKey, string.Join(',', (r.Forms ?? new()).Distinct()), ct);
        if (r.ApiKey is not null)
            await _settings.SetAsync(SpamFilterSettings.ApiKeyKey, r.ApiKey.Trim().Length == 0 ? null : _vault.Encrypt(r.ApiKey.Trim()), ct);
        return await _mediator.Send(new GetSpamFilterSettingsQuery(), ct);
    }
}

/// <summary>Checks a key (or the stored one when none is sent) with Akismet verify-key.</summary>
public record VerifySpamFilterKeyCommand(string? ApiKey) : IRequest<bool>;

public class VerifySpamFilterKeyCommandHandler : IRequestHandler<VerifySpamFilterKeyCommand, bool>
{
    private readonly ISpamFilter _filter;
    private readonly ISettingsService _settings;
    private readonly ICredentialVault _vault;

    public VerifySpamFilterKeyCommandHandler(ISpamFilter filter, ISettingsService settings, ICredentialVault vault)
    {
        _filter = filter;
        _settings = settings;
        _vault = vault;
    }

    public async Task<bool> Handle(VerifySpamFilterKeyCommand r, CancellationToken ct)
    {
        var key = string.IsNullOrWhiteSpace(r.ApiKey) ? (await SpamFilterSettings.ReadAsync(_settings, _vault, ct)).ApiKey : r.ApiKey.Trim();
        if (string.IsNullOrWhiteSpace(key))
            throw new ConflictException("Enter an Akismet API key first.");
        try { return await _filter.VerifyKeyAsync(key, ct); }
        catch (HttpRequestException ex) { throw new ConflictException("Akismet could not be reached: " + ex.Message); }
    }
}

// ---- Log -------------------------------------------------------------------------------------------------

public class SpamLogEntryDto
{
    public Guid Id { get; set; }
    public string? IpAddress { get; set; }
    public string? Email { get; set; }
    public string FormType { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedOnUtc { get; set; }
    /// <summary>Submitted fields (detail only).</summary>
    public Dictionary<string, string?>? Fields { get; set; }

    public static SpamLogEntryDto From(SpamLogEntry e, bool withFields = false)
    {
        var dto = new SpamLogEntryDto
        {
            Id = e.Id, IpAddress = e.IpAddress, Email = e.Email, FormType = e.FormType, Reason = e.Reason, CreatedOnUtc = e.CreatedOnUtc,
        };
        if (withFields)
        {
            try { dto.Fields = JsonSerializer.Deserialize<Dictionary<string, string?>>(e.ContentJson); }
            catch (JsonException) { dto.Fields = new() { ["raw"] = e.ContentJson }; }
        }
        return dto;
    }
}

/// <summary>Newest first (PHP listed 100 per page by id desc).</summary>
public record ListSpamLogQuery(int Page = 1, int PageSize = 50, string? Search = null, string? FormType = null)
    : IRequest<PaginatedList<SpamLogEntryDto>>;

public class ListSpamLogQueryHandler : IRequestHandler<ListSpamLogQuery, PaginatedList<SpamLogEntryDto>>
{
    private readonly IApplicationDbContext _db;
    public ListSpamLogQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaginatedList<SpamLogEntryDto>> Handle(ListSpamLogQuery r, CancellationToken ct)
    {
        var q = _db.SpamLogEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(r.Search))
        {
            var term = r.Search.Trim();
            q = q.Where(e => (e.Email != null && e.Email.Contains(term)) || (e.IpAddress != null && e.IpAddress.Contains(term)));
        }
        if (!string.IsNullOrWhiteSpace(r.FormType)) q = q.Where(e => e.FormType == r.FormType);
        var page = await PaginatedList<SpamLogEntry>.CreateAsync(q.OrderByDescending(e => e.CreatedOnUtc), r.Page, r.PageSize, ct);
        return new PaginatedList<SpamLogEntryDto>(page.Items.Select(e => SpamLogEntryDto.From(e)).ToList(), page.TotalCount, page.PageNumber, page.PageSize);
    }
}

public record GetSpamLogEntryQuery(Guid Id) : IRequest<SpamLogEntryDto>;

public class GetSpamLogEntryQueryHandler : IRequestHandler<GetSpamLogEntryQuery, SpamLogEntryDto>
{
    private readonly IApplicationDbContext _db;
    public GetSpamLogEntryQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<SpamLogEntryDto> Handle(GetSpamLogEntryQuery r, CancellationToken ct)
    {
        var e = await _db.SpamLogEntries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.Id, ct)
            ?? throw new NotFoundException(nameof(SpamLogEntry), r.Id);
        return SpamLogEntryDto.From(e, withFields: true);
    }
}

/// <summary>Deletes one entry, or with <c>Id</c> null, every entry older than <c>OlderThanDays</c> (0 = all).</summary>
public record DeleteSpamLogCommand(Guid? Id, int OlderThanDays = 0) : IRequest<int>;

public class DeleteSpamLogCommandHandler : IRequestHandler<DeleteSpamLogCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public DeleteSpamLogCommandHandler(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<int> Handle(DeleteSpamLogCommand r, CancellationToken ct)
    {
        if (r.Id is Guid id)
            return await _db.SpamLogEntries.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        var cutoff = _clock.UtcNow.AddDays(-Math.Max(0, r.OlderThanDays));
        return await _db.SpamLogEntries.Where(e => r.OlderThanDays == 0 || e.CreatedOnUtc < cutoff).ExecuteDeleteAsync(ct);
    }
}
