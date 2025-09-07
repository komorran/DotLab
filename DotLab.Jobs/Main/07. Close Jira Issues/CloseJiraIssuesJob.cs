using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._07._Close_Jira_Issues;

public class CloseJiraIssuesJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CloseJiraIssuesJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(CloseJiraIssuesJob),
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

        if (release.CurrentStep is not (ReleaseSteps.MergingReleaseBranch or ReleaseSteps.ClosingJiraIssues))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(CloseJiraIssuesJob),
            release.Id);
    }
}