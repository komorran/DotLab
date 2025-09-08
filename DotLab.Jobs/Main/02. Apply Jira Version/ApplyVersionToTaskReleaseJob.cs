using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jira.Models.Versions;
using DotLab.Jobs.Main._03._Create_Release_Branch;
using DotLab.Mattermost.Clients;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._02._Apply_Jira_Version;

public class ApplyVersionToTaskReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<ApplyVersionToTaskReleaseJob> logger
) : ReleaseJobBase<ApplyVersionToTaskReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<ApplyVersionToTaskReleaseJob> _logger = logger;
    
    private const string SearchQuery = "fixVersion = \"{version}\"";

    protected override ReleaseSteps CurrentStep => ReleaseSteps.ApplyingVersionToTask;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.FetchingTasks;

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

        if (release.Version.JiraVersionId is null)
        {
            var existingVersion = await GetExistingVersion(release);
            if (existingVersion is not null)
            {
                _logger.LogInformation("Version '{Version}' already exists.", existingVersion.Name);
                release.Version.JiraVersionId = existingVersion.Id;

                await UpdateIssues(release, existingVersion.Id);
                await SendExistingVersionNotification(release);
            }
            else
            {
                var version = await CreateVersion(release);
                _logger.LogInformation("Created version '{Version}'", version.Name);

                release.Version.JiraVersionId = version.Id;

                await UpdateIssues(release, version.Id);
                await SendNewVersionNotification(release);
            }

            _dbContext.Releases.Update(release);
            await _dbContext.SaveChangesAsync();
        }

        var versionTasksCount = await jiraVersionsClient.GetUnresolvedIssuesCountAsync(
            long.Parse(release.Version.JiraVersionId));

        if (release.Tasks.Count < versionTasksCount.IssuesCount)
        {
            _logger.LogInformation("Version '{Version}' has less tasks than expected.", release.Version.Name);
            var addedIssues = await AddMissingIssuesToVersion(release);
            await SendMissingIssuesAddedNotification(release, addedIssues);
        }

        EnqueueNextJob<CreateReleaseBranchReleaseJob>(releaseId);

        LogEndJob(releaseId);
    }

    private async Task<VersionResponse?> GetExistingVersion(Release release)
    {
        var projectVersions = await jiraVersionsClient.GetVersionsAsync(
            release.Version.Project.JiraProjectId.ToString());
        return projectVersions.SingleOrDefault(x => x.Name == release.Version.Name);
    }

    private async Task<VersionResponse> CreateVersion(Release release)
    {
        var versionRequest = new VersionCreateRequest
        {
            Name = release.Version.Name,
            ProjectId = release.Version.Project.JiraProjectId
        };
        return await jiraVersionsClient.CreateAsync(versionRequest);
    }

    private async Task UpdateIssues(Release release, string versionId)
    {
        foreach (var task in release.Tasks)
        {
            var request = new IssueEditRequest
            {
                Fields = new IssueFields
                {
                    FixVersions =
                    {
                        new IssueFixVersion
                        {
                            Id = versionId
                        }
                    }
                }
            };

            await jiraIssuesClient.EditIssueAsync(task.Key, request);
        }
    }

    private async Task SendExistingVersionNotification(Release release)
    {
        var message = $"Using existing version: '{release.Version.Name}'.";
        await SendReleaseThreadNotification(release, message);
    }

    private async Task SendNewVersionNotification(Release release)
    {
        var message = $"Created version '{release.Version.Name}' for {release.Tasks.Count} tasks.";
        await SendReleaseThreadNotification(release, message);
    }

    private async Task<IReadOnlyList<IssueResponse>> SearchIssuesWithVersion(Release release)
    {
        var jql = SearchQuery
            .Replace("{version}", release.Version.Name);

        var searchResult = await jiraIssuesClient.SearchAsync(jql);
        return searchResult.Issues;
    }

    private async Task<List<IssueResponse>> AddMissingIssuesToVersion(Release release)
    {
        var issues = await SearchIssuesWithVersion(release);
        var addedIssues = new List<IssueResponse>();
        foreach (var issue in issues)
        {
            if (!release.Tasks.Select(x => x.Key).Contains(issue.Key))
            {
                _logger.LogInformation("Adding task {Key} to release '{ReleaseId}'.",
                    issue.Key,
                    release.Id);

                var taskEntity = new ReleaseTask
                {
                    ReleaseId = release.Id,
                    Key = issue.Key
                };
                _dbContext.ReleaseTasks.Add(taskEntity);
                await _dbContext.SaveChangesAsync();

                addedIssues.Add(issue);
            }
        }

        return addedIssues;
    }

    private async Task SendMissingIssuesAddedNotification(Release release, List<IssueResponse> addedIssues)
    {
        if (addedIssues.Count == 0)
        {
            return;
        }

        var messageBuilder = new StringBuilder();
        messageBuilder.AppendLine($"Added {addedIssues.Count} tasks to version '{release.Version.Name}'%");

        foreach (var issue in addedIssues)
        {
            messageBuilder.AppendLine($"- [{issue.Key}]({issue.Self})");
        }

        await SendReleaseThreadNotification(release, messageBuilder.ToString());
    }
}