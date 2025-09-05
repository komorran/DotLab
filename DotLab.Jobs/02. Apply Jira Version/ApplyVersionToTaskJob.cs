using DotLab.Database;
using DotLab.Jira.Clients;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs._02._Apply_Jira_Version;

public class ApplyVersionToTaskJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<ApplyVersionToTaskJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        
    }
    
}