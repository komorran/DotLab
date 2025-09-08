using DotLab.Database;
using DotLab.Database.Models;
using DotLab.Database.Models.Releases;
using DotLab.Jobs.Main._00._Init;
using DotLab.Mattermost.Abstractions;
using DotLab.Mattermost.Models.Posts;
using Hangfire;
using Hangfire.States;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Version = DotLab.Database.Models.Version;

namespace DotLab.Jobs.Tests;

[TestClass]
public class FetchPlannedReleasesJobTests
{
    private Mock<IBackgroundJobClient> _mockJobClient;
    private Mock<IMattermostPostsClient> _mockMattermostClient;
    private Mock<ILogger<FetchPlannedReleasesJob>> _mockLogger;
    private AppDbContext _dbContext;
    private FetchPlannedReleasesJob _job;

    [TestInitialize]
    public void Setup()
    {
        _mockJobClient = new Mock<IBackgroundJobClient>();
        _mockMattermostClient = new Mock<IMattermostPostsClient>();
        _mockLogger = new Mock<ILogger<FetchPlannedReleasesJob>>();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}")
            .Options;
        _dbContext = new AppDbContext(options);

        _job = new FetchPlannedReleasesJob(
            _mockJobClient.Object,
            _dbContext,
            _mockMattermostClient.Object,
            _mockLogger.Object
        );
    }

    [TestCleanup]
    public void Cleanup()
    {
        _dbContext?.Dispose();
    }

    [TestMethod]
    public async Task RunAsync_WithNoPlannedReleases_LogsNoReleasesFoundAndReturns()
    {
        // Arrange
        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act
        await _job.RunAsync(cancellationToken.Object);

        // Assert
        VerifyLogCalled(LogLevel.Information, "Job 'FetchPlannedReleasesJob' has been started.", Times.Once());
        VerifyLogCalled(LogLevel.Information, "No planned releases found.", Times.Once());
        _mockMattermostClient.Verify(
            x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockJobClient.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task RunAsync_WithCancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var cancellationToken = new Mock<IJobCancellationToken>();
        cancellationToken.Setup(x => x.ThrowIfCancellationRequested()).Throws<OperationCanceledException>();

        // Act & Assert
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => _job.RunAsync(cancellationToken.Object));

        VerifyLogCalled(LogLevel.Information, "Job 'FetchPlannedReleasesJob' has been started.", Times.Once());
    }

    [TestMethod]
    public async Task RunAsync_WithSinglePlannedRelease_ProcessesReleaseSuccessfully()
    {
        // Arrange
        var project = CreateTestProject();
        var version = CreateTestVersion(project);
        var notificationsState = CreateTestNotificationsState();
        var release = CreateTestRelease(version, notificationsState, ReleaseStatus.Planned);

        await SeedDatabase(project, version, release);

        var postResponse = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version.Name}'."
        };

        _mockMattermostClient
            .Setup(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResponse);

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act
        await _job.RunAsync(cancellationToken.Object);

        // Assert
        var updatedRelease = await _dbContext.Releases.FirstAsync(r => r.Id == release.Id,
            TestContext.CancellationTokenSource.Token);
        Assert.AreEqual(ReleaseStatus.InProgress, updatedRelease.Status);
        Assert.AreEqual(postResponse.Id, updatedRelease.ReleaseThreadId);

        VerifyLogCalled(LogLevel.Information, "Job 'FetchPlannedReleasesJob' has been started.", Times.Once());
        VerifyLogCalled(LogLevel.Information, $"Starting Jira tasks processing for release '{release.Id}'.",
            Times.Once());
        VerifyLogCalled(LogLevel.Information, $"Enqueuing job 'FetchTasksReleaseJob' for release '{release.Id}'.",
            Times.Once());
        VerifyLogCalled(LogLevel.Information,
            $"Job 'FetchPlannedReleasesJob' for release '{release.Id}' has been completed.", Times.Once());

        _mockMattermostClient.Verify(x => x.CreatePostAsync(It.Is<PostCreateRequest>(req =>
            req.ChannelId == project.NotificationsChannelId &&
            req.Message == $"Release '{version.Name}'."), It.IsAny<CancellationToken>()), Times.Once);

        _mockJobClient.Verify(x => x.Create(It.IsAny<Hangfire.Common.Job>(), It.IsAny<IState>()), Times.Once);
    }

    [TestMethod]
    public async Task RunAsync_WithMultiplePlannedReleases_ProcessesAllReleasesSuccessfully()
    {
        // Arrange
        var project1 = CreateTestProject("Project1", "channel-1");
        var version1 = CreateTestVersion(project1, "v1.0.0");
        var notificationsState1 = CreateTestNotificationsState();
        var release1 = CreateTestRelease(version1, notificationsState1, ReleaseStatus.Planned);

        var project2 = CreateTestProject("Project2", "channel-2");
        var version2 = CreateTestVersion(project2, "v2.0.0");
        var notificationsState2 = CreateTestNotificationsState();
        var release2 = CreateTestRelease(version2, notificationsState2, ReleaseStatus.Planned);

        await SeedDatabase(project1, version1, release1, project2, version2, release2);

        var postResponse1 = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project1.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version1.Name}'."
        };

        var postResponse2 = new PostCreateResponse
        {
            Id = "post-456",
            ChannelId = project2.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version2.Name}'."
        };

        _mockMattermostClient
            .SetupSequence(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResponse1)
            .ReturnsAsync(postResponse2);

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act
        await _job.RunAsync(cancellationToken.Object);

        // Assert
        var updatedReleases = await _dbContext.Releases.ToListAsync();
        Assert.AreEqual(2, updatedReleases.Count);

        var updatedRelease1 = updatedReleases.First(r => r.Id == release1.Id);
        Assert.AreEqual(ReleaseStatus.InProgress, updatedRelease1.Status);
        Assert.AreEqual(postResponse1.Id, updatedRelease1.ReleaseThreadId);

        var updatedRelease2 = updatedReleases.First(r => r.Id == release2.Id);
        Assert.AreEqual(ReleaseStatus.InProgress, updatedRelease2.Status);
        Assert.AreEqual(postResponse2.Id, updatedRelease2.ReleaseThreadId);

        _mockMattermostClient.Verify(
            x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _mockJobClient.Verify(x => x.Create(It.IsAny<Hangfire.Common.Job>(), It.IsAny<IState>()), Times.Exactly(2));
    }

    [TestMethod]
    public async Task RunAsync_WithInProgressRelease_SkipsInProgressRelease()
    {
        // Arrange
        var project = CreateTestProject();
        var version = CreateTestVersion(project);
        var notificationsState = CreateTestNotificationsState();
        var plannedRelease = CreateTestRelease(version, notificationsState, ReleaseStatus.Planned);
        var inProgressRelease = CreateTestRelease(version, notificationsState, ReleaseStatus.InProgress);

        await SeedDatabase(project, version, plannedRelease, inProgressRelease);

        var postResponse = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version.Name}'."
        };

        _mockMattermostClient
            .Setup(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResponse);

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act
        await _job.RunAsync(cancellationToken.Object);

        // Assert
        _mockMattermostClient.Verify(
            x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockJobClient.Verify(x => x.Create(It.IsAny<Hangfire.Common.Job>(), It.IsAny<IState>()), Times.Once);

        var updatedInProgressRelease = await _dbContext.Releases.FirstAsync(r => r.Id == inProgressRelease.Id,
            TestContext.CancellationTokenSource.Token);
        Assert.AreEqual(ReleaseStatus.InProgress, updatedInProgressRelease.Status);
        Assert.IsNull(updatedInProgressRelease.ReleaseThreadId);
    }

    [TestMethod]
    public async Task RunAsync_WhenMattermostClientThrows_PropagatesException()
    {
        // Arrange
        var project = CreateTestProject();
        var version = CreateTestVersion(project);
        var notificationsState = CreateTestNotificationsState();
        var release = CreateTestRelease(version, notificationsState, ReleaseStatus.Planned);

        await SeedDatabase(project, version, release);

        _mockMattermostClient
            .Setup(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Mattermost API error"));

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act & Assert
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => _job.RunAsync(cancellationToken.Object));

        var unchangedRelease = await _dbContext.Releases.FirstAsync(r => r.Id == release.Id,
            TestContext.CancellationTokenSource.Token);
        Assert.AreEqual(ReleaseStatus.Planned, unchangedRelease.Status);
        Assert.IsNull(unchangedRelease.ReleaseThreadId);
    }

    [TestMethod]
    public async Task RunAsync_WhenDatabaseSaveFailsAfterMattermostPost_PropagatesException()
    {
        // Arrange
        var project = CreateTestProject();
        var version = CreateTestVersion(project);
        var notificationsState = CreateTestNotificationsState();
        var release = CreateTestRelease(version, notificationsState, ReleaseStatus.Planned);

        await SeedDatabase(project, version, release);

        var postResponse = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version.Name}'."
        };

        _mockMattermostClient
            .Setup(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResponse);

        // Dispose the context to simulate database issues
        await _dbContext.DisposeAsync();

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act & Assert
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => _job.RunAsync(cancellationToken.Object));
    }

    [TestMethod]
    public async Task CreateReleaseThreadAsync_CreatesCorrectPostRequest()
    {
        // Arrange
        var project = CreateTestProject();
        var version = CreateTestVersion(project);
        var notificationsState = CreateTestNotificationsState();
        var release = CreateTestRelease(version, notificationsState, ReleaseStatus.Planned);

        await SeedDatabase(project, version, release);

        var expectedPostResponse = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version.Name}'."
        };

        PostCreateRequest capturedRequest = null!;
        _mockMattermostClient
            .Setup(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PostCreateRequest, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(expectedPostResponse);

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act
        await _job.RunAsync(cancellationToken.Object);

        // Assert
        Assert.IsNotNull(capturedRequest);
        Assert.AreEqual(project.NotificationsChannelId, capturedRequest.ChannelId);
        Assert.AreEqual($"Release '{version.Name}'.", capturedRequest.Message);
        Assert.IsNull(capturedRequest.RootId);
        Assert.IsNull(capturedRequest.FileIds);
    }

    [TestMethod]
    public async Task RunAsync_WithPartialFailure_ProcessesSuccessfulReleasesAndFailsOnError()
    {
        // Arrange
        var project1 = CreateTestProject("Project1", "channel-1");
        var version1 = CreateTestVersion(project1, "v1.0.0");
        var notificationsState1 = CreateTestNotificationsState();
        var release1 = CreateTestRelease(version1, notificationsState1, ReleaseStatus.Planned);

        var project2 = CreateTestProject("Project2", "channel-2");
        var version2 = CreateTestVersion(project2, "v2.0.0");
        var notificationsState2 = CreateTestNotificationsState();
        var release2 = CreateTestRelease(version2, notificationsState2, ReleaseStatus.Planned);

        await SeedDatabase(project1, version1, release1, project2, version2, release2);

        var postResponse1 = new PostCreateResponse
        {
            Id = "post-123",
            ChannelId = project1.NotificationsChannelId,
            RootId = "",
            OriginalId = "",
            Message = $"Release '{version1.Name}'."
        };

        _mockMattermostClient
            .SetupSequence(x => x.CreatePostAsync(It.IsAny<PostCreateRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(postResponse1)
            .ThrowsAsync(new HttpRequestException("Second request failed"));

        var cancellationToken = new Mock<IJobCancellationToken>();

        // Act & Assert
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => _job.RunAsync(cancellationToken.Object));

        // First release should be processed successfully
        var updatedRelease1 = await _dbContext.Releases.FirstAsync(r => r.Id == release1.Id, 
            TestContext.CancellationTokenSource.Token);
        Assert.AreEqual(ReleaseStatus.InProgress, updatedRelease1.Status);
        Assert.AreEqual(postResponse1.Id, updatedRelease1.ReleaseThreadId);

        // Second release should remain unchanged
        var unchangedRelease2 = await _dbContext.Releases.FirstAsync(r => r.Id == release2.Id, 
            TestContext.CancellationTokenSource.Token);
        Assert.AreEqual(ReleaseStatus.Planned, unchangedRelease2.Status);
        Assert.IsNull(unchangedRelease2.ReleaseThreadId);
    }

    private static Project CreateTestProject(string name = "TestProject", string channelId = "test-channel-123")
    {
        return new Project
        {
            Id = Random.Shared.Next(1, int.MaxValue),
            Name = name,
            JiraProjectId = 12345,
            JiraComponentName = "TestComponent",
            GitlabRepositoryId = 67890,
            GitProjectUrl = "https://gitlab.example.com/test/project",
            NotificationsChannelId = channelId
        };
    }

    private static Version CreateTestVersion(Project project, string versionName = "v1.0.0")
    {
        return new Version
        {
            Id = Random.Shared.Next(1, int.MaxValue),
            Name = versionName,
            ProjectId = project.Id,
            Project = project,
            IsReleased = false
        };
    }

    private static ReleaseNotificationsState CreateTestNotificationsState()
    {
        return new ReleaseNotificationsState
        {
            Id = Random.Shared.Next(1, int.MaxValue)
        };
    }

    private static Release CreateTestRelease(Version version, ReleaseNotificationsState notificationsState, ReleaseStatus status)
    {
        return new Release
        {
            Id = Guid.NewGuid(),
            VersionId = version.Id,
            Version = version,
            Created = DateTimeOffset.UtcNow.AddDays(-1),
            PlannedStart = DateTimeOffset.UtcNow,
            Deadline = DateTimeOffset.UtcNow.AddDays(7),
            CurrentStep = ReleaseSteps.Init,
            Status = status,
            NotificationsState = notificationsState
        };
    }

    private async Task SeedDatabase(params object[] entities)
    {
        await _dbContext.AddRangeAsync(entities);
        await _dbContext.SaveChangesAsync(TestContext.CancellationTokenSource.Token);
    }

    private void VerifyLogCalled(LogLevel logLevel, string message, Times times)
    {
        _mockLogger.Verify(
            logger => logger.Log(
                logLevel,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains(message)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);
    }

    public TestContext TestContext { get; set; }
}