using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jira.Models.Versions;
using DotLab.Jobs.Main._03._Create_Release_Branch;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._02._Apply_Jira_Version;

public class ApplyVersionToTaskJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    JiraIssuesClient jiraIssuesClient,
    JiraVersionsClient jiraVersionsClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<ApplyVersionToTaskJob> logger)
{
    private const string SearchQuery = "fixVersion = \"{version}\"";
    
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail, DelaysInSeconds = [30])]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(ApplyVersionToTaskJob),
            releaseId);
        
        cancellation.ThrowIfCancellationRequested();
        
        var release = await dbContext.Releases
            .Include(x => x.Version)
            .ThenInclude(x => x.Project)
            .ThenInclude(x => x.Workflow)
            .Include(release => release.Tasks)
            .SingleOrDefaultAsync(x => x.Id == releaseId, CancellationToken.None);

        if (release is null)
        {
            logger.LogError("Release '{ReleaseId}' not found.", releaseId);
            throw new InvalidOperationException($"Release '{releaseId}' not found.");
        }

        if (release.CurrentStep is not (ReleaseSteps.FetchingTasks or ReleaseSteps.ApplyingVersionToTask))
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }
        
        release.CurrentStep = ReleaseSteps.ApplyingVersionToTask;
        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        if (release.Version.JiraVersionId is null)
        {
            var existingVersion = await GetExistingVersion(release);
            if (existingVersion is not null)
            {
                logger.LogInformation("Version '{Version}' already exists.", existingVersion.Name);
                release.Version.JiraVersionId = existingVersion.Id;
                
                await UpdateIssues(release, existingVersion.Id);
                await SendExistingVersionNotification(release);
            }
            else
            {
                var version = await CreateVersion(release);
                logger.LogInformation("Created version '{Version}'", version.Name);
                
                release.Version.JiraVersionId = version.Id;
                
                await UpdateIssues(release, version.Id);
                await SendNewVersionNotification(release);
            }
            
            dbContext.Releases.Update(release);
            await dbContext.SaveChangesAsync();
        }

        var versionTasksCount = await jiraVersionsClient.GetUnresolvedIssuesCountAsync(
            long.Parse(release.Version.JiraVersionId));
        
        if (release.Tasks.Count < versionTasksCount.IssuesCount)
        {
            logger.LogInformation("Version '{Version}' has less tasks than expected.", release.Version.Name);
            var addedIssues = await AddMissingIssuesToVersion(release);
            await SendMissingIssuesAddedNotification(release, addedIssues);
        }
        
        logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(CreateReleaseBranchJob), release.Id);
        jobClient.Enqueue<CreateReleaseBranchJob>(j => 
            j.RunAsync(release.Id, JobCancellationToken.Null));
        
        logger.LogInformation("Job '{Job}' for release '{Id}' has been completed",
            nameof(ApplyVersionToTaskJob), 
            release.Id);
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
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Using existing verstion: '{release.Version.Name}'."
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
    
    private async Task SendNewVersionNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Created version '{release.Version.Name}' for {release.Tasks.Count} tasks."
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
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
                logger.LogInformation("Adding task {Key} to release '{ReleaseId}'.",
                    issue.Key, 
                    release.Id);
                    
                var taskEntity = new ReleaseTask
                {
                    ReleaseId = release.Id,
                    Key = issue.Key
                };
                dbContext.ReleaseTasks.Add(taskEntity);
                await dbContext.SaveChangesAsync();
                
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
        
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = messageBuilder.ToString()
        };
        
        await mattermostPostsClient.CreatePostAsync(post);
    }
}