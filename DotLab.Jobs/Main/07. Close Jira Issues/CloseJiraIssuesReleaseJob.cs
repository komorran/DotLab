using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jobs.Main._08._Close_Jira_Version;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._07._Close_Jira_Issues;

public class CloseJiraIssuesReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CloseJiraIssuesReleaseJob> logger) : ReleaseJobBase<CloseJiraIssuesReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<CloseJiraIssuesReleaseJob> _logger = logger;

    protected override ReleaseSteps CurrentStep => ReleaseSteps.ClosingJiraIssues;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.MergingReleaseBranch;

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

        var closedTasks = new List<ReleaseTask>();
        var notClosedTasks = new List<ReleaseTask>();
        foreach (var releaseTask in release.Tasks)
        {
            var isClosed = await CloseIssue(releaseTask, release);
            
            if (isClosed)
            {
                _logger.LogInformation("Issue '{Issue}' has been closed.", releaseTask.Key);
                closedTasks.Add(releaseTask);
            }
            else
            {
                _logger.LogWarning("Issue '{Issue}' cannot be closed.", releaseTask.Key);
                notClosedTasks.Add(releaseTask);
            }
        }
        
        await SendClosedIssuesNotification(closedTasks, release);
        await SendFailedIssuesNotification(notClosedTasks, release);
        
        EnqueueNextJob<CloseJiraVersionReleaseJob>(releaseId);
        
       LogEndJob(releaseId);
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

        await SendReleaseThreadNotification(release, messageBuilder.ToString());
    }
    
    private async Task SendFailedIssuesNotification(List<ReleaseTask> failedIssues, Release release)
    {
        var messageBuilder = new StringBuilder();
        messageBuilder.AppendLine($"Cannot close {failedIssues.Count} tasks from version '{release.Version.Name}':");
        foreach (var closedIssue in failedIssues)
        {
            messageBuilder.AppendLine($"- [{closedIssue.Key}](todo)");
        }
        
        await SendReleaseThreadNotification(release, messageBuilder.ToString());
    }
}