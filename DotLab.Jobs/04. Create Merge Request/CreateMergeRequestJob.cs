using DotLab.Database;
using DotLab.Gitlab.Clients;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs._04._Create_Merge_Request;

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
        
    }
    
}