using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;

namespace HKPartsEcommerce.Application.Features.SystemSettings;

/// <summary>The definition fields shared by create and update (PHP add_system form).</summary>
public interface ISystemSettingDefinition
{
    string Name { get; }
    string Code { get; }
    string Type { get; }
    string? OptionsSelect { get; }
    string Tab { get; }
    string Group { get; }
    string? GroupColor { get; }
    string? Helper { get; }
    string Size { get; }
    int Sort { get; }
    bool Restricted { get; }
}

/// <summary>Adds a system setting definition (PHP "Add New Setting").</summary>
public record CreateSystemSettingCommand(
    Guid? StoreId,
    string Name,
    string Code,
    string Type,
    string? OptionsSelect,
    string Tab,
    string Group,
    string? GroupColor,
    string? Helper,
    string Size,
    int Sort,
    string? Value,
    bool Restricted = false,
    string Scope = SystemSettingScopes.System) : IRequest<SystemSettingDto>, ISystemSettingDefinition;

/// <summary>Edits a system setting definition. The scope and the value are not changed here.</summary>
public record UpdateSystemSettingCommand(
    Guid Id,
    string Name,
    string Code,
    string Type,
    string? OptionsSelect,
    string Tab,
    string Group,
    string? GroupColor,
    string? Helper,
    string Size,
    int Sort,
    bool Restricted = false) : IRequest<SystemSettingDto>, ISystemSettingDefinition;

public record DeleteSystemSettingCommand(Guid Id) : IRequest;

/// <summary>Copies the "all stores" settings a store does not have yet into that store (PHP multi-site copy).</summary>
public record CopySystemSettingsToStoreCommand(Guid StoreId) : IRequest<int>;

public abstract class SystemSettingDefinitionValidator<T> : AbstractValidator<T> where T : ISystemSettingDefinition
{
    protected SystemSettingDefinitionValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100)
            .Matches("^[a-z0-9_]+$").WithMessage("Code may use lowercase letters, digits and underscores only.");
        RuleFor(x => x.Type).Must(t => SystemSettingTypes.All.Contains(t))
            .WithMessage("Type must be field, area or select.");
        RuleFor(x => x.OptionsSelect)
            .Must(o => SystemSettingOptions.Parse(o).Count > 0)
            .When(x => x.Type == SystemSettingTypes.Select)
            .WithMessage("A dropdown needs at least one option (VALUE, LABEL | VALUE, LABEL).");
        RuleFor(x => x.Tab).MaximumLength(100); // blank = "General" (system) or "Global" (global: PHP has no tabs there)
        RuleFor(x => x.Group).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GroupColor).Must(c => SystemSettingOptions.GroupColors.Contains(c ?? string.Empty))
            .WithMessage("Group colour must be green, blue, red, orange, purple or empty (black).");
        RuleFor(x => x.Helper).MaximumLength(500);
        RuleFor(x => x.Size).Must(s => SystemSettingSizes.All.Contains(s)).WithMessage("Size must be half or full.");
        RuleFor(x => x.Sort).GreaterThanOrEqualTo(0);
    }
}

public class CreateSystemSettingCommandValidator : SystemSettingDefinitionValidator<CreateSystemSettingCommand> { }

public class UpdateSystemSettingCommandValidator : SystemSettingDefinitionValidator<UpdateSystemSettingCommand> { }

internal static class SystemSettingMapping
{
    public static void ApplyDefinition(SystemSetting e, ISystemSettingDefinition d)
    {
        e.Name = d.Name.Trim();
        e.Code = d.Code.Trim();
        e.Type = d.Type;
        e.OptionsSelect = d.Type == SystemSettingTypes.Select ? SystemSettingOptions.Clean(d.OptionsSelect) : null;
        e.Tab = string.IsNullOrWhiteSpace(d.Tab) ? (e.Scope == SystemSettingScopes.Global ? "Global" : "General") : d.Tab.Trim();
        e.Group = d.Group.Trim();
        e.GroupColor = SystemSettingOptions.Clean(d.GroupColor);
        e.Helper = SystemSettingOptions.Clean(d.Helper);
        e.Size = d.Size;
        e.Sort = d.Sort;
        e.Restricted = d.Restricted;
    }

    /// <summary>A copy of a definition and its value for another scope (store override / copy to store).</summary>
    public static SystemSetting CopyFor(SystemSetting d, Guid? storeId) => new()
    {
        StoreId = storeId,
        Scope = d.Scope,
        Restricted = d.Restricted,
        Tab = d.Tab,
        Group = d.Group,
        GroupColor = d.GroupColor,
        Name = d.Name,
        Code = d.Code,
        Value = d.Value,
        Helper = d.Helper,
        Type = d.Type,
        OptionsSelect = d.OptionsSelect,
        Size = d.Size,
        Sort = d.Sort,
    };
}

public class CreateSystemSettingCommandHandler : IRequestHandler<CreateSystemSettingCommand, SystemSettingDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;

    public CreateSystemSettingCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings)
    {
        _db = db;
        _systemSettings = systemSettings;
    }

    public async Task<SystemSettingDto> Handle(CreateSystemSettingCommand r, CancellationToken cancellationToken)
    {
        if (r.StoreId is { } storeId && !await _db.Stores.AnyAsync(s => s.Id == storeId, cancellationToken))
            throw new NotFoundException(nameof(Store), storeId);

        var code = r.Code.Trim();
        if (await _db.SystemSettings.AnyAsync(s => s.StoreId == r.StoreId && s.Code == code, cancellationToken))
            throw new ConflictException($"A setting with code '{code}' already exists here.");

        var entity = new SystemSetting { StoreId = r.StoreId, Scope = SystemSettingScope.Normalize(r.Scope), Value = SystemSettingOptions.Clean(r.Value) };
        SystemSettingMapping.ApplyDefinition(entity, r);
        _db.SystemSettings.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();
        return SystemSettingDto.From(entity);
    }
}

public class UpdateSystemSettingCommandHandler : IRequestHandler<UpdateSystemSettingCommand, SystemSettingDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;

    public UpdateSystemSettingCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings)
    {
        _db = db;
        _systemSettings = systemSettings;
    }

    public async Task<SystemSettingDto> Handle(UpdateSystemSettingCommand r, CancellationToken cancellationToken)
    {
        var entity = await _db.SystemSettings.FirstOrDefaultAsync(s => s.Id == r.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemSetting), r.Id);

        var code = r.Code.Trim();
        if (await _db.SystemSettings.AnyAsync(s => s.Id != r.Id && s.StoreId == entity.StoreId && s.Code == code, cancellationToken))
            throw new ConflictException($"A setting with code '{code}' already exists here.");

        // An "all stores" definition is shared: its store overrides follow the new definition (not the value).
        var overrides = new List<SystemSetting>();
        if (entity.StoreId is null)
        {
            var oldCode = entity.Code;
            overrides = await _db.SystemSettings
                .Where(s => s.StoreId != null && s.Code == oldCode)
                .ToListAsync(cancellationToken);
            if (!string.Equals(oldCode, code, StringComparison.OrdinalIgnoreCase)
                && await _db.SystemSettings.AnyAsync(s => s.StoreId != null && s.Code == code, cancellationToken))
                throw new ConflictException($"A store already has its own setting with code '{code}'.");
        }

        SystemSettingMapping.ApplyDefinition(entity, r);
        foreach (var o in overrides) SystemSettingMapping.ApplyDefinition(o, r);
        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();
        return SystemSettingDto.From(entity);
    }
}

public class DeleteSystemSettingCommandHandler : IRequestHandler<DeleteSystemSettingCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;

    public DeleteSystemSettingCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings)
    {
        _db = db;
        _systemSettings = systemSettings;
    }

    public async Task Handle(DeleteSystemSettingCommand r, CancellationToken cancellationToken)
    {
        var entity = await _db.SystemSettings.FirstOrDefaultAsync(s => s.Id == r.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(SystemSetting), r.Id);
        _db.SystemSettings.Remove(entity);

        // Deleting an "all stores" setting deletes the stores' overrides of it too.
        if (entity.StoreId is null)
        {
            var code = entity.Code;
            _db.SystemSettings.RemoveRange(await _db.SystemSettings
                .Where(s => s.StoreId != null && s.Code == code).ToListAsync(cancellationToken));
        }
        await _db.SaveChangesAsync(cancellationToken);
        _systemSettings.FlushCache();
    }
}

public class CopySystemSettingsToStoreCommandHandler : IRequestHandler<CopySystemSettingsToStoreCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ISystemSettingsService _systemSettings;

    public CopySystemSettingsToStoreCommandHandler(IApplicationDbContext db, ISystemSettingsService systemSettings)
    {
        _db = db;
        _systemSettings = systemSettings;
    }

    public async Task<int> Handle(CopySystemSettingsToStoreCommand r, CancellationToken cancellationToken)
    {
        if (!await _db.Stores.AnyAsync(s => s.Id == r.StoreId, cancellationToken))
            throw new NotFoundException(nameof(Store), r.StoreId);

        var existing = await _db.SystemSettings.AsNoTracking()
            .Where(s => s.StoreId == r.StoreId).Select(s => s.Code).ToListAsync(cancellationToken);
        var have = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var defaults = await _db.SystemSettings.AsNoTracking()
            .Where(s => s.StoreId == null).ToListAsync(cancellationToken);

        var added = 0;
        foreach (var d in defaults.Where(d => !have.Contains(d.Code)))
        {
            _db.SystemSettings.Add(SystemSettingMapping.CopyFor(d, r.StoreId));
            added++;
        }

        if (added > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
            _systemSettings.FlushCache();
        }
        return added;
    }
}
