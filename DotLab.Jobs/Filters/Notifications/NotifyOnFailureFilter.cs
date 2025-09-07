using Hangfire.States;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters.Notifications;

public sealed class NotifyOnFailureFilter(IServiceScopeFactory scopeFactory)
    : JobNotificationsFilterBase(scopeFactory), IApplyStateFilter
{
    public void OnStateApplied(ApplyStateContext context, Hangfire.Storage.IWriteOnlyTransaction transaction)
    {
        if (context.NewState is not FailedState failed)
        {
            return;
        }

        WithScope((sp, logger) =>
        {
            try
            {
                var job = context.BackgroundJob.Job;
                var jobId = context.BackgroundJob?.Id;
                var args = job?.Args ?? [];
                var releaseId = ExtractReleaseId(args);

                var releaseInfo = TryResolveTarget(sp, releaseId);
                if (releaseInfo is null)
                {
                    logger.LogWarning("No channel to post failure notification for job {JobId}.", jobId);
                    return;
                }

                var message = new JobNotificationMessage
                {
                    Title = ":red_circle: **Job failed**",
                    ReleaseName = releaseInfo.ReleaseName,
                    ReleaseId = releaseId,
                    JobId = jobId,
                    JobName = GetJobName(job),
                    ExceptionSummary = $"{failed.Exception.GetType().Name}: {failed.Exception.Message}"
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
                logger.LogError(ex, "Failed to send failure notification.");
            }
        });
    }

    public void OnStateUnapplied(ApplyStateContext context, Hangfire.Storage.IWriteOnlyTransaction transaction)
    {
    }
}