using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Mattermost.Clients;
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
        
        
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(CloseJiraVersionJob),
            release.Id);
    }
}