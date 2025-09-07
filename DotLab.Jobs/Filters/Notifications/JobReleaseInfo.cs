namespace DotLab.Jobs.Filters.Notifications;

public record JobReleaseInfo
{
    public Guid? ReleaseId { get; set; }
    public string? ReleaseName { get; set; }
    public string? NotificationChannelId { get; set; }
    public string? NotificationRootId { get; set; }
}