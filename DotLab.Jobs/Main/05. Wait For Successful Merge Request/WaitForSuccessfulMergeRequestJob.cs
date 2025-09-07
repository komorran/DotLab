using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Gitlab.Models.Pipelines;
using DotLab.Jobs.Main._06._Merge_Release_Branch;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._05._Wait_For_Successful_Merge_Request;

public class WaitForSuccessfulMergeRequestJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<WaitForSuccessfulMergeRequestJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(WaitForSuccessfulMergeRequestJob),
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

        if (release.CurrentStep is not (ReleaseSteps.CreatingMergeRequest or ReleaseSteps.WaitingMergeRequestPipeline))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }

        if (release.MergeRequestId is null)
        {
            logger.LogError("Release '{ReleaseId}' has no merge request.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' has no merge request.");
        }
        
        release.CurrentStep = ReleaseSteps.WaitingMergeRequestPipeline;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();
        
        var mergeRequest = await mergeRequestsClient.GetMergeRequestAsync(
            release.Version.Project.GitlabRepositoryId,
            release.MergeRequestId.Value);

        if (mergeRequest is null)
        {
            logger.LogError("Merge request '{MergeRequestId}' not found.", release.MergeRequestId);
            throw new InvalidOperationException($"Merge request '{release.MergeRequestId}' not found.");
        }

        var pipeline = mergeRequest.HeadPipeline;
        LogPipelineStatus(release, pipeline);

        if (IsFinalPipelineStatus(pipeline.Status))
        {
            await SendPipelineStatusNotification(release, pipeline.Id, pipeline.Status);
        }

        if (pipeline.Status is PipelineStatus.Success)
        {
            logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(MergeReleaseBranchJob),
                release.Id);
            jobClient.Enqueue<MergeReleaseBranchJob>(j =>
                j.RunAsync(release.Id, JobCancellationToken.Null));
        }
        else
        {
            var timeBeforeDeadline = TimeSpan.FromMinutes(30);
            var remainingTime = release.Deadline.ToLocalTime() - DateTimeOffset.Now.ToLocalTime();
            if (remainingTime > timeBeforeDeadline)
            {
                logger.LogInformation("Scheduling job '{Job}' for release '{Id}'.", 
                    nameof(WaitForSuccessfulMergeRequestJob),
                    release.Id);
                
                jobClient.Schedule<WaitForSuccessfulMergeRequestJob>(j =>
                        j.RunAsync(release.Id, JobCancellationToken.Null),
                    TimeSpan.FromSeconds(30));
            }
            else
            {
                logger.LogWarning("Release '{Id}' will reach deadline '{Deadline}' soon.",
                    release.Id,
                    release.Deadline.ToLocalTime());
                
                release.Status = ReleaseStatus.WaitingManualAction;
                dbContext.Releases.Update(release);
                await dbContext.SaveChangesAsync();
                
                // send notification
            }
        }
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(WaitForSuccessfulMergeRequestJob),
            release.Id);
    }
    
    private async Task SendPipelineStatusNotification(Release release, long pipelineId, PipelineStatus status)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Pipeline {pipelineId} for merge request {release.MergeRequestId} {status}."
        };
        await mattermostPostsClient.CreatePostAsync(post);
    }
    
    private void LogPipelineStatus(Release release, PipelineResponse pipeline)
    {
        if (pipeline.Status is PipelineStatus.Success 
            or PipelineStatus.Running 
            or PipelineStatus.Pending 
            or PipelineStatus.Created
            or PipelineStatus.WaitingForResource)
        {
            logger.LogInformation("Pipeline {PipelineId} for merge request {MergeRequestId} {Status}.", 
                pipeline.Id,
                release.MergeRequestId,
                pipeline.Status);
        }
        else
        {
            logger.LogWarning("Pipeline {PipelineId} for merge request {MergeRequestId} {Status}.", 
                pipeline.Id,
                release.MergeRequestId,
                pipeline.Status);
        }
    }
    
    private static bool IsFinalPipelineStatus(PipelineStatus status)
    {
        return status is PipelineStatus.Success 
            or PipelineStatus.Failed 
            or PipelineStatus.Canceled
            or PipelineStatus.Skipped;
    }
}