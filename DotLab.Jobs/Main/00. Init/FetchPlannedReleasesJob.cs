using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jobs.Main._01._Fetch_Jira_Tasks;
using DotLab.Mattermost.Abstractions;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._00._Init;

public sealed class FetchPlannedReleasesJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IMattermostPostsClient mattermostPostsClient,
    ILogger<FetchPlannedReleasesJob> logger
)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started.",
            nameof(FetchPlannedReleasesJob));
        
        cancellation.ThrowIfCancellationRequested();

        var releases = await GetPlannedReleasesAsync();

        if (releases.Count == 0)
        {
            logger.LogInformation("No planned releases found.");
            return;
        }

        foreach (var release in releases)
        {
            logger.LogInformation("Starting Jira tasks processing for release '{Id}'.", release.Id);
            
            var releasePost = await CreateReleaseThreadAsync(release);
            
            release.Status = ReleaseStatus.InProgress;
            release.ReleaseThreadId = releasePost.Id;
            
            dbContext.Releases.Update(release);
            await dbContext.SaveChangesAsync();

            logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(FetchTasksReleaseJob), release.Id);
            jobClient.Enqueue<FetchTasksReleaseJob>(j =>
                j.RunAsync(release.Id, JobCancellationToken.Null));
            
            logger.LogInformation("Job '{Job}' for release '{Id}' has been completed.",
                nameof(FetchPlannedReleasesJob), 
                release.Id);
        }
    }

    private async Task<List<Release>> GetPlannedReleasesAsync()
    {
        return await dbContext.Releases
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .Where(x => x.Status == ReleaseStatus.Planned)
            .ToListAsync();
    }
    
    private async Task<PostCreateResponse> CreateReleaseThreadAsync(Release release)
    {
        var request = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            Message = $"Release '{release.Version.Name}'."
        };
        return await mattermostPostsClient.CreatePostAsync(request);
    }
}