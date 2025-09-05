namespace DotLab.Jobs.Filters.Notifications;

public sealed class JobNotificationMessage
{
    public string Title { get; init; } = string.Empty; // e.g., "❌ Job failed" or "⚠️ Job retry scheduled"
    public string? ReleaseName { get; init; }
    public Guid? ReleaseId { get; init; }
    public string? JobId { get; init; }
    public string? JobName { get; init; }
    public string? ExceptionSummary { get; init; }
    public int? Attempt { get; init; }
    public int? MaxAttempts { get; init; }
    public DateTimeOffset? NextRunAt { get; init; }
    public string? Reason { get; init; }
}
