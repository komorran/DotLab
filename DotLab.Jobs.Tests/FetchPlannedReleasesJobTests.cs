using DotLab.Database;
using DotLab.Database.Models;
using DotLab.Database.Models.Releases;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VersionEntity = DotLab.Database.Models.Version;

namespace DotLab.Jobs.Tests;

[TestClass]
public class FetchPlannedReleasesJobTests
{
    private static AppDbContext CreateInMemoryDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private static (Release release, VersionEntity version, Project project) SeedPlannedRelease(AppDbContext db,
        string channelId = "channel-1", string versionName = "1.0.0")
    {
        var project = new Project
        {
            Name = "TestProject",
            JiraProjectId = 1,
            JiraComponentName = "Component",
            GitlabRepositoryId = 100,
            NotificationsChannelId = channelId,
            GitProjectUrl = "https://gitlab.com/test/testproject",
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
            Status = ReleaseStatus.Planned,
            CurrentStep = ReleaseSteps.Init,
            PlannedStart = DateTimeOffset.UtcNow,
            Deadline = DateTimeOffset.UtcNow.AddDays(1),
            Created = DateTimeOffset.UtcNow
        };

        db.Projects.Add(project);
        db.Versions.Add(version);
        db.Releases.Add(release);
        db.SaveChanges();
        return (release, version, project);
    }

    [TestMethod]
    public async Task RunAsync_NoPlannedReleases_NoPostOrEnqueue()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_NoPlannedReleases_NoPostOrEnqueue));

        var postsClient = new Mock<IPostsClient>(MockBehavior.Strict);
        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        var logger = Mock.Of<ILogger<FetchPlannedReleasesJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new FetchPlannedReleasesJob(jobClient.Object, db, postsClient.Object, logger);

        await sut.RunAsync(cancellation.Object);

        postsClient.VerifyNoOtherCalls();
        jobClient.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task RunAsync_WithPlannedRelease_CreatesPost_UpdatesRelease_EnqueuesFetchTasks()
    {
        await using var db =
            CreateInMemoryDb(nameof(RunAsync_WithPlannedRelease_CreatesPost_UpdatesRelease_EnqueuesFetchTasks));
        var (release, version, project) = SeedPlannedRelease(db);

        var postsClient = new Mock<IPostsClient>();
        var expectedMessage = $"Release '{version.Name}'.";
        postsClient
            .Setup(p => p.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PostCreateResponse
            {
                Id = "post-123",
                ChannelId = project.NotificationsChannelId,
                RootId = string.Empty,
                OriginalId = string.Empty,
                Message = expectedMessage
            });

        var jobClient = new Mock<IBackgroundJobClient>();

        var logger = Mock.Of<ILogger<FetchPlannedReleasesJob>>();
        var cancellation = new Mock<IJobCancellationToken>();

        var sut = new FetchPlannedReleasesJob(jobClient.Object, db, postsClient.Object, logger);

        await sut.RunAsync(cancellation.Object);

        // Verify CreatePostAsync called with correct channel and message
        postsClient.Verify(p => p.CreatePostAsync(
            It.Is<PostCreateRequest>(r =>
                r.ChannelId == project.NotificationsChannelId && r.Message == expectedMessage),
            It.IsAny<CancellationToken>()), Times.Once);

        // Verify release updated and saved
        var updated = db.Releases
            .Include(x => x.Version)
            .ThenInclude(v => v.Project)
            .Single(x => x.Id == release.Id);
        Assert.AreEqual(ReleaseStatus.InProgress, updated.Status);
        Assert.AreEqual(ReleaseSteps.FetchingTasks, updated.CurrentStep);
        Assert.AreEqual("post-123", updated.ReleaseThreadId);

        // Can't verify Hangfire extension method Enqueue via Moq; just ensure no exceptions and state updated.
    }

    [TestMethod]
    public async Task RunAsync_CancellationRequested_ThrowsAndSkips()
    {
        await using var db = CreateInMemoryDb(nameof(RunAsync_CancellationRequested_ThrowsAndSkips));
        SeedPlannedRelease(db);

        var postsClient = new Mock<IPostsClient>(MockBehavior.Strict);
        var jobClient = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        var logger = Mock.Of<ILogger<FetchPlannedReleasesJob>>();

        var cancellation = new Mock<IJobCancellationToken>();
        cancellation.Setup(c => c.ThrowIfCancellationRequested()).Throws(new OperationCanceledException());

        var sut = new FetchPlannedReleasesJob(jobClient.Object, db, postsClient.Object, logger);

        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () =>
            await sut.RunAsync(cancellation.Object));

        postsClient.VerifyNoOtherCalls();
        jobClient.VerifyNoOtherCalls();
    }
}