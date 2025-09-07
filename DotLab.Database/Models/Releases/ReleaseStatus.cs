namespace DotLab.Database.Models.Releases;

public enum ReleaseStatus
{
    Planned,
    InProgress,
    WaitingManualAction,
    Success,
    Failed,
    Cancelled
}