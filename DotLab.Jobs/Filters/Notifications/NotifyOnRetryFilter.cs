using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters.Notifications;

public sealed class NotifyOnRetryFilter(IServiceScopeFactory scopeFactory)
    : JobNotificationsFilterBase(scopeFactory), IApplyStateFilter
{
    public void OnStateApplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
        if (context.NewState is not ScheduledState scheduled)
        {
            return;
        }

        var jobId = context.BackgroundJob.Id;
        var attemptStr = context.Connection.GetJobParameter(jobId, "RetryCount");
        var maxStr = context.Connection.GetJobParameter(jobId, "RetryAttempts");
        int.TryParse(attemptStr, out var attempt);
        int.TryParse(maxStr, out var maxAttempts);

        if (maxAttempts <= 0)
        {
            maxAttempts = ResolveMaxAttempts(context.BackgroundJob.Job);
        }

        if (attempt <= 0)
        {
            return;
        }

        WithScope((sp, logger) =>
        {
            try
            {
                var job = context.BackgroundJob.Job;

                var args = job?.Args ?? [];
                var releaseId = ExtractReleaseId(args);

                var releaseInfo = TryResolveTarget(sp, releaseId);
                if (releaseInfo is null)
                {
                    logger.LogWarning("No channel to post retry notification for job {JobId}.", jobId);
                    return;
                }

                var message = new JobNotificationMessage
                {
                    Title = ":large_yellow_circle: **Job retry scheduled**",
                    ReleaseName = releaseInfo.ReleaseName,
                    ReleaseId = releaseId,
                    JobId = jobId,
                    JobName = GetJobName(job),
                    Attempt = attempt,
                    MaxAttempts = maxAttempts,
                    NextRunAt = scheduled.EnqueueAt,
                    Reason = scheduled.Reason
                };

                var text = PrepareMattermostMessage(message);
                SendPost(
                    sp,
                    releaseInfo.NotificationChannelId!,
                    releaseInfo.NotificationRootId,
                    text
                );
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send retry notification.");
            }
        });
    }

    public void OnStateUnapplied(ApplyStateContext context, IWriteOnlyTransaction transaction)
    {
    }

    private static int ResolveMaxAttempts(Job job)
    {
        var methodAttr = job.Method?
            .GetCustomAttributes(true)
            .OfType<AutomaticRetryAttribute>()
            .FirstOrDefault();

        if (methodAttr is not null)
        {
            return methodAttr.Attempts;
        }

        var typeAttr = job.Type?
            .GetCustomAttributes(true)
            .OfType<AutomaticRetryAttribute>()
            .FirstOrDefault();

        if (typeAttr is not null)
        {
            return typeAttr.Attempts;
        }

        var globalAttr = GlobalJobFilters.Filters
            .Select(f => f.Instance)
            .OfType<AutomaticRetryAttribute>()
            .OrderByDescending(a => a.Order)
            .FirstOrDefault();

        if (globalAttr is not null)
        {
            return globalAttr.Attempts;
        }

        return 10;
    }
}