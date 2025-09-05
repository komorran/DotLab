using DotLab.Database;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters.Notifications;

public abstract class JobNotificationsFilterBase(IServiceScopeFactory scopeFactory) : JobFilterAttribute
{
    protected void WithScope(Action<IServiceProvider, ILogger> action)
    {
        using var scope = scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());
        action(sp, logger);
    }

    protected static JobReleaseInfo? TryResolveTarget(IServiceProvider sp, Guid? releaseId)
    {
        JobReleaseInfo? releaseInfo = null;
        
        if (releaseId.HasValue)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var release = db.Releases
                .Include(x => x.Version)
                .ThenInclude(x => x.Project)
                .SingleOrDefault(x => x.Id == releaseId.Value);

            if (release is not null)
            {
                releaseInfo = new JobReleaseInfo
                {
                    ReleaseId = release.Id,
                    ReleaseName = release.Version.Project.Name,
                    NotificationChannelId = release.Version.Project.NotificationsChannelId,
                    NotificationRootId = release.ReleaseThreadId
                };
            }
        }

        return releaseInfo;
    }

    protected static void SendPost(IServiceProvider sp, string channelId, string? rootId, string message)
    {
        var posts = sp.GetRequiredService<MattermostPostsClient>();
        var post = new PostCreateRequest
        {
            ChannelId = channelId,
            RootId = rootId,
            Message = message
        };
        posts.CreatePostAsync(post).GetAwaiter().GetResult();
    }

    protected static string PrepareMattermostMessage(JobNotificationMessage msg)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(msg.Title);
        if (!string.IsNullOrEmpty(msg.ReleaseName))
        {
            sb.AppendLine(FormatLine("Release", msg.ReleaseName!));
        }
        if (msg.ReleaseId.HasValue)
        {
            sb.AppendLine(FormatLine("ReleaseId", msg.ReleaseId.ToString()!));
        }
        if (!string.IsNullOrWhiteSpace(msg.JobId))
        {
            sb.AppendLine(FormatLine("JobId", msg.JobId!));
        }
        if (!string.IsNullOrWhiteSpace(msg.JobName))
        {
            sb.AppendLine(FormatLine("Job", msg.JobName!));
        }
        if (!string.IsNullOrWhiteSpace(msg.ExceptionSummary))
        {
            sb.AppendLine(FormatLine("Exception", msg.ExceptionSummary!));
        }
        if (msg.Attempt.HasValue)
        {
            if (msg is { Attempt: > 0, MaxAttempts: > 0 })
            {
                sb.AppendLine(FormatLine("Attempt", $"{msg.Attempt}/{msg.MaxAttempts}"));
                var remaining = Math.Max(0, (msg.MaxAttempts ?? 0) - (msg.Attempt ?? 0));
                sb.AppendLine(FormatLine("Remaining", remaining.ToString()));
            }
            else if (msg.Attempt > 0)
            {
                sb.AppendLine(FormatLine("Attempt", msg.Attempt.ToString()!));
            }
        }
        if (msg.NextRunAt is { } dt && dt != default)
        {
            sb.AppendLine(FormatLine("Next run at", dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss zzz")));
        }
        if (!string.IsNullOrWhiteSpace(msg.Reason))
        {
            sb.AppendLine(FormatLine("Reason", msg.Reason!));
        }
        return sb.ToString();
    }

    private static string FormatLine(string label, string value)
    {
        var labelText = $"**{label}:**";
        var valueText = $"`{value}`";
        return $"• {labelText} {valueText}";
    }

    protected static Guid? ExtractReleaseId(IReadOnlyList<object> args)
    {
        foreach (var arg in args)
        {
            if (arg is Guid g)
            {
                return g;
            }

            if (arg is string s && Guid.TryParse(s, out var parsed))
            {
                return parsed;
            }
        }

        return null;
    }

    protected static string GetJobName(Job? job)
    {
        if (job is null)
        {
            return string.Empty;
        }

        var type = job.Type?.Name ?? string.Empty;
        var method = job.Method?.Name ?? string.Empty;
        return $"{type}.{method}";
    }
}