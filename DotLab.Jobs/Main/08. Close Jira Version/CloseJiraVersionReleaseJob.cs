using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Versions;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._08._Close_Jira_Version;

public class CloseJiraVersionReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CloseJiraVersionReleaseJob> logger) : ReleaseJobBase<CloseJiraVersionReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<CloseJiraVersionReleaseJob> _logger = logger;

    protected override ReleaseSteps CurrentStep => ReleaseSteps.ClosingJiraVersion;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.ClosingJiraIssues;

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

        if (release.Version.JiraVersionId is null)
        {
            _logger.LogError("Release '{ReleaseId}' has no version.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' has no version.");
        }

        await UpdateReleaseStepAsync(release);

        var request = new VersionUpdateRequest
        {
            Name = release.Version.Name,
            Released = true,
            ReleaseDate = DateOnly.FromDateTime(DateTime.Now.ToLocalTime())
        };
        await jiraVersionsClient.UpdateAsync(
            long.Parse(release.Version.JiraVersionId), 
            request);

        release.Version.IsReleased = true;
        _dbContext.Versions.Update(release.Version);
        
        release.End = DateTimeOffset.UtcNow;
        release.CurrentStep = ReleaseSteps.Done;
        release.Status = ReleaseStatus.Success;
        _dbContext.Releases.Update(release);
        
        await _dbContext.SaveChangesAsync();

        await SendVersionClosedNotification(release);
        await SendReleaseSuccessNotification(release);
        
        LogEndJob(releaseId);
    }
    
    private async Task SendVersionClosedNotification(Release release)
    {
        var message = $"Version '{release.Version.Name}' has been closed.";
        await SendReleaseThreadNotification(release, message);
    }
    
    private async Task SendReleaseSuccessNotification(Release release)
    {
        var message = $"Release {release.Version.Name} has been successfully completed.";
        await SendReleaseThreadNotification(release, message);
    }
}