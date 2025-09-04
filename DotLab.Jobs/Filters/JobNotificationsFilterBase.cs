using DotLab.Database;
using DotLab.Mattermost.Models.Posts;
using DotLab.Mattermost.Services;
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
        var posts = sp.GetRequiredService<PostsService>();
        var post = new PostCreateRequest
        {
            ChannelId = channelId,
            RootId = rootId,
            Message = message
        };
        posts.CreatePostAsync(post).GetAwaiter().GetResult();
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