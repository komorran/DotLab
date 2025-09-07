using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Gitlab.Models.MergeRequests;
using DotLab.Jobs.Main._05._Wait_For_Successful_Merge_Request;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._04._Create_Merge_Request;

public class CreateMergeRequestJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CreateMergeRequestJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(CreateMergeRequestJob),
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

        if (release.CurrentStep is not (ReleaseSteps.CreatingBranch or ReleaseSteps.CreatingMergeRequest))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        release.CurrentStep = ReleaseSteps.CreatingMergeRequest;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        if (release.MergeRequestId is null)
        {
            var mergeRequest = await CreateMergeRequest(release);
            
            release.MergeRequestId = (int?) mergeRequest.InternalId;
            dbContext.Releases.Update(release);
            await dbContext.SaveChangesAsync();

            await SendMergeRequestNotification(release);
        }
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(WaitForSuccessfulMergeRequestJob),
            release.Id);
        jobClient.Enqueue<WaitForSuccessfulMergeRequestJob>(j =>
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(CreateMergeRequestJob),
            release.Id);
    }

    private async Task<MergeRequestCreateResponse> CreateMergeRequest(Release release)
    {
        var mergeRequest = new MergeRequestCreateRequest
        {
            SourceBranch = release.ReleaseBranchName ?? 
                           throw new NullReferenceException($"Release branch is null for release {release.Id}."),
            TargetBranch = "master",
            Title = release.Version.Name,
            ProjectId = release.Version.Project.GitlabRepositoryId
        };
        
        return await mergeRequestsClient.CreateMergeRequestAsync(
            release.Version.Project.GitlabRepositoryId, 
            mergeRequest);
    }
    
    private async Task SendMergeRequestNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Created MR: '{release.MergeRequestId}'."
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}