using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Common.Interfaces;
using HKPartsEcommerce.Application.Features.StockNotifications;

namespace HKPartsEcommerce.Infrastructure.BackgroundTasks.Workers;

/// <summary>Emails customers who pressed "Notify Me" once the item is back in stock. Every 5 minutes, as on the PHP site.</summary>
public class BackInStockWorker : IScheduledTask
{
    public string Name => "BackInStockWorker";
    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(5);
    public string? IntervalSettingKey => "tasks.back-in-stock.interval-minutes";
    public string? CronSettingKey => null;

    public async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var urls = services.GetRequiredService<IStorefrontUrlBuilder>();
        // A background job has no request to take the site address from, so a server still carrying the dev
        // Storefront:PublicBaseUrl would email customers a link to localhost.
        var linksArePublic = services.GetRequiredService<IHostEnvironment>().IsDevelopment()
            || !new Uri(urls.ProductUrl("x")).IsLoopback;

        var (sent, heldBack) = await BackInStockEmails.RunAsync(
            services.GetRequiredService<IApplicationDbContext>(),
            services.GetRequiredService<IEmailTemplateSender>(),
            urls,
            services.GetRequiredService<IDateTimeProvider>().UtcNow,
            linksArePublic,
            cancellationToken);

        // Thrown so the run shows as failed, with the reason, in the background task log.
        if (heldBack)
            throw new InvalidOperationException(
                "Back-in-stock emails are waiting: set Storefront:PublicBaseUrl in appsettings.json to the public site address (it points at localhost).");

        if (sent > 0)
            services.GetRequiredService<ILoggerFactory>().CreateLogger(Name)
                .LogInformation("{Task} queued {Sent} back-in-stock email(s).", Name, sent);
    }
}
