using DotLab.Database;
using DotLab.Gitlab.Refit;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs;

public class CreateMergeRequestJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IMergeRequestsClient mergeRequestsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<FetchTasksJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        
    }
    
}