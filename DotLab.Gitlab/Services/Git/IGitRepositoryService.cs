using DotLab.Gitlab.Models.Git;
using LibGit2Sharp;

namespace DotLab.Gitlab.Services.Git;

public interface IGitRepositoryService
{
    Task<string> CloneRepositoryAsync(
        string repoUrl, 
        string targetDir,
        bool recurseSubmodules = false,
        CancellationToken ct = default);

    Task<MergeResultInfo> MergeBranchesAsync(
        string repoPath,
        string sourceBranch,
        string targetBranch,
        Signature author,
        bool abortOnConflict = true,
        CancellationToken ct = default);

    Task PushAsync(
        string repoPath,
        string branchName, 
        CancellationToken ct = default);

    Task CreateBranchAsync(
        string repoPath,
        string newBranchName,
        string startPoint = "origin/main",
        bool checkout = false,
        bool pushToOrigin = false,
        CancellationToken ct = default);

    Task DeleteBranchAsync(
        string repoPath,
        string branchName,
        bool deleteRemote = false,
        CancellationToken ct = default);
}