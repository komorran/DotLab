using DotLab.Database;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Filters;

public abstract class JobNotificationsFilterBase(IServiceScopeFactory scopeFactory) : JobFilterAttribute
{
    protected void WithScope(Action<IServiceProvider, ILogger> action)
    {
        using var scope = scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());
        action(sp, logger);
    }

    protected bool TryResolveTarget(IServiceProvider sp, Guid? releaseId, out string? channelId, out string? rootId,
        out string? releaseName)
    {
        channelId = null;
        rootId = null;
        releaseName = null;

        if (releaseId.HasValue)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var release = db.Releases
                .Include(x => x.Version)
                .ThenInclude(x => x.Project)
                .SingleOrDefault(x => x.Id == releaseId.Value);

            if (release is not null)
            {
                channelId = release.Version.Project.NotificationsChannelId;
                rootId = release.ReleaseThreadId;
                releaseName = release.Version.Name;
            }
        }

        return !string.IsNullOrWhiteSpace(channelId);
    }

    protected void SendPost(IServiceProvider sp, string channelId, string? rootId, string message)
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

    protected string Render(JobNotificationMessage msg, bool useBoldLabels = false)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(msg.Title);
        if (!string.IsNullOrEmpty(msg.ReleaseName))
        {
            sb.AppendLine(FormatLine("Release", msg.ReleaseName!, useBoldLabels, wrapValueInBackticks: true));
        }
        if (msg.ReleaseId.HasValue)
        {
            sb.AppendLine(FormatLine("ReleaseId", msg.ReleaseId.ToString()!, useBoldLabels, wrapValueInBackticks: true));
        }
        if (!string.IsNullOrWhiteSpace(msg.JobId))
        {
            sb.AppendLine(FormatLine("JobId", msg.JobId!, useBoldLabels, wrapValueInBackticks: true));
        }
        if (!string.IsNullOrWhiteSpace(msg.JobName))
        {
            sb.AppendLine(FormatLine("Job", msg.JobName!, useBoldLabels, wrapValueInBackticks: true));
        }
        if (!string.IsNullOrWhiteSpace(msg.ExceptionSummary))
        {
            sb.AppendLine(FormatLine("Exception", msg.ExceptionSummary!, useBoldLabels, wrapValueInBackticks: true));
        }
        if (msg.Attempt.HasValue)
        {
            if (msg.Attempt.HasValue && msg.MaxAttempts.HasValue && msg.Attempt > 0 && msg.MaxAttempts > 0)
            {
                sb.AppendLine(FormatLine("Attempt", $"{msg.Attempt}/{msg.MaxAttempts}", useBoldLabels, wrapValueInBackticks: true));
                var remaining = Math.Max(0, (msg.MaxAttempts ?? 0) - (msg.Attempt ?? 0));
                sb.AppendLine(FormatLine("Remaining", remaining.ToString(), useBoldLabels, wrapValueInBackticks: true));
            }
            else if (msg.Attempt > 0)
            {
                sb.AppendLine(FormatLine("Attempt", msg.Attempt.ToString()!, useBoldLabels, wrapValueInBackticks: true));
            }
        }
        if (msg.NextRunAt is { } dt && dt != default)
        {
            sb.AppendLine(FormatLine("Next run at", dt.ToString("yyyy-MM-dd HH:mm:ss zzz"), useBoldLabels, wrapValueInBackticks: true));
        }
        if (!string.IsNullOrWhiteSpace(msg.Reason))
        {
            sb.AppendLine(FormatLine("Reason", msg.Reason!, useBoldLabels, wrapValueInBackticks: true));
        }
        return sb.ToString();
    }

    private static string FormatLine(string label, string value, bool bold, bool wrapValueInBackticks)
    {
        var labelText = bold ? $"**{label}:**" : label + ":";
        var valueText = wrapValueInBackticks ? $"`{value}`" : value;
        return $"• {labelText} {valueText}";
    }

    protected Guid? ExtractReleaseId(IReadOnlyList<object> args)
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

    protected string GetJobName(Job? job)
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