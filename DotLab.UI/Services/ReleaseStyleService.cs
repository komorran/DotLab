using DotLab.Database.Models.Releases;

namespace DotLab.UI.Services;

public static class ReleaseStyleService
{
    public static string GetStatusBadgeStyle(ReleaseStatus status) => status switch
    {
        ReleaseStatus.Planned => "background-color: var(--gitlab-text-muted); color: white;",
        ReleaseStatus.InProgress => "background-color: var(--gitlab-blue); color: white;",
        ReleaseStatus.WaitingManualAction => "background-color: var(--gitlab-orange); color: white;",
        ReleaseStatus.Success => "background-color: var(--gitlab-green); color: white;",
        ReleaseStatus.Failed => "background-color: var(--gitlab-red); color: white;",
        ReleaseStatus.Cancelled => "background-color: var(--gitlab-text-muted); color: white;",
        _ => "background-color: var(--gitlab-text-muted); color: white;"
    };

    public static string GetStatusIcon(ReleaseStatus status) => status switch
    {
        ReleaseStatus.Planned => "bi bi-calendar",
        ReleaseStatus.InProgress => "bi bi-play-circle",
        ReleaseStatus.WaitingManualAction => "bi bi-pause-circle",
        ReleaseStatus.Success => "bi bi-check-circle",
        ReleaseStatus.Failed => "bi bi-x-circle",
        ReleaseStatus.Cancelled => "bi bi-dash-circle",
        _ => "bi bi-question-circle"
    };

    public static string GetStepBadgeStyle(ReleaseSteps step) => step switch
    {
        ReleaseSteps.Done => "background-color: var(--gitlab-green); color: white;",
        ReleaseSteps.Init => "background-color: var(--gitlab-text-muted); color: white;",
        _ => "background-color: var(--gitlab-blue); color: white;"
    };

    public static string GetStepDisplayName(ReleaseSteps step) => step switch
    {
        ReleaseSteps.Init => "Initializing",
        ReleaseSteps.FetchingTasks => "Fetching Tasks",
        ReleaseSteps.ApplyingVersionToTask => "Applying Version",
        ReleaseSteps.CreatingBranch => "Creating Branch",
        ReleaseSteps.CreatingMergeRequest => "Creating MR",
        ReleaseSteps.WaitingMergeRequestPipeline => "Waiting Pipeline",
        ReleaseSteps.MergingReleaseBranch => "Merging Branch",
        ReleaseSteps.ClosingJiraIssues => "Closing Issues",
        ReleaseSteps.ClosingJiraVersion => "Closing Version",
        ReleaseSteps.Done => "Completed",
        _ => step.ToString()
    };
}