using System.Text;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using DotLab.Gitlab.Services.Git;
using DotLab.Jira.Services;
using DotLab.Mattermost.Models.Posts;
using DotLab.Mattermost.Services;
using Hangfire;
using LibGit2Sharp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DotLab.Jobs;

public class CreateReleaseBranchJob(
    IBackgroundJobClient jobClient,
    AppDbContext dbContext,
    IGitRepositoryService gitRepositoryService,
    IssuesService issuesService,
    PostsService postsService,
    ILogger<FetchTasksJob> logger)
{
    [DisableConcurrentExecution(timeoutInSeconds: 10)]
    [AutomaticRetry(Attempts = 3, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    [Queue("dotlab-jobs")]
    public async Task RunAsync(Guid releaseId, IJobCancellationToken cancellation)
    {
        logger.LogInformation("Job '{Job}' has been started for release ''{Id}.",
            nameof(CreateReleaseBranchJob),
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

        if (release.CurrentStep != ReleaseSteps.CreatingBranch)
        {
            logger.LogInformation("Release '{ReleaseId}' is already processed.", releaseId);
            return;
        }

        var repositoryPath = await CloneRepository(release);
        var releaseBranchName = "release/" + release.Version.Name;
        await gitRepositoryService.CreateBranchAsync(
            repositoryPath,
            releaseBranchName,
            "origin/main",
            true,
            false
        );

        var conflicts = new List<ReleaseTask>();
        var merged = new List<ReleaseTask>();

        foreach (var releaseTask in release.Tasks)
        {
            var mergeResult = await gitRepositoryService.MergeBranchesAsync(
                repositoryPath,
                releaseTask.Key,
                releaseBranchName,
                GetRepositorySignature(),
                true
            );

            if (mergeResult.HasConflicts)
            {
                conflicts.Add(releaseTask);
                logger.LogWarning("Task '{Key}' cannot be merged due to conflicts.", releaseTask.Key);
                continue;
            }

            logger.LogInformation("Task {key} has been merged.", releaseTask.Key);
            merged.Add(releaseTask);
        }

        await gitRepositoryService.PushAsync(repositoryPath, releaseBranchName);
        logger.LogInformation("Pushed branch '{Branch}' to remote.'", releaseBranchName);

        release.ReleaseBranchName = releaseBranchName;

        if (conflicts.Count > 0)
        {
            release.Status = ReleaseStatus.WaitingManualAction;
        }
        else
        {
            release.CurrentStep = ReleaseSteps.CreatingMergeRequest;
        }

        dbContext.Releases.Update(release);
        await dbContext.SaveChangesAsync();

        await SendReleaseBranchNotification(release);
        await SendMergedNotification(release, merged);
        await SendConflictsNotification(release, conflicts);

        if (conflicts.Count == 0)
        {
            logger.LogInformation("Enqueuing job '{Job}' for release '{Id}'.", nameof(CreateMergeRequestJob),
                release.Id);
            jobClient.Enqueue<CreateMergeRequestJob>(j =>
                j.RunAsync(release.Id, JobCancellationToken.Null));
        }

        logger.LogInformation(
            "Job '{Job}' for release '{Id}' has been completed with {ConflictsCount} conflicts.{AdditionalMessage}",
            nameof(CreateReleaseBranchJob),
            release.Id,
            conflicts.Count,
            conflicts.Count > 0 ? " Please resolve conflicts manually." : "");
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
        return await gitRepositoryService.CloneRepositoryAsync(
            release.Version.Project.GitProjectUrl,
            $"tmp/{release.Version.Project.Name}/{release.Id}"
        );
    }

    private async Task SendReleaseBranchNotification(Release release)
    {
        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = $"Release branch '{release.ReleaseBranchName}' has been created."
        };
        await postsService.CreatePostAsync(post);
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
                var issue = await issuesService.GetIssueAsync(mergedTask.Key);
                if (issue is not null)
                {
                    messageBuilder.Append($" - [{issue.Key}]({issue.Self})");
                }
                else
                {
                    messageBuilder.Append($" - {mergedTask.Key}");
                }
            }
        }

        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = messageBuilder.ToString()
        };
        await postsService.CreatePostAsync(post);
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
                var issue = await issuesService.GetIssueAsync(conflictedTask.Key);
                
                if (issue is not null)
                {
                    messageBuilder.Append($" - [{issue.Key}]({issue.Self})");
                }
                else
                {
                    messageBuilder.Append($" - {conflictedTask.Key}");
                }
            }
        }

        var post = new PostCreateRequest
        {
            ChannelId = release.Version.Project.NotificationsChannelId,
            RootId = release.ReleaseThreadId,
            Message = messageBuilder.ToString()
        };
        await postsService.CreatePostAsync(post);
    }
}