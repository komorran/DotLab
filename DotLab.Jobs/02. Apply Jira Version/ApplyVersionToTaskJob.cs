using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Versions;
using DotLab.Jobs._03._Create_Release_Branch;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs._02._Apply_Jira_Version;

public class ApplyVersionToTaskJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<ApplyVersionToTaskJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(ApplyVersionToTaskJob),
            releaseId);
        
        cancellation.ThrowIfCancellationRequested();
        
        var release = await dbContext.Releases
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .Include(release => release.Tasks)
            .SingleOrDefaultAsync(x => x.Id == releaseId, CancellationToken.None);

        if (release is null)
        {
            logger.LogError("Release '{ReleaseId}' not found.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' not found.");
        }

        if (release.CurrentStep is not (ReleaseSteps.FetchingTasks or ReleaseSteps.ApplyingVersionToTask))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        release.CurrentStep = ReleaseSteps.ApplyingVersionToTask;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        var versionRequest = new VersionCreateRequest
        {
            Name = release.Version.Name,
            ProjectId = release.Version.Project.JiraProjectId
        };
        await jiraVersionsClient.CreateAsync(versionRequest);

        foreach (var task in release.Tasks)
        {
            // update issue version
        }
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(CreateReleaseBranchJob), release.Id);
        jobClient.Enqueue<CreateReleaseBranchJob>(j => 
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation("Job '{Job}' for release '{Id}' has been completed",
            nameof(ApplyVersionToTaskJob), 
            release.Id);
    }
    
}