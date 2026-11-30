using System.Globalization;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.Orders;

/// <summary>
/// Order Settings (PHP parity: Settings → Orders, <c>order_number_prefix</c>, <c>order_number_length</c>,
/// <c>order_new_notification</c>, <c>order_customer_dashboard_display</c>). Stored as <c>Orders.*</c> platform
/// settings, so each save is cached, flushed and written to the settings change history.
/// </summary>
public class OrderSettingsDto
{
    /// <summary>Put in front of every new order number, e.g. "HK" gives HK00001001. Empty = digits only.</summary>
    public string OrderNumberPrefix { get; set; } = string.Empty;

    /// <summary>The running number is zero-padded to this many digits (PHP <c>sprintf("%0{length}d", id)</c>).</summary>
    public int OrderNumberLength { get; set; } = OrderSettingsStore.DefaultOrderNumberLength;

    /// <summary>Who also gets the new-order email (comma separated), on top of the store's notification address.</summary>
    public string? NewOrderNotificationEmails { get; set; }

    /// <summary>
    /// PHP "Number of Orders to Display on Customer Dashboard": the old site showed the orders placed in the
    /// last this-many days. 0 = every order.
    /// </summary>
    public int CustomerDashboardDays { get; set; } = OrderSettingsStore.DefaultCustomerDashboardDays;

    /// <summary>The running number the next order gets (read from the database sequence).</summary>
    public long NextOrderNumber { get; set; }

    /// <summary>What the next order number will look like with these settings.</summary>
    public string SampleOrderNumber { get; set; } = string.Empty;
}

/// <summary>Reads and writes <see cref="OrderSettingsDto"/>, and hands out order numbers.</summary>
public static class OrderSettingsStore
{
    public const string PrefixKey = "Orders.OrderNumberPrefix";
    public const string LengthKey = "Orders.OrderNumberLength";
    public const string NotificationKey = "Orders.NewOrderNotification";
    public const string DashboardDaysKey = "Orders.CustomerDashboardDays";

    public const int DefaultOrderNumberLength = 8;
    public const int DefaultCustomerDashboardDays = 30;
    public const int PrefixMaxLength = 25;
    public const int MaxOrderNumberLength = 15;

    /// <summary>The SQL Server sequence the running number comes from (declared in AppDbContext).</summary>
    public const string SequenceName = "OrderNumberSequence";
    public const long SequenceStart = 1001;

    public static async Task<OrderSettingsDto> LoadAsync(ISettingsService? settings, CancellationToken ct)
    {
        var dto = new OrderSettingsDto();
        if (settings is null)
            return dto;

        if (await settings.GetValueAsync(PrefixKey, ct) is string prefix) dto.OrderNumberPrefix = prefix.Trim();
        if (Int(await settings.GetValueAsync(LengthKey, ct)) is int length && length is >= 1 and <= MaxOrderNumberLength)
            dto.OrderNumberLength = length;
        if (await settings.GetValueAsync(NotificationKey, ct) is { Length: > 0 } emails) dto.NewOrderNotificationEmails = emails;
        if (Int(await settings.GetValueAsync(DashboardDaysKey, ct)) is int days && days >= 0) dto.CustomerDashboardDays = days;
        return dto;
    }

    public static async Task SaveAsync(ISettingsService settings, OrderSettingsDto s, CancellationToken ct)
    {
        await settings.SetAsync(PrefixKey, s.OrderNumberPrefix.Trim(), ct);
        await settings.SetAsync(LengthKey, s.OrderNumberLength.ToString(CultureInfo.InvariantCulture), ct);
        await settings.SetAsync(NotificationKey, s.NewOrderNotificationEmails?.Trim() ?? string.Empty, ct);
        await settings.SetAsync(DashboardDaysKey, s.CustomerDashboardDays.ToString(CultureInfo.InvariantCulture), ct);
    }

    public static string Format(OrderSettingsDto s, long number) =>
        s.OrderNumberPrefix + number.ToString("D" + s.OrderNumberLength, CultureInfo.InvariantCulture);

    /// <summary>The extra new-order recipients from <see cref="OrderSettingsDto.NewOrderNotificationEmails"/>.</summary>
    public static IEnumerable<string> NotificationRecipients(OrderSettingsDto s) =>
        string.IsNullOrWhiteSpace(s.NewOrderNotificationEmails)
            ? Array.Empty<string>()
            : s.NewOrderNotificationEmails.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// The next order number: prefix + the sequence's next value, zero-padded. A number some older order already
    /// holds (e.g. after the next number was set back) is skipped, so order numbers stay unique.
    /// </summary>
    public static async Task<string> NextOrderNumberAsync(IApplicationDbContext db, ISettingsService? settings, CancellationToken ct)
    {
        var s = await LoadAsync(settings, ct);
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var value = (await db.Database
                .SqlQueryRaw<long>($"SELECT NEXT VALUE FOR [dbo].[{SequenceName}] AS [Value]")
                .ToListAsync(ct)).Single();
            var number = Format(s, value);
            if (!await db.Orders.IgnoreQueryFilters().AnyAsync(o => o.OrderNumber == number, ct))
                return number;
        }
        throw new InvalidOperationException("Could not find a free order number. Check the next order number in Order Settings.");
    }

    /// <summary>The value the sequence hands out next, without using it up.</summary>
    public static async Task<long> PeekNextAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var rows = await db.Database.SqlQueryRaw<long>(
                "SELECT CAST(CASE WHEN last_used_value IS NULL THEN start_value ELSE CAST(current_value AS bigint) + 1 END AS bigint) AS [Value] " +
                $"FROM sys.sequences WHERE name = '{SequenceName}'")
            .ToListAsync(ct);
        return rows.Count > 0 ? rows[0] : SequenceStart;
    }

    public static Task RestartAsync(IApplicationDbContext db, long next, CancellationToken ct) =>
        // A long formatted invariantly: no user text reaches the DDL (ALTER SEQUENCE takes no parameters).
        db.Database.ExecuteSqlRawAsync(
            $"ALTER SEQUENCE [dbo].[{SequenceName}] RESTART WITH {next.ToString(CultureInfo.InvariantCulture)}", ct);

    internal static bool IsEmailList(string value) =>
        value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .All(e => e.IndexOf('@') > 0 && e.IndexOf('@') < e.Length - 1 && !e.Contains(' '));

    private static int? Int(string? raw) => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;
}

public record GetOrderSettingsQuery : IRequest<OrderSettingsDto>;

public class GetOrderSettingsQueryHandler : IRequestHandler<GetOrderSettingsQuery, OrderSettingsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;

    public GetOrderSettingsQueryHandler(IApplicationDbContext db, ISettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<OrderSettingsDto> Handle(GetOrderSettingsQuery request, CancellationToken ct)
    {
        var dto = await OrderSettingsStore.LoadAsync(_settings, ct);
        dto.NextOrderNumber = await OrderSettingsStore.PeekNextAsync(_db, ct);
        dto.SampleOrderNumber = OrderSettingsStore.Format(dto, dto.NextOrderNumber);
        return dto;
    }
}

/// <param name="NextOrderNumber">Null = leave the running number as it is.</param>
public record UpdateOrderSettingsCommand(
    string? OrderNumberPrefix,
    int OrderNumberLength,
    string? NewOrderNotificationEmails,
    int CustomerDashboardDays,
    long? NextOrderNumber = null) : IRequest<OrderSettingsDto>;

public class UpdateOrderSettingsCommandValidator : AbstractValidator<UpdateOrderSettingsCommand>
{
    public UpdateOrderSettingsCommandValidator()
    {
        RuleFor(x => x.OrderNumberPrefix).MaximumLength(OrderSettingsStore.PrefixMaxLength)
            .Matches("^[A-Za-z0-9_\\-]*$").WithMessage("The prefix may only contain letters, digits, '-' and '_'.");
        RuleFor(x => x.OrderNumberLength).InclusiveBetween(1, OrderSettingsStore.MaxOrderNumberLength)
            .WithMessage($"Order number length must be between 1 and {OrderSettingsStore.MaxOrderNumberLength}.");
        RuleFor(x => x.NewOrderNotificationEmails).MaximumLength(500)
            .Must(v => OrderSettingsStore.IsEmailList(v!)).When(x => !string.IsNullOrWhiteSpace(x.NewOrderNotificationEmails))
            .WithMessage("Enter one or more email addresses separated by commas.");
        RuleFor(x => x.CustomerDashboardDays).InclusiveBetween(0, 3650)
            .WithMessage("Days must be between 0 (every order) and 3650.");
        RuleFor(x => x.NextOrderNumber).InclusiveBetween(1, 999_999_999_999L).When(x => x.NextOrderNumber.HasValue);
    }
}

public class UpdateOrderSettingsCommandHandler : IRequestHandler<UpdateOrderSettingsCommand, OrderSettingsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISettingsService _settings;
    private readonly IMediator _mediator;

    public UpdateOrderSettingsCommandHandler(IApplicationDbContext db, ISettingsService settings, IMediator mediator)
    {
        _db = db;
        _settings = settings;
        _mediator = mediator;
    }

    public async Task<OrderSettingsDto> Handle(UpdateOrderSettingsCommand r, CancellationToken ct)
    {
        await OrderSettingsStore.SaveAsync(_settings, new OrderSettingsDto
        {
            OrderNumberPrefix = r.OrderNumberPrefix?.Trim() ?? string.Empty,
            OrderNumberLength = r.OrderNumberLength,
            NewOrderNotificationEmails = string.IsNullOrWhiteSpace(r.NewOrderNotificationEmails) ? null : r.NewOrderNotificationEmails.Trim(),
            CustomerDashboardDays = r.CustomerDashboardDays,
        }, ct);

        if (r.NextOrderNumber is long next && next != await OrderSettingsStore.PeekNextAsync(_db, ct))
            await OrderSettingsStore.RestartAsync(_db, next, ct);

        return await _mediator.Send(new GetOrderSettingsQuery(), ct);
    }
}

/// <summary>What the buyer's account needs from Order Settings: the recent-orders window.</summary>
public record CustomerOrderSettingsDto(int DashboardDays);

public record GetCustomerOrderSettingsQuery : IRequest<CustomerOrderSettingsDto>;

public class GetCustomerOrderSettingsQueryHandler : IRequestHandler<GetCustomerOrderSettingsQuery, CustomerOrderSettingsDto>
{
    private readonly ISettingsService _settings;

    public GetCustomerOrderSettingsQueryHandler(ISettingsService settings) => _settings = settings;

    public async Task<CustomerOrderSettingsDto> Handle(GetCustomerOrderSettingsQuery request, CancellationToken ct) =>
        new((await OrderSettingsStore.LoadAsync(_settings, ct)).CustomerDashboardDays);
}
