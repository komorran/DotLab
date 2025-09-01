namespace DotLab.Database.Models.Releases;

public sealed class Release
{
    public Guid Id { get; init; }

    public int VersionId { get; init; }

    public required Version Version { get; init; }

    public DateTimeOffset Created { get; init; }

    public DateTimeOffset PlannedStart { get; init; }

    public DateTimeOffset Deadline { get; init; }

    public DateTimeOffset? End { get; init; }

    public ReleaseSteps CurrentStep { get; init; }

    public ReleaseStatus Status { get; init; }

    public string? ReleaseThreadId { get; init; }

    public int? MergeRequestId { get; init; }
}