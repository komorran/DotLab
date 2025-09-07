namespace DotLab.Database.Models.Releases;

public enum ReleaseSteps
{
    Init,
    
    FetchingTasks,
    
    ApplyingVersionToTask,
    
    CreatingBranch,
    
    CreatingMergeRequest,
    
    WaitingMergeRequestPipeline,
    
    MergingReleaseBranch,
    
    ClosingJiraIssues,
    
    ClosingJiraVersion,
    
    Done
}