using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Versions;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._08._Close_Jira_Version;

public class CloseJiraVersionJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CloseJiraVersionJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(CloseJiraVersionJob),
            releaseId);

        cancellation.ThrowIfCancellationRequested();

        var release = await dbContext.Releases
            .Include(x => x.Tasks)
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .SingleOrDefaultAsync(x => x.Id == releaseId, CancellationToken.None);

        if (release is null)
        {
            logger.LogError("Release '{ReleaseId}' not found.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' not found.");
        }

        if (release.CurrentStep is not (ReleaseSteps.ClosingJiraIssues or ReleaseSteps.ClosingJiraVersion))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }

        if (release.Version.JiraVersionId is null)
        {
            logger.LogError("Release '{ReleaseId}' has no version.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' has no version.");
        }
        
        release.CurrentStep = ReleaseSteps.ClosingJiraVersion;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        var request = new VersionUpdateRequest
        {
            Name = release.Version.Name,
            Released = true,
            ReleaseDate = DateOnly.FromDateTime(DateTime.Now.ToLocalTime())
        };
        await jiraVersionsClient.UpdateAsync(
            long.Parse(release.Version.JiraVersionId), 
            request);

        release.Version.IsReleased = true;
        dbContext.Versions.Update(release.Version);
        
        release.End = DateTimeOffset.UtcNow;
        release.CurrentStep = ReleaseSteps.Done;
        release.Status = ReleaseStatus.Success;
        dbContext.Releases.Update(release);
        
        await dbContext.SaveChangesAsync();
        
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Version '{release.Version.Name}' has been closed."
        };
        await mattermostPostsClient.CreatePostAsync(post);
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(CloseJiraVersionJob),
            release.Id);
    }
}