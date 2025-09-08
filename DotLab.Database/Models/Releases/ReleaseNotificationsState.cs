namespace DotLab.Database.Models.Releases;

public sealed class ReleaseNotificationsState
{
    public int Id { get; set; }
    
    public Guid ReleaseId { get; set; }

    public Release Release { get; set; } = null!;
    
    public bool DeadlineReachedNotificationSent { get; set; }

    public bool DeadlineComingNotificationSent { get; set; }
}