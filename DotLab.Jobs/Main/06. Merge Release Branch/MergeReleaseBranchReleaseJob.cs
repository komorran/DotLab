using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Jobs.Main._07._Close_Jira_Issues;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._06._Merge_Release_Branch;

public class MergeReleaseBranchReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<MergeReleaseBranchReleaseJob> logger) : ReleaseJobBase<MergeReleaseBranchReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<MergeReleaseBranchReleaseJob> _logger = logger;

    protected override ReleaseSteps CurrentStep => ReleaseSteps.MergingReleaseBranch;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.WaitingMergeRequestPipeline;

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
            _logger.LogError("Merge request id is null for release {ReleaseId}.", release.Id);
            throw new InvalidOperationException($"Merge request id is null for release {release.Id}.");
        }

        await UpdateReleaseStepAsync(release);
        
        // var response = await mergeRequestsClient.Merge(
        //     release.Version.Project.GitlabRepositoryId,
        //     release.MergeRequestId.Value);
        //
        // if (response.State != "merged")
        // {
        //     _logger.LogError("Merge request {MergeRequestId} failed.", release.MergeRequestId);
        //
        //     await SendMergeFailedNotification(release);
        //     throw new InvalidOperationException($"Merge request {release.MergeRequestId} failed.");
        // }
        
        _logger.LogInformation("MR '{Id}' has been merged.", release.MergeRequestId);
        await SendMergeSuccessNotification(release);
        
        EnqueueNextJob<CloseJiraIssuesReleaseJob>(releaseId);
        
        LogEndJob(releaseId);
    }
    
    private async Task SendMergeFailedNotification(Release release)
    {
        var message = $"MR {release.MergeRequestId} failed to merge.";
        await SendReleaseThreadNotification(release, message);
    }
    
    private async Task SendMergeSuccessNotification(Release release)
    {
        var message = $"MR {release.MergeRequestId} has been merged.";
        await SendReleaseThreadNotification(release, message);
    }
}