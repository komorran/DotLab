using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jobs.Main._02._Apply_Jira_Version;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._01._Fetch_Jira_Tasks;

public sealed class FetchTasksJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    MattermostPostsClient mattermostPostsClient,
    JiraIssuesClient jiraIssuesClient,
    ILogger<FetchTasksJob> logger
)
{
    private const string SearchQuery = "component in ({component}) AND status = \"{status}\"";
    
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(FetchTasksJob),
            releaseId);
        
        cancellation.ThrowIfCancellationRequested();
        
        var release = await dbContext.Releases
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .SingleOrDefaultAsync(x => x.Id == releaseId, CancellationToken.None);

        if (release is null)
        {
            logger.LogError("Release '{ReleaseId}' not found.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' not found.");
        }

        if (release.CurrentStep is not (ReleaseSteps.Init or ReleaseSteps.FetchingTasks))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        release.CurrentStep = ReleaseSteps.FetchingTasks;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();
        
        var tasks = await GetIssues(release);
        if (tasks.Count == 0)
        {
            logger.LogInformation("No tasks found for release '{ReleaseId}'.", releaseId);

            release.Status = ReleaseStatus.Failed;
            dbContext.Releases.Update(release);
            await dbContext.SaveChangesAsync();
            
            await SendFailureNotification(release);
            
            return;
        }

        foreach (var task in tasks)
        {
            logger.LogInformation("Adding task {Key} to release '{ReleaseId}'.",
                task.Key, 
                release.Id);
            
            var taskEntity = new ReleaseTask
            {
                ReleaseId = release.Id,
                Key = task.Key
            };
            
            dbContext.ReleaseTasks.Add(taskEntity);
            await dbContext.SaveChangesAsync();
        }
        
        await SendSuccessNotification(release, tasks);
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(ApplyVersionToTaskJob), release.Id);
        jobClient.Enqueue<ApplyVersionToTaskJob>(j => 
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation("Job '{Job}' for release '{Id}' has been completed",
            nameof(FetchTasksJob), 
            release.Id);
    }
    
    private async Task<IReadOnlyList<IssueResponse>> GetIssues(Release release)
    {
        var jql = SearchQuery
            .Replace("{component}", release.Version.Project.JiraComponentName)
            .Replace("{status}", release.Version.Project.Workflow.ReadyToReleaseStatusName);

        var searchResult = await jiraIssuesClient.SearchAsync(jql);
        return searchResult.Issues;
    }
    
    private async Task SendFailureNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"No tasks found for release '{release.Version.Name}'. Please check Jira."
        };
        await mattermostPostsClient.CreatePostAsync(post);
    }

    private async Task SendSuccessNotification(Release release, IReadOnlyList<IssueResponse> tasks)
    {
        if (release.ReleaseThreadId is null)
        {
            logger.LogError("Release thread id is null for release {ReleaseId}.", release.Id);
            throw new InvalidOperationException($"Release thread id is null for release {release.Id}.");
        }

        var stringBuilder = new StringBuilder();
        stringBuilder.AppendLine("Tasks for release:");
        foreach (var task in tasks)
        {
            stringBuilder.AppendLine($"- [{task.Key}]({task.Self})");
        }
        
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = stringBuilder.ToString()
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}