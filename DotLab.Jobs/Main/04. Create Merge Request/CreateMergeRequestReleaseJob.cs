using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients;
using DotLab.Gitlab.Models.MergeRequests;
using DotLab.Jobs.Main._05._Wait_For_Successful_Merge_Request;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._04._Create_Merge_Request;

public class CreateMergeRequestReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    GitlabMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CreateMergeRequestReleaseJob> logger) : ReleaseJobBase<CreateMergeRequestReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<CreateMergeRequestReleaseJob> _logger = logger;
    
    protected override ReleaseSteps CurrentStep => ReleaseSteps.CreatingMergeRequest;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.CreatingBranch;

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

        await UpdateReleaseStepAsync(release);

        if (release.MergeRequestId is null)
        {
            var mergeRequest = await CreateMergeRequest(release);
            
            release.MergeRequestId = (int?) mergeRequest.InternalId;
            _dbContext.Releases.Update(release);
            await _dbContext.SaveChangesAsync();

            await SendMergeRequestNotification(release);
        }
        
        ScheduleNextJob<WaitForSuccessfulMergeRequestReleaseJob>(releaseId, TimeSpan.FromSeconds(30));
        
        LogEndJob(releaseId);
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
        var message = $"Created MR: '{release.MergeRequestId}'.";
        await SendReleaseThreadNotification(release, message);
    }
}