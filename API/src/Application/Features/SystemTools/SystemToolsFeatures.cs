using System.Reflection;
using System.Runtime.InteropServices;
using MediatR;
using Microsoft.EntityFrameworkCore;
using HKPartsEcommerce.Application.Common.Interfaces;

namespace HKPartsEcommerce.Application.Features.SystemTools;

// ---------------------------------------------------------------------------------------------------------
// Tools → System Information and Tools → Manage Cache (PHP parity: /echo/system and /echo/ecommcache).
// ---------------------------------------------------------------------------------------------------------

public class SystemInfoItemDto
{
    public string Group { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }
}

public class SystemInfoDto
{
    public List<SystemInfoItemDto> Items { get; set; } = new();
}

/// <summary>
/// Versions and environment facts, like the PHP page (PHP/Laravel/package versions, client IP, sitemap date),
/// mapped to this stack: .NET runtime, application and EF Core versions, database server, OS, environment,
/// server time, the caller's IP, applied/pending migrations and the sitemap's last build time.
/// </summary>
public record GetSystemInfoQuery(string? ClientIp, string EnvironmentName) : IRequest<SystemInfoDto>;

public class GetSystemInfoQueryHandler : IRequestHandler<GetSystemInfoQuery, SystemInfoDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;
    private readonly ISeoService _seo;

    public GetSystemInfoQueryHandler(IApplicationDbContext db, IDateTimeProvider clock, ISeoService seo)
    {
        _db = db;
        _clock = clock;
        _seo = seo;
    }

    public async Task<SystemInfoDto> Handle(GetSystemInfoQuery r, CancellationToken ct)
    {
        var items = new List<SystemInfoItemDto>();
        void Add(string group, string name, string? value) => items.Add(new SystemInfoItemDto { Group = group, Name = name, Value = value });

        var app = Assembly.GetEntryAssembly();
        Add("Application", "Application", app?.GetName().Name);
        Add("Application", "Version", app?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? app?.GetName().Version?.ToString());
        Add("Application", "Build date (UTC)", app is null || string.IsNullOrEmpty(app.Location) ? null : File.GetLastWriteTimeUtc(app.Location).ToString("yyyy-MM-dd HH:mm"));
        Add("Application", "Environment", r.EnvironmentName);

        Add("Platform", ".NET runtime", RuntimeInformation.FrameworkDescription);
        Add("Platform", "EF Core", typeof(DbContext).Assembly.GetName().Version?.ToString());
        Add("Platform", "MediatR", typeof(IMediator).Assembly.GetName().Version?.ToString());
        Add("Platform", "Operating system", RuntimeInformation.OSDescription);
        Add("Platform", "Server name", Environment.MachineName);
        Add("Platform", "Processors", Environment.ProcessorCount.ToString());
        Add("Platform", "Server time (UTC)", _clock.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        Add("Platform", "Process uptime", FormatUptime());

        if (_db is DbContext ctx)
        {
            Add("Database", "Provider", ctx.Database.ProviderName);
            try
            {
                var conn = ctx.Database.GetDbConnection();
                Add("Database", "Server", conn.DataSource);
                Add("Database", "Database", conn.Database);
                Add("Database", "Server version", await ScalarAsync(ctx, "SELECT CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) + ' ' + CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS [Value]", ct));
                var applied = (await ctx.Database.GetAppliedMigrationsAsync(ct)).ToList();
                var pending = (await ctx.Database.GetPendingMigrationsAsync(ct)).ToList();
                Add("Database", "Latest migration", applied.LastOrDefault());
                Add("Database", "Pending migrations", pending.Count == 0 ? "None" : string.Join(", ", pending));
            }
            catch (Exception ex)
            {
                Add("Database", "Status", "Unavailable: " + ex.Message);
            }
        }

        Add("Request", "Your IP address", r.ClientIp);
        var sitemap = _seo.GetSitemapStatus();
        Add("SEO", "Sitemap last generated (UTC)", sitemap.GeneratedOnUtc is DateTime g
            ? $"{g:yyyy-MM-dd HH:mm} ({sitemap.EntryCount} URLs)"
            : "Not built since the last restart (built on the first request to /sitemap.xml)");

        return new SystemInfoDto { Items = items };
    }

    private static async Task<string?> ScalarAsync(DbContext ctx, string sql, CancellationToken ct)
        => await ctx.Database.SqlQueryRaw<string>(sql).FirstOrDefaultAsync(ct);

    private static string FormatUptime()
    {
        var up = DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime;
        return up.TotalDays >= 1 ? $"{(int)up.TotalDays}d {up.Hours}h {up.Minutes}m" : $"{up.Hours}h {up.Minutes}m";
    }
}

// ---- Manage Cache ----------------------------------------------------------------------------------------

public record ListCacheGroupsQuery : IRequest<IReadOnlyList<CacheGroupInfo>>;

public class ListCacheGroupsQueryHandler : IRequestHandler<ListCacheGroupsQuery, IReadOnlyList<CacheGroupInfo>>
{
    private readonly ICacheManager _cache;
    public ListCacheGroupsQueryHandler(ICacheManager cache) => _cache = cache;

    public Task<IReadOnlyList<CacheGroupInfo>> Handle(ListCacheGroupsQuery request, CancellationToken ct) => Task.FromResult(_cache.List());
}

/// <summary>Clears one group (by key) or, with <c>GroupKey</c> null, all of them. Returns entries removed.</summary>
public record ClearCacheCommand(string? GroupKey) : IRequest<int>;

public class ClearCacheCommandHandler : IRequestHandler<ClearCacheCommand, int>
{
    private readonly ICacheManager _cache;
    public ClearCacheCommandHandler(ICacheManager cache) => _cache = cache;

    public Task<int> Handle(ClearCacheCommand r, CancellationToken ct)
        => Task.FromResult(string.IsNullOrWhiteSpace(r.GroupKey) ? _cache.ClearAll() : _cache.Clear(r.GroupKey));
}
