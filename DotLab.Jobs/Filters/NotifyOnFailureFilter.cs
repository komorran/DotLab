using System.Text;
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

                var sb = new StringBuilder();
                sb.AppendLine("❌ Job failed");
                if (!string.IsNullOrEmpty(releaseName))
                {
                    sb.AppendLine($"• Release: {releaseName}");
                }

                if (releaseId.HasValue)
                {
                    sb.AppendLine($"• ReleaseId: {releaseId}");
                }

                sb.AppendLine($"• JobId: {jobId}");
                sb.AppendLine($"• Job: {GetJobName(job)}");
                sb.AppendLine($"• Exception: `{failed.Exception.GetType().Name}: {failed.Exception.Message}`");

                SendPost(sp, channelId!, rootId, sb.ToString());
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