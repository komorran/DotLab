using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Clients.Git;
using DotLab.Jira.Clients;
using DotLab.Jobs.Main._04._Create_Merge_Request;
using DotLab.Mattermost.Clients;
using Hangfire;
using LibGit2Sharp;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs.Main._03._Create_Release_Branch;

public class CreateReleaseBranchReleaseJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IGitRepositoryClient gitRepositoryClient,
    JiraIssuesClient jiraIssuesClient,
    MattermostPostsClient mattermostPostsClient,
    ILogger<CreateReleaseBranchReleaseJob> logger) : ReleaseJobBase<CreateReleaseBranchReleaseJob>(jobClient, dbContext, mattermostPostsClient, logger)
{
    private readonly AppDbContext _dbContext = dbContext;
    private readonly ILogger<CreateReleaseBranchReleaseJob> _logger = logger;
    
    protected override ReleaseSteps CurrentStep => ReleaseSteps.CreatingBranch;
    protected override ReleaseSteps PreviousStep => ReleaseSteps.ApplyingVersionToTask;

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

        var repositoryPath = await CloneRepository(release);
        var releaseBranchName = "release/" + release.Version.Name;
        await gitRepositoryClient.CreateBranchAsync(
            repositoryPath,
            releaseBranchName,
            "origin/master",
            true,
            false
        );

        var conflicts = new List<ReleaseTask>();
        var merged = new List<ReleaseTask>();

        foreach (var releaseTask in release.Tasks)
        {
            var mergeResult = await gitRepositoryClient.MergeBranchesAsync(
                repositoryPath,
                releaseTask.Key,
                releaseBranchName,
                GetRepositorySignature(),
                true
            );

            if (mergeResult.HasConflicts)
            {
                conflicts.Add(releaseTask);
                _logger.LogWarning("Task '{Key}' cannot be merged due to conflicts.", releaseTask.Key);
                continue;
            }

            _logger.LogInformation("Task {key} has been merged.", releaseTask.Key);
            merged.Add(releaseTask);
        }

        await gitRepositoryClient.PushAsync(repositoryPath, releaseBranchName);
        _logger.LogInformation("Pushed branch '{Branch}' to remote.'", releaseBranchName);

        release.ReleaseBranchName = releaseBranchName;

        if (conflicts.Count > 0)
        {
            release.Status = ReleaseStatus.WaitingManualAction;
        }
        else
        {
            release.CurrentStep = ReleaseSteps.CreatingMergeRequest;
        }

        _dbContext.Releases.Update(release);
        await _dbContext.SaveChangesAsync();

        await SendReleaseBranchNotification(release);
        await SendMergedNotification(release, merged);
        await SendConflictsNotification(release, conflicts);

        if (conflicts.Count == 0)
        {
            EnqueueNextJob<CreateMergeRequestReleaseJob>(releaseId);
        }

        LogEndJob(releaseId);
    }

    private static Signature GetRepositorySignature()
    {
        return new Signature(
            "DotLab",
            "dotlab@local",
            DateTimeOffset.Now);
    }

    private async Task<string> CloneRepository(Release release)
    {
        var repoPath = Path.Combine(
            AppContext.BaseDirectory, 
            "repos", 
            release.Version.Project.Name, 
            release.Id.ToString());
        
        return await gitRepositoryClient.CloneRepositoryAsync(
            release.Version.Project.GitProjectUrl,
            repoPath
        );
    }

    private async Task SendReleaseBranchNotification(Release release)
    {
        var message = $"Release branch '{release.ReleaseBranchName}' has been created.";
        await SendReleaseThreadNotification(release, message);
    }

    private async Task SendMergedNotification(Release release, List<ReleaseTask> merged)
    {
        var messageBuilder = new StringBuilder();

        if (merged.Count == 0)
        {
            messageBuilder.AppendLine("No tasks merged.");
        }
        else
        {
            messageBuilder.AppendLine("Tasks merged:");

            foreach (var mergedTask in merged)
            {
                var issue = await jiraIssuesClient.GetIssueAsync(mergedTask.Key);
                if (issue is not null)
                {
                    messageBuilder.AppendLine($" - [{issue.Key}]({issue.Self})");
                }
                else
                {
                    messageBuilder.AppendLine($" - {mergedTask.Key}");
                }
            }
        }

        await SendReleaseThreadNotification(release, messageBuilder.ToString());
    }

    private async Task SendConflictsNotification(Release release, List<ReleaseTask> conflicts)
    {
        var messageBuilder = new StringBuilder();

        if (conflicts.Count == 0)
        {
            messageBuilder.AppendLine("All tasks merged, no conflicts found.");
        }
        else
        {
            messageBuilder.AppendLine("Conflicts:");

            foreach (var conflictedTask in conflicts)
            {
                var issue = await jiraIssuesClient.GetIssueAsync(conflictedTask.Key);
                
                if (issue is not null)
                {
                    messageBuilder.AppendLine($" - [{issue.Key}]({issue.Self})");
                }
                else
                {
                    messageBuilder.AppendLine($" - {conflictedTask.Key}");
                }
            }
        }

        await SendReleaseThreadNotification(release, messageBuilder.ToString());
    }
}