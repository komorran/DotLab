using System.Text;
using Hangfire.Common;
using Hangfire;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters;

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

                if (!TryResolveTarget(sp, releaseId, out var channelId, out var rootId, out var releaseName))
                {
                    logger.LogWarning("No channel to post retry notification for job {JobId}.", jobId);
                    return;
                }

                var sb = new StringBuilder();
                sb.AppendLine("⚠️ **Job retry scheduled**");
                if (!string.IsNullOrEmpty(releaseName))
                {
                    sb.AppendLine($"• **Release:** `{releaseName}`");
                }

                if (releaseId.HasValue)
                {
                    sb.AppendLine($"• **ReleaseId:** `{releaseId}`");
                }

                sb.AppendLine($"• **JobId:** `{jobId}`");
                sb.AppendLine($"• **Job:** `{GetJobName(job)}`");
                if (attempt > 0 && maxAttempts > 0)
                {
                    sb.AppendLine($"• **Attempt:** `{attempt}/{maxAttempts}`");
                    var remaining = Math.Max(0, maxAttempts - attempt);
                    sb.AppendLine($"• **Remaining:** `{remaining}`");
                }
                else if (attempt > 0)
                {
                    sb.AppendLine($"• **Attempt:** `{attempt}`");
                }

                if (scheduled.EnqueueAt != default)
                {
                    sb.AppendLine($"• **Next run at:** `{scheduled.EnqueueAt:yyyy-MM-dd HH:mm:ss zzz}`");
                }

                if (!string.IsNullOrWhiteSpace(scheduled.Reason))
                {
                    sb.AppendLine($"• **Reason:** `{scheduled.Reason}`");
                }

                SendPost(sp, channelId!, rootId, sb.ToString());
            }
            catch (Exception ex)
            {
                var logger2 = sp.GetRequiredService<ILoggerFactory>().CreateLogger<NotifyOnRetryFilter>();
                logger2.LogError(ex, "Failed to send retry notification.");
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