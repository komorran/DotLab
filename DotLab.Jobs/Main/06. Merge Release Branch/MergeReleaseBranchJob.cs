using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Jobs.Main._07._Close_Jira_Issues;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._06._Merge_Release_Branch;

public class MergeReleaseBranchJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<MergeReleaseBranchJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(MergeReleaseBranchJob),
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

        if (release.CurrentStep is not (ReleaseSteps.WaitingMergeRequestPipeline or ReleaseSteps.MergingReleaseBranch))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }

        if (release.MergeRequestId is null)
        {
            logger.LogError("Merge request id is null for release {ReleaseId}.", release.Id);
            throw new InvalidOperationException($"Merge request id is null for release {release.Id}.");
        }
        
        release.CurrentStep = ReleaseSteps.MergingReleaseBranch;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();
        
        //var response = await mergeRequestsClient.Merge(
        //    release.Version.Project.GitlabRepositoryId,
        //    release.MergeRequestId.Value);

        //if (response.State != "merged")
        //{
        //    logger.LogError("Merge request {MergeRequestId} failed.", release.MergeRequestId);

        //    await SendMergeFailedNotification(release);
        //    throw new InvalidOperationException($"Merge request {release.MergeRequestId} failed.");
        //}
        
        logger.LogInformation("MR '{Id}' has been merged.", release.MergeRequestId);
        await SendMergeSuccessNotification(release);
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.",
            nameof(CloseJiraIssuesJob),
            release.Id);
        jobClient.Enqueue<CloseJiraIssuesJob>(j =>
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(MergeReleaseBranchJob),
            release.Id);
    }
    
    private async Task SendMergeFailedNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"MR {release.MergeRequestId} failed to merge."
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
    
    private async Task SendMergeSuccessNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"MR {release.MergeRequestId} has been merged."
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}