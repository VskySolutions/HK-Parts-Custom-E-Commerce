using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using HKPartsEcommerce.Application.Features.FollowupEmails;

namespace HKPartsEcommerce.Infrastructure.BackgroundTasks.Workers;

/// <summary>
/// Followup Emails (PHP <c>edreamz:FollowUpEmail</c>, scheduled every five minutes): sends the abandoned-cart,
/// after-order and review-request emails of every active rule. Replaces the single fixed AbandonedCartWorker: the
/// abandoned-cart email is now a Followup Emails rule.
/// </summary>
public class FollowupEmailWorker : IScheduledTask
{
    public string Name => "FollowupEmailWorker";
    public TimeSpan DefaultInterval => TimeSpan.FromMinutes(5);
    public string? IntervalSettingKey => "tasks.followup-email.interval-minutes";
    public string? CronSettingKey => null;

    public async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var mediator = services.GetRequiredService<IMediator>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(Name);
        var result = await mediator.Send(new RunFollowupEmailsCommand(), cancellationToken);
        logger.LogInformation("{Task} ran; {Rules} active rule(s), {Sent} email(s) sent.", Name, result.Rules, result.Sent);
    }
}
