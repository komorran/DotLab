namespace DotLab.Database.Models.Releases;

public enum ReleaseSteps
{
    Init,
    FetchingTasks,
    CreatingBranch,
    CreatingMergeRequest,
    PassingTests,
    Done
}