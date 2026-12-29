using FluentValidation;
using FluentValidation.Results;
using HKPartsEcommerce.Application.Common.Exceptions;
using HKPartsEcommerce.Application.Common.Extensions;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Domain.Entities;
using HKPartsEcommerce.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ValidationException = HKPartsEcommerce.Application.Common.Exceptions.ValidationException;

namespace HKPartsEcommerce.Application.Features.Orders;

// ---------------------------------------------------------------------------------------------------------
// Order Attributes (PHP parity: Orders → Order Attributes). Extra questions the buyer answers at checkout:
// a dropdown (with choices), a text field or a text area, optionally required, active or inactive.
// ---------------------------------------------------------------------------------------------------------

public class OrderAttributeChoiceDto
{
    public Guid Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public static OrderAttributeChoiceDto From(OrderAttributeChoice c) => new() { Id = c.Id, Value = c.Value, SortOrder = c.SortOrder };
}

public class OrderAttributeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; }
    public int ChoiceCount { get; set; }
    /// <summary>How many orders carry an answer (shown before a delete, which clears them).</summary>
    public int AnswerCount { get; set; }
    public List<OrderAttributeChoiceDto> Choices { get; set; } = new();

    public static OrderAttributeDto From(OrderAttribute a) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Code = a.Code,
        Type = a.Type.ToString(),
        IsRequired = a.IsRequired,
        IsActive = a.IsActive,
        ChoiceCount = a.Choices.Count,
        Choices = a.Choices.OrderBy(c => c.SortOrder).ThenBy(c => c.Value).Select(OrderAttributeChoiceDto.From).ToList(),
    };
}

/// <summary>One answer stored on an order.</summary>
public class OrderAttributeValueDto
{
    public Guid OrderAttributeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Type { get; set; }

    public static OrderAttributeValueDto From(OrderAttributeValue v) => new()
    {
        OrderAttributeId = v.OrderAttributeId,
        Name = v.Name,
        Value = v.Value,
        Type = v.OrderAttribute?.Type.ToString(),
    };
}

/// <summary>An answer sent by the storefront at placement.</summary>
public record OrderAttributeAnswer(Guid OrderAttributeId, string? Value);

// ---- Admin queries ---------------------------------------------------------------------------------------

/// <summary>Every attribute, ordered by name like the PHP listing.</summary>
//public record ListOrderAttributesQuery : IRequest<List<OrderAttributeDto>>;

/// <summary>Returns all order attributes with optional dynamic sorting; defaults to alphabetical order by name.</summary>
public record ListOrderAttributesQuery : IRequest<List<OrderAttributeDto>>;

public class ListOrderAttributesQueryHandler : IRequestHandler<ListOrderAttributesQuery, List<OrderAttributeDto>>
{
    private readonly IApplicationDbContext _db;

    public ListOrderAttributesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<OrderAttributeDto>> Handle(ListOrderAttributesQuery request, CancellationToken ct)
    {
        var rows = await _db.OrderAttributes.AsNoTracking().Include(a => a.Choices).OrderBy(a => a.Name).ToListAsync(ct);
        var counts = await _db.OrderAttributeValues.AsNoTracking()
            .GroupBy(v => v.OrderAttributeId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        return rows.Select(a =>
        {
            var dto = OrderAttributeDto.From(a);
            dto.AnswerCount = counts.GetValueOrDefault(a.Id);
            return dto;
        }).ToList();
    }
}

public record GetOrderAttributeQuery(Guid Id) : IRequest<OrderAttributeDto>;

public class GetOrderAttributeQueryHandler : IRequestHandler<GetOrderAttributeQuery, OrderAttributeDto>
{
    private readonly IApplicationDbContext _db;

    public GetOrderAttributeQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<OrderAttributeDto> Handle(GetOrderAttributeQuery request, CancellationToken ct)
    {
        var a = await _db.OrderAttributes.AsNoTracking().Include(x => x.Choices).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(OrderAttribute), request.Id);
        var dto = OrderAttributeDto.From(a);
        dto.AnswerCount = await _db.OrderAttributeValues.CountAsync(v => v.OrderAttributeId == a.Id, ct);
        return dto;
    }
}

// ---- Admin create / update / delete ----------------------------------------------------------------------

/// <param name="Type">Used on create only; PHP fixed the type once the attribute existed.</param>
public record SaveOrderAttributeCommand(
    Guid? Id,
    string Name,
    string Code,
    OrderAttributeType Type,
    bool IsRequired,
    bool IsActive) : IRequest<OrderAttributeDto>;

public class SaveOrderAttributeCommandValidator : AbstractValidator<SaveOrderAttributeCommand>
{
    public SaveOrderAttributeCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(OrderAttribute.NameMaxLength);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(OrderAttribute.CodeMaxLength)
            .Matches("^[A-Za-z0-9_\\-]+$").WithMessage("Code may only contain letters, digits, '-' and '_'.");
        RuleFor(x => x.Type).IsInEnum();
    }
}

public class SaveOrderAttributeCommandHandler : IRequestHandler<SaveOrderAttributeCommand, OrderAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public SaveOrderAttributeCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<OrderAttributeDto> Handle(SaveOrderAttributeCommand r, CancellationToken ct)
    {
        var code = r.Code.Trim();
        if (await _db.OrderAttributes.AnyAsync(a => a.Code == code && a.Id != r.Id, ct))
            throw new ValidationException(new[] { new ValidationFailure(nameof(r.Code), "Another attribute already uses this code.") });

        OrderAttribute entity;
        if (r.Id is Guid id)
        {
            entity = await _db.OrderAttributes.FirstOrDefaultAsync(a => a.Id == id, ct)
                ?? throw new NotFoundException(nameof(OrderAttribute), id);
        }
        else
        {
            entity = new OrderAttribute { Type = r.Type };
            _db.OrderAttributes.Add(entity);
        }

        entity.Name = r.Name.Trim();
        entity.Code = code;
        entity.IsRequired = r.IsRequired;
        entity.IsActive = r.IsActive;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetOrderAttributeQuery(entity.Id), ct);
    }
}

/// <summary>Deletes the attribute, its choices and every order's answer to it (PHP nulled the order column).</summary>
public record DeleteOrderAttributeCommand(Guid Id) : IRequest;

public class DeleteOrderAttributeCommandHandler : IRequestHandler<DeleteOrderAttributeCommand>
{
    private readonly IApplicationDbContext _db;

    public DeleteOrderAttributeCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(DeleteOrderAttributeCommand r, CancellationToken ct)
    {
        var entity = await _db.OrderAttributes.Include(a => a.Choices).FirstOrDefaultAsync(a => a.Id == r.Id, ct)
            ?? throw new NotFoundException(nameof(OrderAttribute), r.Id);
        await _db.OrderAttributeValues.Where(v => v.OrderAttributeId == r.Id).ExecuteDeleteAsync(ct);
        _db.OrderAttributes.Remove(entity);
        await _db.SaveChangesAsync(ct);
    }
}

// ---- Choices (dropdown attributes) -----------------------------------------------------------------------

public record SaveOrderAttributeChoiceCommand(Guid OrderAttributeId, Guid? Id, string Value) : IRequest<OrderAttributeDto>;

public class SaveOrderAttributeChoiceCommandValidator : AbstractValidator<SaveOrderAttributeChoiceCommand>
{
    public SaveOrderAttributeChoiceCommandValidator()
    {
        RuleFor(x => x.Value).NotEmpty().MaximumLength(OrderAttributeChoice.ValueMaxLength);
    }
}

public class SaveOrderAttributeChoiceCommandHandler : IRequestHandler<SaveOrderAttributeChoiceCommand, OrderAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public SaveOrderAttributeChoiceCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<OrderAttributeDto> Handle(SaveOrderAttributeChoiceCommand r, CancellationToken ct)
    {
        var attribute = await _db.OrderAttributes.Include(a => a.Choices).FirstOrDefaultAsync(a => a.Id == r.OrderAttributeId, ct)
            ?? throw new NotFoundException(nameof(OrderAttribute), r.OrderAttributeId);
        if (attribute.Type != OrderAttributeType.Dropdown)
            throw new ConflictException("Only dropdown attributes have choices.");

        var value = r.Value.Trim();
        if (attribute.Choices.Any(c => c.Id != r.Id && string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase)))
            throw new ValidationException(new[] { new ValidationFailure(nameof(r.Value), "This choice already exists.") });

        if (r.Id is Guid id)
        {
            var choice = attribute.Choices.FirstOrDefault(c => c.Id == id)
                ?? throw new NotFoundException(nameof(OrderAttributeChoice), id);
            choice.Value = value;
        }
        else
        {
            // Next sort = max + 1, like the PHP choiceAddPost.
            _db.OrderAttributeChoices.Add(new OrderAttributeChoice
            {
                OrderAttributeId = attribute.Id,
                Value = value,
                SortOrder = attribute.Choices.Count == 0 ? 1 : attribute.Choices.Max(c => c.SortOrder) + 1,
            });
        }
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetOrderAttributeQuery(attribute.Id), ct);
    }
}

/// <summary>Deletes a choice and renumbers the rest 1..n (PHP choiceDelete). Answers already on orders keep their text.</summary>
public record DeleteOrderAttributeChoiceCommand(Guid OrderAttributeId, Guid Id) : IRequest<OrderAttributeDto>;

public class DeleteOrderAttributeChoiceCommandHandler : IRequestHandler<DeleteOrderAttributeChoiceCommand, OrderAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public DeleteOrderAttributeChoiceCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<OrderAttributeDto> Handle(DeleteOrderAttributeChoiceCommand r, CancellationToken ct)
    {
        var choices = await _db.OrderAttributeChoices.Where(c => c.OrderAttributeId == r.OrderAttributeId)
            .OrderBy(c => c.SortOrder).ToListAsync(ct);
        var target = choices.FirstOrDefault(c => c.Id == r.Id) ?? throw new NotFoundException(nameof(OrderAttributeChoice), r.Id);
        _db.OrderAttributeChoices.Remove(target);
        var sort = 1;
        foreach (var c in choices.Where(c => c.Id != r.Id))
            c.SortOrder = sort++;
        await _db.SaveChangesAsync(ct);
        return await _mediator.Send(new GetOrderAttributeQuery(r.OrderAttributeId), ct);
    }
}

/// <summary>Saves a new choice order (drag and drop in the admin). Ids not listed keep their place after the listed ones.</summary>
public record ReorderOrderAttributeChoicesCommand(Guid OrderAttributeId, List<Guid> ChoiceIds) : IRequest<OrderAttributeDto>;

public class ReorderOrderAttributeChoicesCommandHandler : IRequestHandler<ReorderOrderAttributeChoicesCommand, OrderAttributeDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IMediator _mediator;

    public ReorderOrderAttributeChoicesCommandHandler(IApplicationDbContext db, IMediator mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<OrderAttributeDto> Handle(ReorderOrderAttributeChoicesCommand r, CancellationToken ct)
    {
        var choices = await _db.OrderAttributeChoices.Where(c => c.OrderAttributeId == r.OrderAttributeId)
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
        return await _mediator.Send(new GetOrderAttributeQuery(r.OrderAttributeId), ct);
    }
}

// ---- Storefront ------------------------------------------------------------------------------------------

/// <summary>The active attributes the checkout asks for, with their choices in admin order.</summary>
public record ListCheckoutOrderAttributesQuery : IRequest<List<OrderAttributeDto>>;

public class ListCheckoutOrderAttributesQueryHandler : IRequestHandler<ListCheckoutOrderAttributesQuery, List<OrderAttributeDto>>
{
    private readonly IApplicationDbContext _db;

    public ListCheckoutOrderAttributesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<OrderAttributeDto>> Handle(ListCheckoutOrderAttributesQuery request, CancellationToken ct) =>
        (await _db.OrderAttributes.AsNoTracking().Include(a => a.Choices).Where(a => a.IsActive)
            .OrderBy(a => a.Name).ToListAsync(ct))
        .Select(OrderAttributeDto.From)
        .ToList();
}

/// <summary>Checks the buyer's answers and turns them into rows for the new order.</summary>
public static class OrderAttributeAnswers
{
    public const int TextFieldMaxLength = 255;

    /// <summary>
    /// Validates <paramref name="answers"/> against the active attributes: every required one answered, a dropdown
    /// answer one of its choices, text within length. Unknown or inactive attribute ids are ignored. Throws a 400
    /// <see cref="ValidationException"/> naming each problem; returns the rows to attach to the order.
    /// </summary>
    public static async Task<List<OrderAttributeValue>> BuildAsync(
        IApplicationDbContext db, IReadOnlyList<OrderAttributeAnswer>? answers, CancellationToken ct)
    {
        var attributes = await db.OrderAttributes.AsNoTracking().Include(a => a.Choices).Where(a => a.IsActive)
            .OrderBy(a => a.Name).ToListAsync(ct);
        if (attributes.Count == 0)
            return new();

        var given = (answers ?? Array.Empty<OrderAttributeAnswer>())
            .GroupBy(a => a.OrderAttributeId)
            .ToDictionary(g => g.Key, g => g.Last().Value?.Trim() ?? string.Empty);

        var failures = new List<ValidationFailure>();
        var rows = new List<OrderAttributeValue>();
        foreach (var a in attributes)
        {
            var value = given.GetValueOrDefault(a.Id, string.Empty);
            var key = $"orderAttributes.{a.Code}";
            if (value.Length == 0)
            {
                if (a.IsRequired)
                    failures.Add(new ValidationFailure(key, $"{a.Name} is required."));
                continue;
            }

            switch (a.Type)
            {
                case OrderAttributeType.Dropdown:
                    var choice = a.Choices.FirstOrDefault(c => string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase));
                    if (choice is null) { failures.Add(new ValidationFailure(key, $"Choose one of the options for {a.Name}.")); continue; }
                    value = choice.Value;
                    break;
                case OrderAttributeType.TextField when value.Length > TextFieldMaxLength:
                    failures.Add(new ValidationFailure(key, $"{a.Name} must be {TextFieldMaxLength} characters or fewer."));
                    continue;
                case OrderAttributeType.TextArea when value.Length > OrderAttributeValue.ValueMaxLength:
                    failures.Add(new ValidationFailure(key, $"{a.Name} must be {OrderAttributeValue.ValueMaxLength} characters or fewer."));
                    continue;
            }

            rows.Add(new OrderAttributeValue { OrderAttributeId = a.Id, Name = a.Name, Value = value });
        }

        if (failures.Count > 0)
            throw new ValidationException(failures);
        return rows;
    }

    /// <summary>
    /// Email variables: <c>{{orderAttributes}}</c> (one "Name: value" line per answer, HTML-encoded) and
    /// <c>{{orderAttribute_&lt;code&gt;}}</c> for each answer (PHP <c>[order_custom_varchar_N]</c>); a code's
    /// characters other than letters, digits and _ become _ so the placeholder matches the template syntax.
    /// </summary>
    public static async Task AddEmailVariablesAsync(
        IApplicationDbContext db, Guid orderId, IDictionary<string, string> vars, CancellationToken ct)
    {
        var values = await db.OrderAttributeValues.AsNoTracking()
            .Where(v => v.OrderId == orderId)
            .Select(v => new { v.Name, v.Value, Code = v.OrderAttribute!.Code })
            .OrderBy(v => v.Name)
            .ToListAsync(ct);
        vars["orderAttributes"] = string.Join("<br>", values.Select(v =>
            $"{System.Net.WebUtility.HtmlEncode(v.Name)}: {System.Net.WebUtility.HtmlEncode(v.Value)}"));
        foreach (var v in values)
            vars[EmailKey(v.Code)] = System.Net.WebUtility.HtmlEncode(v.Value);
    }

    /// <summary>The placeholder name for one attribute: anything but letters, digits and _ becomes _ (the template syntax is <c>{{\w+}}</c>).</summary>
    public static string EmailKey(string code) =>
        "orderAttribute_" + System.Text.RegularExpressions.Regex.Replace(code, "[^A-Za-z0-9_]", "_");
}
