using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Gitlab.Models.Pipelines;
using DotLab.Jobs.Main._06._Merge_Release_Branch;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._05._Wait_For_Successful_Merge_Request;

public class WaitForSuccessfulMergeRequestReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<WaitForSuccessfulMergeRequestReleaseJob> logger) : ReleaseJobBase<WaitForSuccessfulMergeRequestReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<WaitForSuccessfulMergeRequestReleaseJob> _logger = logger;

    protected override ReleaseSteps CurrentStep => ReleaseSteps.WaitingMergeRequestPipeline;
    public override ReleaseSteps PreviousStep => ReleaseSteps.CreatingMergeRequest;

    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public override async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        LogStartJob(releaseId);

        cancellation.ThrowIfCancellationRequested();

        var release = await GetReleaseAsync(releaseId);

        if (IsReleaseProcessed(release))
        {
            return;
        }

        if (release.MergeRequestId is null)
        {
            _logger.LogError("Release '{ReleaseId}' has no merge request.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' has no merge request.");
        }

        await UpdateReleaseStepAsync(release);
        
        var mergeRequest = await mergeRequestsClient.GetMergeRequestAsync(
            release.Version.Project.GitlabRepositoryId,
            release.MergeRequestId.Value);

        if (mergeRequest is null)
        {
            _logger.LogError("Merge request '{MergeRequestId}' not found.", release.MergeRequestId);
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
            EnqueueNextJob<MergeReleaseBranchReleaseJob>(releaseId);
        }
        else
        {
            var timeBeforeDeadline = TimeSpan.FromMinutes(30);
            var remainingTime = release.Deadline.ToLocalTime() - DateTimeOffset.Now.ToLocalTime();
            if (remainingTime > timeBeforeDeadline)
            {
                ScheduleNextJob<WaitForSuccessfulMergeRequestReleaseJob>(releaseId, TimeSpan.FromSeconds(30));
            }
            else
            {
                _logger.LogWarning("Release '{Id}' will reach deadline '{Deadline}' soon.",
                    release.Id,
                    release.Deadline.ToLocalTime());
                
                release.Status = ReleaseStatus.WaitingManualAction;
                _dbContext.Releases.Update(release);
                await _dbContext.SaveChangesAsync();

                await SendDeadlineNotification(release, remainingTime);
            }
        }
        
        LogEndJob(releaseId);
    }
    
    private async Task SendPipelineStatusNotification(Release release, long pipelineId, PipelineStatus status)
    {
        var message = $"Pipeline {pipelineId} for merge request {release.MergeRequestId} {status}.";
        await SendReleaseThreadNotification(release, message);
    }
    
    private async Task SendDeadlineNotification(Release release, TimeSpan remainingTime)
    {
        var stringBuilder = new StringBuilder();
        
        stringBuilder.AppendLine($"Release '{release.Id}' will reach deadline '{release.Deadline.ToLocalTime()}' soon.");
        stringBuilder.AppendLine($"Remaining time: {remainingTime.TotalMinutes} minutes.");
        await SendReleaseThreadNotification(release, stringBuilder.ToString());
    }
    
    private void LogPipelineStatus(Release release, PipelineResponse pipeline)
    {
        if (pipeline.Status is PipelineStatus.Success 
            or PipelineStatus.Running 
            or PipelineStatus.Pending 
            or PipelineStatus.Created
            or PipelineStatus.WaitingForResource)
        {
            _logger.LogInformation("Pipeline {PipelineId} for merge request {MergeRequestId} {Status}.", 
                pipeline.Id,
                release.MergeRequestId,
                pipeline.Status);
        }
        else
        {
            _logger.LogWarning("Pipeline {PipelineId} for merge request {MergeRequestId} {Status}.", 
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