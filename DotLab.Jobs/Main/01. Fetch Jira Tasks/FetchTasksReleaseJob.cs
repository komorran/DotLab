using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jobs.Main._02._Apply_Jira_Version;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._01._Fetch_Jira_Tasks;

public sealed class FetchTasksReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    MattermostPostsClient mattermostPostsClient,
    JiraIssuesClient jiraIssuesClient,
    ILogger<FetchTasksReleaseJob> logger
) : ReleaseJobBase<FetchTasksReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly ILogger<FetchTasksReleaseJob> _logger = logger;
    private readonly AppDbContext _dbContext = dbContext;

    private const string SearchQuery = "component in ({component}) AND status = \"{status}\"";
    
    protected override ReleaseSteps CurrentStep => ReleaseSteps.FetchingTasks;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.Init;
    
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
        
        var tasks = await GetIssues(release);
        if (tasks.Count == 0)
        {
            _logger.LogInformation("No tasks found for release '{ReleaseId}'.", releaseId);

            release.Status = ReleaseStatus.Failed;
            _dbContext.Releases.Update(release);
            await _dbContext.SaveChangesAsync();
            
            await SendFailureNotification(release);
            
            return;
        }

        foreach (var task in tasks)
        {
            _logger.LogInformation("Adding task {Key} to release '{ReleaseId}'.",
                task.Key, 
                release.Id);
            
            var taskEntity = new ReleaseTask
            {
                ReleaseId = release.Id,
                Key = task.Key
            };
            
            _dbContext.ReleaseTasks.Add(taskEntity);
            await _dbContext.SaveChangesAsync();
        }
        
        await SendSuccessNotification(release, tasks);
        
        EnqueueNextJob<ApplyVersionToTaskReleaseJob>(releaseId);
        
        LogEndJob(releaseId);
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
        var message = $"No tasks found for release '{release.Version.Name}'. Please check Jira.";
        await SendReleaseThreadNotification(release, message);
    }

    private async Task SendSuccessNotification(Release release, IReadOnlyList<IssueResponse> tasks)
    {
        if (release.ReleaseThreadId is null)
        {
            _logger.LogError("Release thread id is null for release {ReleaseId}.", release.Id);
            throw new InvalidOperationException($"Release thread id is null for release {release.Id}.");
        }

        var stringBuilder = new StringBuilder();
        stringBuilder.AppendLine("Tasks for release:");
        foreach (var task in tasks)
        {
            stringBuilder.AppendLine($"- [{task.Key}]({task.Self})");
        }
        
        await SendReleaseThreadNotification(release, stringBuilder.ToString());
    }
}