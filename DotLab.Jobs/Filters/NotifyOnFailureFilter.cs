using Hangfire.States;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters;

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

                if (!TryResolveTarget(sp, releaseId, out var channelId, out var rootId, out var releaseName))
                {
                    logger.LogWarning("No channel to post failure notification for job {JobId}.", jobId);
                    return;
                }

                var message = new JobNotificationMessage
                {
                    Title = "❌ **Job failed**",
                    ReleaseName = releaseName,
                    ReleaseId = releaseId,
                    JobId = jobId,
                    JobName = GetJobName(job),
                    ExceptionSummary = $"{failed.Exception.GetType().Name}: {failed.Exception.Message}"
                };

                var text = Render(message, useBoldLabels: false);
                SendPost(sp, channelId!, rootId, text);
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