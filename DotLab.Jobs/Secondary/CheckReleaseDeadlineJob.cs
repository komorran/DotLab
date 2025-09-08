using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Mattermost.Abstractions;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Secondary;

public class CheckReleaseDeadlineJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IMattermostPostsClient mattermostPostsClient,
    ILogger<CheckReleaseDeadlineJob> logger
)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started.",
            nameof(CheckReleaseDeadlineJob));

        cancellation.ThrowIfCancellationRequested();

        var releases = await GetActiveReleasesAsync();

        if (releases.Count == 0)
        {
            logger.LogInformation("No active releases found.");
            return;
        }

        foreach (var release in releases)
        {
            logger.LogInformation("Checking deadline for release '{Id}'.", release.Id);

            var timeBeforeDeadline = TimeSpan.FromMinutes(30);
            var remainingTime = release.Deadline.ToLocalTime() - DateTimeOffset.Now.ToLocalTime();
            if (remainingTime <= timeBeforeDeadline)
            {
                if (remainingTime.TotalMinutes <= 0)
                {
                    logger.LogWarning("Release '{Id}' reached deadline '{Deadline}'.",
                        release.Id,
                        release.Deadline.ToLocalTime());
                    
                    await SendDeadlineReachedNotificationAsync(release, remainingTime);
                    
                    release.Status = ReleaseStatus.Failed;
                    release.NotificationsState.DeadlineReachedNotificationSent = true;
                    dbContext.Releases.Update(release);
                    await dbContext.SaveChangesAsync();
                    continue;
                }

                logger.LogWarning("Release '{Id}' will reach deadline '{Deadline}' soon.",
                    release.Id,
                    release.Deadline.ToLocalTime());

                await SendDeadlineComingNotificationAsync(release, remainingTime);

                release.NotificationsState.DeadlineComingNotificationSent = true;
                dbContext.Releases.Update(release);
                await dbContext.SaveChangesAsync();
            }

            logger.LogInformation("Job '{Job}' for release '{Id}' has been completed.",
                nameof(CheckReleaseDeadlineJob),
                release.Id);
        }
    }

    private async Task<List<Release>> GetActiveReleasesAsync()
    {
        return await dbContext.Releases
            .Include(x => x.NotificationsState)
            .Include(x => x.Tasks)
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .Where(x => x.Status == ReleaseStatus.InProgress
                        || x.Status == ReleaseStatus.WaitingManualAction
                        || x.Status == ReleaseStatus.Planned)
            .ToListAsync();
    }

    private async Task<PostCreateResponse> SendDeadlineComingNotificationAsync(Release release, TimeSpan remainingTime)
    {
        var stringBuilder = new StringBuilder();

        stringBuilder.AppendLine(
            $"Release '{release.Id}' will reach deadline '{release.Deadline.ToLocalTime()}' soon.");

        var remaining = Math.Round(remainingTime.TotalMinutes);
        stringBuilder.AppendLine($"Remaining time: {remaining} minutes.");

        var request = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = stringBuilder.ToString()
        };
        return await mattermostPostsClient.CreatePostAsync(request);
    }

    private async Task<PostCreateResponse> SendDeadlineReachedNotificationAsync(Release release, TimeSpan remainingTime)
    {
        var stringBuilder = new StringBuilder();

        stringBuilder.AppendLine(
            $"Release '{release.Id}' reached deadline '{release.Deadline.ToLocalTime()}'.");

        var overTime = Math.Round(Math.Abs(remainingTime.TotalMinutes));
        stringBuilder.AppendLine(
            $"Deadline has been reached {overTime} minutes ago. " +
            $"Release '{release.Id}' will be marked as failed.");
        
        var request = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = stringBuilder.ToString()
        };
        return await mattermostPostsClient.CreatePostAsync(request);
    }
}