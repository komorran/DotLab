using LibGit2Sharp;

namespace DotLab.Gitlab.Models.Git;

public sealed record MergeResultInfo(
    bool HasConflicts,
    MergeStatus Status,
    string? MergeCommitSha
);