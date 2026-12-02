using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using ValidationException = HKPartsEcommerce.Application.Common.Exceptions.ValidationException;

namespace HKPartsEcommerce.Application.Features.Customers;

// ---------------------------------------------------------------------------------------------------------
// Customer Attributes (PHP parity: Settings → Customers → Attributes). Extra fields staff fill in on a
// customer account: dropdown (with choices), text field, text area or WYSIWYG; optionally required.
// ---------------------------------------------------------------------------------------------------------

public class CustomerAttributeChoiceDto
{
    public Guid Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public static CustomerAttributeChoiceDto From(CustomerAttributeChoice c) => new() { Id = c.Id, Value = c.Value, SortOrder = c.SortOrder };
}

public class CustomerAttributeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; }
    public int ChoiceCount { get; set; }
    /// <summary>How many customers carry an answer (shown before a delete, which clears them).</summary>
    public int AnswerCount { get; set; }
    public List<CustomerAttributeChoiceDto> Choices { get; set; } = new();

    public static CustomerAttributeDto From(CustomerAttribute a) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Code = a.Code,
        Type = a.Type.ToString(),
        IsRequired = a.IsRequired,
        IsActive = a.IsActive,
        ChoiceCount = a.Choices.Count,
        Choices = a.Choices.OrderBy(c => c.SortOrder).ThenBy(c => c.Value).Select(CustomerAttributeChoiceDto.From).ToList(),
    };
}

// ---- Admin queries ---------------------------------------------------------------------------------------

/// <summary>Every attribute, ordered by name like the PHP listing.</summary>
public record ListCustomerAttributesQuery : IRequest<List<CustomerAttributeDto>>;

public class ListCustomerAttributesQueryHandler : IRequestHandler<ListCustomerAttributesQuery, List<CustomerAttributeDto>>
{
    private readonly IApplicationDbContext _db;

    public ListCustomerAttributesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CustomerAttributeDto>> Handle(ListCustomerAttributesQuery request, CancellationToken ct)
    {
        var rows = await _db.CustomerAttributes.AsNoTracking().Include(a => a.Choices).OrderBy(a => a.Name).ToListAsync(ct);
        var counts = await _db.CustomerAttributeValues.AsNoTracking()
            .GroupBy(v => v.CustomerAttributeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return rows.Select(a =>
        {
            var dto = CustomerAttributeDto.From(a);
            dto.AnswerCount = counts.GetValueOrDefault(a.Id);
            return dto;
        }).ToList();
    }
}

public record GetCustomerAttributeQuery(Guid Id) : IRequest<CustomerAttributeDto>;

public class GetCustomerAttributeQueryHandler : IRequestHandler<GetCustomerAttributeQuery, CustomerAttributeDto>
{
    private readonly IApplicationDbContext _db;

    public GetCustomerAttributeQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CustomerAttributeDto> Handle(GetCustomerAttributeQuery request, CancellationToken ct)
    {
        var a = await _db.CustomerAttributes.AsNoTracking().Include(x => x.Choices).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(CustomerAttribute), request.Id);
        var dto = CustomerAttributeDto.From(a);
        dto.AnswerCount = await _db.CustomerAttributeValues.CountAsync(v => v.CustomerAttributeId == a.Id, ct);
        return dto;
    }
}

// ---- Admin create / update / delete ----------------------------------------------------------------------

/// <param name="Type">Used on create only; PHP fixed the type once the attribute existed.</param>
public record SaveCustomerAttributeCommand(
    Guid? Id,
    string Name,
    string Code,
    CustomerAttributeType Type,
    bool IsRequired,
    bool IsActive) : IRequest<CustomerAttributeDto>;

public class SaveCustomerAttributeCommandValidator : AbstractValidator<SaveCustomerAttributeCommand>
{
    public SaveCustomerAttributeCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CustomerAttribute.NameMaxLength);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(CustomerAttribute.CodeMaxLength)
            .Matches("^[A-Za-z0-9_\\-]+$").WithMessage("Code may only contain letters, digits, '-' and '_'.");
        RuleFor(x => x.Type).IsInEnum();
    }
}

public class SaveCustomerAttributeCommandHandler : IRequestHandler<SaveCustomerAttributeCommand, CustomerAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public SaveCustomerAttributeCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<CustomerAttributeDto> Handle(SaveCustomerAttributeCommand r, CancellationToken ct)
    {
        var code = r.Code.Trim();
        if (await _db.CustomerAttributes.AnyAsync(a => a.Code == code && a.Id != r.Id, ct))
            throw new ValidationException(new[] { new ValidationFailure(nameof(r.Code), "Another attribute already uses this code.") });

        CustomerAttribute entity;
        if (r.Id is Guid id)
        {
            entity = await _db.CustomerAttributes.FirstOrDefaultAsync(a => a.Id == id, ct)
                ?? throw new NotFoundException(nameof(CustomerAttribute), id);
        }
        else
        {
            entity = new CustomerAttribute { Type = r.Type };
            _db.CustomerAttributes.Add(entity);
        }

        entity.Name = r.Name.Trim();
        entity.Code = code;
        entity.IsRequired = r.IsRequired;
        entity.IsActive = r.IsActive;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetCustomerAttributeQuery(entity.Id), ct);
    }
}

/// <summary>Deletes the attribute, its choices and every customer.s answer to it (PHP nulled the customer column).</summary>
public record DeleteCustomerAttributeCommand(Guid Id) : IRequest;

public class DeleteCustomerAttributeCommandHandler : IRequestHandler<DeleteCustomerAttributeCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteCustomerAttributeCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteCustomerAttributeCommand r, CancellationToken ct)
    {
        var entity = await _db.CustomerAttributes.Include(a => a.Choices).FirstOrDefaultAsync(a => a.Id == r.Id, ct)
            ?? throw new NotFoundException(nameof(CustomerAttribute), r.Id);
        await _db.CustomerAttributeValues.Where(v => v.CustomerAttributeId == r.Id).ExecuteDeleteAsync(ct);
        _db.CustomerAttributes.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}

// ---- Choices (dropdown attributes) -----------------------------------------------------------------------

public record SaveCustomerAttributeChoiceCommand(Guid CustomerAttributeId, Guid? Id, string Value) : IRequest<CustomerAttributeDto>;

public class SaveCustomerAttributeChoiceCommandValidator : AbstractValidator<SaveCustomerAttributeChoiceCommand>
{
    public SaveCustomerAttributeChoiceCommandValidator()
    {
        RuleFor(x => x.Value).NotEmpty().MaximumLength(CustomerAttributeChoice.ValueMaxLength);
    }
}

public class SaveCustomerAttributeChoiceCommandHandler : IRequestHandler<SaveCustomerAttributeChoiceCommand, CustomerAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public SaveCustomerAttributeChoiceCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<CustomerAttributeDto> Handle(SaveCustomerAttributeChoiceCommand r, CancellationToken ct)
    {
        var attribute = await _db.CustomerAttributes.Include(a => a.Choices).FirstOrDefaultAsync(a => a.Id == r.CustomerAttributeId, ct)
            ?? throw new NotFoundException(nameof(CustomerAttribute), r.CustomerAttributeId);
        if (attribute.Type != CustomerAttributeType.Dropdown)
            throw new ConflictException("Only dropdown attributes have choices.");

        var value = r.Value.Trim();
        if (attribute.Choices.Any(c => c.Id != r.Id && string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationException(new[] { new ValidationFailure(nameof(r.Value), "This choice already exists.") });

        if (r.Id is Guid id)
        {
            var choice = attribute.Choices.FirstOrDefault(c => c.Id == id)
                ?? throw new NotFoundException(nameof(CustomerAttributeChoice), id);
            choice.Value = value;
        }
        else
        {
            // Next sort = max + 1, like the PHP choiceAddPost.
            _db.CustomerAttributeChoices.Add(new CustomerAttributeChoice
            {
                CustomerAttributeId = attribute.Id,
                Value = value,
                SortOrder = attribute.Choices.Count == 0 ? 1 : attribute.Choices.Max(c => c.SortOrder) + 1,
            });
        }
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetCustomerAttributeQuery(attribute.Id), ct);
    }
}

/// <summary>Deletes a choice and renumbers the rest 1..n (PHP choiceDelete). Answers already saved on customers keep their text.</summary>
public record DeleteCustomerAttributeChoiceCommand(Guid CustomerAttributeId, Guid Id) : IRequest<CustomerAttributeDto>;

public class DeleteCustomerAttributeChoiceCommandHandler : IRequestHandler<DeleteCustomerAttributeChoiceCommand, CustomerAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public DeleteCustomerAttributeChoiceCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<CustomerAttributeDto> Handle(DeleteCustomerAttributeChoiceCommand r, CancellationToken ct)
    {
        var choices = await _db.CustomerAttributeChoices.Where(c => c.CustomerAttributeId == r.CustomerAttributeId)
            .OrderBy(c => c.SortOrder).ToListAsync(ct);
        var target = choices.FirstOrDefault(c => c.Id == r.Id) ?? throw new NotFoundException(nameof(CustomerAttributeChoice), r.Id);
        _db.CustomerAttributeChoices.Remove(target);
        var sort = 1;
        foreach (var c in choices.Where(c => c.Id != r.Id))
            c.SortOrder = sort++;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetCustomerAttributeQuery(r.CustomerAttributeId), ct);
    }
}

/// <summary>Saves a new choice order (drag and drop in the admin). Ids not listed keep their place after the listed ones.</summary>
public record ReorderCustomerAttributeChoicesCommand(Guid CustomerAttributeId, List<Guid> ChoiceIds) : IRequest<CustomerAttributeDto>;

public class ReorderCustomerAttributeChoicesCommandHandler : IRequestHandler<ReorderCustomerAttributeChoicesCommand, CustomerAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public ReorderCustomerAttributeChoicesCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<CustomerAttributeDto> Handle(ReorderCustomerAttributeChoicesCommand r, CancellationToken ct)
    {
        var choices = await _db.CustomerAttributeChoices.Where(c => c.CustomerAttributeId == r.CustomerAttributeId)
            .OrderBy(c => c.SortOrder).ToListAsync(ct);
        var ordered = (r.ChoiceIds ?? new())
            .Select(id => choices.FirstOrDefault(c => c.Id == id))
            .Where(c => c is not null)
            .Concat(choices.Where(c => r.ChoiceIds?.Contains(c.Id) != true))
            .Distinct()
            .ToList();
        var sort = 1;
        foreach (var c in ordered)
            c!.SortOrder = sort++;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetCustomerAttributeQuery(r.CustomerAttributeId), ct);
    }
}

// ---- Storefront ------------------------------------------------------------------------------------------

// ---- Values on a customer account ------------------------------------------------------------------------

/// <summary>One attribute with this customer's answer (empty when unanswered), for the admin customer page.</summary>
public class CustomerAttributeValueDto
{
    public Guid CustomerAttributeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; }
    public List<string> Choices { get; set; } = new();
    public string Value { get; set; } = string.Empty;
}

public record CustomerAttributeAnswer(Guid CustomerAttributeId, string? Value);

/// <summary>
/// The active attributes (plus any inactive one this customer already answered) with the customer's values,
/// in name order like the PHP customer edit form.
/// </summary>
public record GetCustomerAttributeValuesQuery(Guid CustomerId) : IRequest<List<CustomerAttributeValueDto>>;

public class GetCustomerAttributeValuesQueryHandler : IRequestHandler<GetCustomerAttributeValuesQuery, List<CustomerAttributeValueDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCustomerAttributeValuesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CustomerAttributeValueDto>> Handle(GetCustomerAttributeValuesQuery r, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == r.CustomerId, ct))
            throw new NotFoundException(nameof(Customer), r.CustomerId);

        var values = await _db.CustomerAttributeValues.AsNoTracking()
            .Where(v => v.CustomerId == r.CustomerId)
            .ToDictionaryAsync(v => v.CustomerAttributeId, v => v.Value, ct);
        var attributes = await _db.CustomerAttributes.AsNoTracking().Include(a => a.Choices)
            .Where(a => a.IsActive || values.Keys.Contains(a.Id))
            .OrderBy(a => a.Name).ToListAsync(ct);

        return attributes.Select(a => new CustomerAttributeValueDto
        {
            CustomerAttributeId = a.Id,
            Name = a.Name,
            Code = a.Code,
            Type = a.Type.ToString(),
            IsRequired = a.IsRequired,
            IsActive = a.IsActive,
            Choices = a.Choices.OrderBy(c => c.SortOrder).ThenBy(c => c.Value).Select(c => c.Value).ToList(),
            Value = values.GetValueOrDefault(a.Id, string.Empty),
        }).ToList();
    }
}

/// <summary>
/// Saves a customer's answers. Every active required attribute must be answered; a dropdown answer must be one
/// of its choices; a text field is limited to 255 characters. An empty answer removes the stored value.
/// Attributes not sent are left unchanged.
/// </summary>
public record SaveCustomerAttributeValuesCommand(Guid CustomerId, List<CustomerAttributeAnswer> Answers) : IRequest<List<CustomerAttributeValueDto>>;

public class SaveCustomerAttributeValuesCommandHandler : IRequestHandler<SaveCustomerAttributeValuesCommand, List<CustomerAttributeValueDto>>
{
    public const int TextFieldMaxLength = 255;

    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;
    private readonly IDateTimeProvider _clock;

    public SaveCustomerAttributeValuesCommandHandler(IApplicationDbContext db, IMediator mediator, IDateTimeProvider clock)
    {
        _db = db;
        _mediator = mediator;
        _clock = clock;
    }

    public async Task<List<CustomerAttributeValueDto>> Handle(SaveCustomerAttributeValuesCommand r, CancellationToken ct)
    {
        if (!await _db.Customers.AnyAsync(c => c.Id == r.CustomerId, ct))
            throw new NotFoundException(nameof(Customer), r.CustomerId);

        var given = (r.Answers ?? new())
            .GroupBy(a => a.CustomerAttributeId)
            .ToDictionary(g => g.Key, g => g.Last().Value?.Trim() ?? string.Empty);
        var attributes = await _db.CustomerAttributes.AsNoTracking().Include(a => a.Choices)
            .Where(a => given.Keys.Contains(a.Id) || (a.IsActive && a.IsRequired))
            .ToListAsync(ct);
        var existing = await _db.CustomerAttributeValues.Where(v => v.CustomerId == r.CustomerId).ToListAsync(ct);

        var failures = new List<ValidationFailure>();
        var now = _clock.UtcNow;
        foreach (var a in attributes)
        {
            var key = $"attributes.{a.Code}";
            var stored = existing.FirstOrDefault(v => v.CustomerAttributeId == a.Id);
            if (!given.TryGetValue(a.Id, out var value))
            {
                if (a.IsActive && a.IsRequired && string.IsNullOrEmpty(stored?.Value))
                    failures.Add(new ValidationFailure(key, $"{a.Name} is required."));
                continue;
            }

            if (value.Length == 0)
            {
                if (a.IsActive && a.IsRequired) { failures.Add(new ValidationFailure(key, $"{a.Name} is required.")); continue; }
                if (stored is not null) _db.CustomerAttributeValues.Remove(stored);
                continue;
            }

            if (a.Type == CustomerAttributeType.Dropdown)
            {
                var choice = a.Choices.FirstOrDefault(c => string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase));
                if (choice is null) { failures.Add(new ValidationFailure(key, $"Choose one of the options for {a.Name}.")); continue; }
                value = choice.Value;
            }
            else if (a.Type == CustomerAttributeType.TextField && value.Length > TextFieldMaxLength)
            {
                failures.Add(new ValidationFailure(key, $"{a.Name} must be {TextFieldMaxLength} characters or fewer."));
                continue;
            }

            if (stored is null)
                _db.CustomerAttributeValues.Add(new CustomerAttributeValue { CustomerId = r.CustomerId, CustomerAttributeId = a.Id, Value = value, UpdatedOnUtc = now });
            else if (stored.Value != value)
            {
                stored.Value = value;
                stored.UpdatedOnUtc = now;
            }
        }

        if (failures.Count > 0)
            throw new ValidationException(failures);

        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetCustomerAttributeValuesQuery(r.CustomerId), ct);
    }
}
