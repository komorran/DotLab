using DotLab.Database;
using DotLab.Database.Models;
using DotLab.Database.Models.Releases;
using DotLab.Jira.Clients;
using DotLab.Gitlab.Services;
using DotLab.Gitlab.Models.Git;
using DotLab.Jira.Models.Issues;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VersionEntity = DotLab.Database.Models.Version;

namespace DotLab.Jobs.Tests;

[TestClass]
public class CreateReleaseBranchJobTests
{
    private static AppDbContext CreateInMemoryDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private static (Release release, VersionEntity version, Project project) SeedRelease(AppDbContext db,
        string versionName = "1.2.3", int tasksCount = 0)
    {
        var project = new Project
        {
            Name = "TestProject",
            JiraProjectId = 1,
            JiraComponentName = "Component",
            GitlabRepositoryId = 100,
            GitProjectUrl = "https://git.example.com/test.git",
            NotificationsChannelId = "channel-1",
        };
        var version = new VersionEntity
        {
            Name = versionName,
            Project = project
        };
        var release = new Release
        {
            Id = Guid.NewGuid(),
            Version = version,
            Status = ReleaseStatus.InProgress,
            CurrentStep = ReleaseSteps.CreatingBranch,
            PlannedStart = DateTimeOffset.UtcNow,
            Deadline = DateTimeOffset.UtcNow.AddDays(1),
            Created = DateTimeOffset.UtcNow,
            ReleaseThreadId = "root-1"
        };

        for (var i = 0; i < tasksCount; i++)
        {
            release.Tasks.Add(new ReleaseTask { ReleaseId = release.Id, Key = $"TASK-{i + 1}" });
        }

        db.Projects.Add(project);
        db.Versions.Add(version);
        db.Releases.Add(release);
        db.SaveChanges();
        return (release, version, project);
    }

    private static Mock<IIssuesClient> CreateIssuesClientMock(IEnumerable<string> keys)
    {
        var issuesClient = new Mock<IIssuesClient>();
        foreach (var key in keys)
        {
            issuesClient.Setup(c => c.GetIssueAsync(key, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new IssueResponse
                {
                    Id = Guid.NewGuid().ToString(),
                    Key = key,
                    Self = $"https://jira.example.com/browse/{key}"
                });
        }

        return issuesClient;
    }

    [TestMethod]
    public async Task RunAsync_HappyPath_NoConflicts_UpdatesState_EnqueuesNext_AndPosts()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_HappyPath_NoConflicts_UpdatesState_EnqueuesNext_AndPosts));
        var (release, version, project) = SeedRelease(db, tasksCount: 2);

        var jobClient = new Mock<IBackgroundJobClient>();
        var postsClient = new Mock<IPostsClient>();
        postsClient.Setup(p => p.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PostCreateResponse
            {
                Id = Guid.NewGuid().ToString(),
                ChannelId = project.NotificationsChannelId,
                RootId = release.ReleaseThreadId!,
                OriginalId = string.Empty,
                Message = ""
            });

        var git = new Mock<IGitRepositoryService>();
        git.Setup(g =>
                g.CloneRepositoryAsync(project.GitProjectUrl, It.IsAny<string>(), false, It.IsAny<CancellationToken>()))
            .ReturnsAsync("/tmp/repo");
        git.Setup(g => g.CreateBranchAsync("/tmp/repo", $"release/{version.Name}", "origin/main", true, false,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        // All merges succeed without conflicts
        git.Setup(g => g.MergeBranchesAsync("/tmp/repo", It.IsAny<string>(), $"release/{version.Name}",
                It.IsAny<LibGit2Sharp.Signature>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MergeResultInfo(false, LibGit2Sharp.MergeStatus.UpToDate, null));
        git.Setup(g => g.PushAsync("/tmp/repo", $"release/{version.Name}", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var issuesClient = CreateIssuesClientMock(release.Tasks.Select(t => t.Key));
        var logger = Mock.Of<ILogger<FetchTasksJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new CreateReleaseBranchJob(jobClient.Object, db, git.Object, issuesClient.Object, postsClient.Object,
            logger);

        await sut.RunAsync(release.Id, cancellation.Object);

        var updated = db.Releases.Include(x => x.Version).ThenInclude(v => v.Project).Single(x => x.Id == release.Id);
        Assert.AreEqual($"release/{version.Name}", updated.ReleaseBranchName);
        Assert.AreEqual(ReleaseSteps.CreatingMergeRequest, updated.CurrentStep);
        Assert.AreEqual(ReleaseStatus.InProgress, updated.Status);

        // Verify notifications were sent (3 posts: branch created, merged list, conflicts list saying no conflicts)
        postsClient.Verify(p => p.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));

        // We cannot reliably Verify Hangfire Enqueue extension; ensure no exceptions and state transitioned
        git.VerifyAll();
    }

    [TestMethod]
    public async Task RunAsync_WithConflicts_SetsWaitingManualAction_DoesNotEnqueueNext_PostsConflicts()
    {
        await using var db =
            CreateInMemoryDb(nameof(RunAsync_WithConflicts_SetsWaitingManualAction_DoesNotEnqueueNext_PostsConflicts));
        var (release, version, project) = SeedRelease(db, tasksCount: 2);

        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict); // no enqueues expected
        var postsClient = new Mock<IPostsClient>();
        postsClient.Setup(p => p.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PostCreateResponse
            {
                Id = Guid.NewGuid().ToString(),
                ChannelId = project.NotificationsChannelId,
                RootId = release.ReleaseThreadId!,
                OriginalId = string.Empty,
                Message = ""
            });

        var git = new Mock<IGitRepositoryService>();
        git.Setup(g =>
                g.CloneRepositoryAsync(project.GitProjectUrl, It.IsAny<string>(), false, It.IsAny<CancellationToken>()))
            .ReturnsAsync("/tmp/repo");
        git.Setup(g => g.CreateBranchAsync("/tmp/repo", $"release/{version.Name}", "origin/main", true, false,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        // Make first merge conflict and second succeed
        var seq = new Queue<MergeResultInfo>(new[]
        {
            new MergeResultInfo(true, LibGit2Sharp.MergeStatus.Conflicts, null),
            new MergeResultInfo(false, LibGit2Sharp.MergeStatus.UpToDate, null)
        });
        git.Setup(g => g.MergeBranchesAsync("/tmp/repo", It.IsAny<string>(), $"release/{version.Name}",
                It.IsAny<LibGit2Sharp.Signature>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => seq.Dequeue());
        git.Setup(g => g.PushAsync("/tmp/repo", $"release/{version.Name}", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var issuesClient = CreateIssuesClientMock(release.Tasks.Select(t => t.Key));
        var logger = Mock.Of<ILogger<FetchTasksJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new CreateReleaseBranchJob(jobClient.Object, db, git.Object, issuesClient.Object, postsClient.Object,
            logger);

        await sut.RunAsync(release.Id, cancellation.Object);

        var updated = db.Releases.Include(x => x.Version).ThenInclude(v => v.Project).Single(x => x.Id == release.Id);
        Assert.AreEqual($"release/{version.Name}", updated.ReleaseBranchName);
        Assert.AreEqual(ReleaseStatus.WaitingManualAction, updated.Status);
        // Step should not advance when conflicts present
        Assert.AreEqual(ReleaseSteps.CreatingBranch, updated.CurrentStep);

        // posts: branch created + merged list + conflicts list => 3
        postsClient.Verify(p => p.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));

        jobClient.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task RunAsync_ReleaseNotFound_Throws()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_ReleaseNotFound_Throws));

        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        var postsClient = new Mock<IPostsClient>(MockBehavior.Strict);
        var git = new Mock<IGitRepositoryService>(MockBehavior.Strict);
        var issuesClient = new Mock<IIssuesClient>(MockBehavior.Strict);
        var logger = Mock.Of<ILogger<FetchTasksJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new CreateReleaseBranchJob(jobClient.Object, db, git.Object, issuesClient.Object, postsClient.Object,
            logger);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(async () =>
            await sut.RunAsync(Guid.NewGuid(), cancellation.Object));
    }

    [TestMethod]
    public async Task RunAsync_StepNotCreatingBranch_Returns_NoActions()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_StepNotCreatingBranch_Returns_NoActions));
        var (release, version, project) = SeedRelease(db, tasksCount: 1);
        // change step so job should return
        var entity = db.Releases.Single(x => x.Id == release.Id);
        entity.CurrentStep = ReleaseSteps.FetchingTasks;
        db.Releases.Update(entity);
        await db.SaveChangesAsync(TestContext.CancellationTokenSource.Token);

        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        var postsClient = new Mock<IPostsClient>(MockBehavior.Strict);
        var git = new Mock<IGitRepositoryService>(MockBehavior.Strict);
        var issuesClient = new Mock<IIssuesClient>(MockBehavior.Strict);
        var logger = Mock.Of<ILogger<FetchTasksJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new CreateReleaseBranchJob(jobClient.Object, db, git.Object, issuesClient.Object, postsClient.Object,
            logger);

        await sut.RunAsync(release.Id, cancellation.Object);

        // no interactions expected
        jobClient.VerifyNoOtherCalls();
        postsClient.VerifyNoOtherCalls();
        git.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task RunAsync_CancellationRequested_Throws_AndNoActions()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_CancellationRequested_Throws_AndNoActions));
        var (release, _, _) = SeedRelease(db, tasksCount: 1);

        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        var postsClient = new Mock<IPostsClient>(MockBehavior.Strict);
        var git = new Mock<IGitRepositoryService>(MockBehavior.Strict);
        var issuesClient = new Mock<IIssuesClient>(MockBehavior.Strict);
        var logger = Mock.Of<ILogger<FetchTasksJob>>();
        var cancellation = new Mock<IJobCancellationToken>();
        cancellation.Setup(c => c.ThrowIfCancellationRequested()).Throws(new OperationCanceledException());

        var sut = new CreateReleaseBranchJob(jobClient.Object, db, git.Object, issuesClient.Object, postsClient.Object,
            logger);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () =>
            await sut.RunAsync(release.Id, cancellation.Object));

        jobClient.VerifyNoOtherCalls();
        postsClient.VerifyNoOtherCalls();
        git.VerifyNoOtherCalls();
    }

    public TestContext TestContext { get; set; }
}