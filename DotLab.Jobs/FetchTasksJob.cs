using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs;

public sealed class FetchTasksJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IPostsClient postsClient,
    ILogger<FetchTasksJob> logger
)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10 * 60)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken token)
    {
        var release = await dbContext.Releases.FindAsync(releaseId);
        
        if (release is null)
        {
            logger.LogWarning("Release '{ReleaseId}' not found.", releaseId);
            return;
        }

        release.Status = ReleaseStatus.InProgress;
        release.CurrentStep = ReleaseSteps.CreatingBranch;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();
    }
}