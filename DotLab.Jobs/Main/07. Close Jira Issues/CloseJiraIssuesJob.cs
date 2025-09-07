using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jobs.Main._08._Close_Jira_Version;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._07._Close_Jira_Issues;

public class CloseJiraIssuesJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CloseJiraIssuesJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(CloseJiraIssuesJob),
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

        if (release.CurrentStep is not (ReleaseSteps.MergingReleaseBranch or ReleaseSteps.ClosingJiraIssues))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        release.CurrentStep = ReleaseSteps.ClosingJiraIssues;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        var closedTasks = new List<ReleaseTask>();
        var notClosedTasks = new List<ReleaseTask>();
        foreach (var releaseTask in release.Tasks)
        {
            var isClosed = await CloseIssue(releaseTask, release);
            
            if (isClosed)
            {
                logger.LogInformation("Issue '{Issue}' has been closed.", releaseTask.Key);
                closedTasks.Add(releaseTask);
            }
            else
            {
                logger.LogWarning("Issue '{Issue}' cannot be closed.", releaseTask.Key);
                notClosedTasks.Add(releaseTask);
            }
        }
        
        await SendClosedIssuesNotification(closedTasks, release);
        await SendFailedIssuesNotification(notClosedTasks, release);
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(CloseJiraVersionJob), release.Id);
        jobClient.Enqueue<CloseJiraVersionJob>(j => 
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed.",
            nameof(CloseJiraIssuesJob),
            release.Id);
    }

    private async Task<bool> CloseIssue(ReleaseTask releaseTask, Release release)
    {
        var request = new TransitionRequest
        {
            Transition = new TransitionId
            {
                Id = release.Version.Project.Workflow.FinalTransitionId
            }
        };
            
        return await jiraIssuesClient.DoTransitionAsync(releaseTask.Key, request);
    }
    
    private async Task SendClosedIssuesNotification(List<ReleaseTask> closedIssues, Release release)
    {
        var messageBuilder = new StringBuilder();
        messageBuilder.AppendLine($"Closed {closedIssues.Count} tasks from version '{release.Version.Name}':");
        foreach (var closedIssue in closedIssues)
        {
            messageBuilder.AppendLine($"- [{closedIssue.Key}](todo)");
        }
        
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = messageBuilder.ToString()
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
    
    private async Task SendFailedIssuesNotification(List<ReleaseTask> failedIssues, Release release)
    {
        var messageBuilder = new StringBuilder();
        messageBuilder.AppendLine($"Cannot close {failedIssues.Count} tasks from version '{release.Version.Name}':");
        foreach (var closedIssue in failedIssues)
        {
            messageBuilder.AppendLine($"- [{closedIssue.Key}](todo)");
        }
        
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = messageBuilder.ToString()
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}