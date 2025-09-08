using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main;

public abstract class ReleaseJobBase<T>(
    IBackgroundJobClient jobClient, 
    AppDbContext dbContext, 
    MattermostPostsClient mattermostPostsClient, 
    ILogger<T> logger)
{
    private readonly ILogger<T> _logger = logger;
    
    protected abstract ReleaseSteps CurrentStep { get; }
    protected abstract ReleaseSteps PreviousStep { get; }

    public abstract Task RunAsync(Guid releaseId, IJobCancellationToken cancellation);

    protected void LogStartJob(Guid releaseId)
    {
        _logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            typeof(T).Name,
            releaseId);
    }

    protected void LogEndJob(Guid releaseId)
    {
        _logger.LogInformation("Job '{Job}' for release '{Id}' has been completed",
            typeof(T).Name, 
            releaseId);
    }

    protected async Task<Release> GetReleaseAsync(Guid releaseId)
    {
        var release = await dbContext.Releases
            .Include(x => x.NotificationsState)
            .Include(x => x.Tasks)
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .SingleOrDefaultAsync(x => x.Id == releaseId && x.Status == ReleaseStatus.InProgress, CancellationToken.None);
        
        if (release is null)
        {
            _logger.LogError("Release '{ReleaseId}' not found.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' not found.");
        }

        return release;
    }
    
    protected async Task UpdateReleaseStepAsync(Release release)
    {
        release.CurrentStep = CurrentStep;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();
    }
    
    protected bool IsReleaseProcessed(Release release)
    {
        if (release.CurrentStep == PreviousStep || release.CurrentStep == CurrentStep)
        {
            return false;
        }
        
        _logger.LogInformation("Release '{ReleaseId}' is already processed.", release.Id);
        return true;
    }

    protected void EnqueueNextJob<TNext>(Guid releaseId) where TNext : ReleaseJobBase<TNext>
    {
        _logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", 
            typeof(TNext).Name,
            releaseId);
        
        jobClient.Enqueue<TNext>(j => j.RunAsync(releaseId, JobCancellationToken.Null));
    }

    protected void ScheduleNextJob<TNext>(Guid releaseId, TimeSpan delay) where TNext : ReleaseJobBase<TNext>
    {
        _logger.LogInformation("Scheduling job '{Job}' for release '{Id}'.", 
            typeof(TNext).Name,
            releaseId);
                
        jobClient.Schedule<TNext>(j =>
                j.RunAsync(releaseId, JobCancellationToken.Null),
            delay);
    }

    protected async Task SendReleaseThreadNotification(Release release, string message)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = message
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}