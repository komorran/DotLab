namespace DotLab.Database.Models.Releases;

public sealed class Release
{
    public Guid Id { get; set; }

    public int VersionId { get; set; }

    public required Version Version { get; init; }
    
    public List<ReleaseTask> Tasks { get; init; } = [];
    
    public required ReleaseNotificationsState NotificationsState { get; set; }

    public DateTimeOffset Created { get; init; }

    public DateTimeOffset PlannedStart { get; init; }

    public DateTimeOffset Deadline { get; init; }

    public DateTimeOffset? End { get; set; }

    public ReleaseSteps CurrentStep { get; set; }

    public ReleaseStatus Status { get; set; }

    public string? ReleaseThreadId { get; set; }

    public string? ReleaseBranchName { get; set; }

    public int? MergeRequestId { get; set; }
}