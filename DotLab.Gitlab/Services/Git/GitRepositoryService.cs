using DotLab.Gitlab.Models;
using DotLab.Gitlab.Models.Git;
using LibGit2Sharp;
using LibGit2Sharp.Handlers;
using Microsoft.Extensions.Options;

namespace DotLab.Gitlab.Services.Git;

public sealed class GitRepositoryService : IGitRepositoryService
{
    private const string Origin = "origin";
    private readonly GitLabOptions _options;

    public GitRepositoryService(IOptions<GitLabOptions> options)
    {
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        if (string.IsNullOrWhiteSpace(_options.UserName))
            throw new ArgumentException("GitLabOptions.UserName must be set.");
        if (string.IsNullOrWhiteSpace(_options.PersonalAccessToken))
            throw new ArgumentException("GitLabOptions.PersonalAccessToken must be set.");
    }

    private CredentialsHandler GetCredentials => (url, user, types) =>
        new UsernamePasswordCredentials
        {
            Username = _options.UserName, // чаще всего "oauth2" или "git"
            Password = _options.PersonalAccessToken // PAT
        };

    public async Task<string> CloneRepositoryAsync(
        string repoUrl,
        string targetDir,
        bool recurseSubmodules = false,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(repoUrl)) throw new ArgumentNullException(nameof(repoUrl));
        if (string.IsNullOrWhiteSpace(targetDir)) throw new ArgumentNullException(nameof(targetDir));

        if (!Directory.Exists(targetDir))
            Directory.CreateDirectory(targetDir);
        if (Directory.EnumerateFileSystemEntries(targetDir).Any())
            throw new InvalidOperationException($"Target directory '{targetDir}' is not empty.");

        var fetchOptions = new FetchOptions
        {
            CredentialsProvider = GetCredentials
        };
        var cloneOptions = new CloneOptions(fetchOptions)
        {
            Checkout = true,
            RecurseSubmodules = recurseSubmodules
        };

        return await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            return Repository.Clone(repoUrl, targetDir, cloneOptions);
        }, ct);
    }

    public async Task<MergeResultInfo> MergeBranchesAsync(
        string repoPath,
        string sourceBranch,
        string targetBranch,
        Signature author,
        bool abortOnConflict = true,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(author);

        return await Task.Run(() =>
        {
            using var repo = new Repository(repoPath);

            // Подтянем свежие ссылки
            Fetch(repo);

            // Убедимся, что локальные ветки существуют и трекают origin/*
            var localTarget = EnsureLocalBranch(repo, targetBranch);
            var localSource = EnsureLocalBranch(repo, sourceBranch);

            var targetTipBefore = localTarget.Tip;

            // Переключаемся на цель и мержим
            Commands.Checkout(repo, localTarget);

            var mergeResult = repo.Merge(localSource, author, new MergeOptions
            {
                FastForwardStrategy = FastForwardStrategy.Default
            });

            if (mergeResult.Status == MergeStatus.Conflicts)
            {
                if (abortOnConflict && targetTipBefore != null)
                {
                    repo.Reset(ResetMode.Hard, targetTipBefore);
                }

                return new MergeResultInfo(
                    HasConflicts: true,
                    Status: mergeResult.Status,
                    MergeCommitSha: null
                );
            }

            var tipSha = repo.Head.Tip?.Sha;
            return new MergeResultInfo(
                HasConflicts: false,
                Status: mergeResult.Status,
                MergeCommitSha: tipSha
            );
        }, ct);
    }

    public async Task PushAsync(string repoPath, string branchName, CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var repo = new Repository(repoPath);

            var branch = repo.Branches[branchName]
                         ?? throw new NotFoundException($"Local branch '{branchName}' not found.");

            var remote = repo.Network.Remotes[Origin]
                         ?? throw new NotFoundException("Remote 'origin' not found.");

            var upstreamRef = $"refs/heads/{branchName}";
            // привяжем апстрим (важно для последующих push/pull)
            repo.Branches.Update(branch,
                b => b.Remote = Origin,
                b => b.UpstreamBranch = upstreamRef);

            repo.Network.Push(remote, upstreamRef, new PushOptions
            {
                CredentialsProvider = GetCredentials
            });
        }, ct);
    }

    public async Task CreateBranchAsync(
        string repoPath,
        string newBranchName,
        string startPoint = "origin/main",
        bool checkout = false,
        bool pushToOrigin = false,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var repo = new Repository(repoPath);

            if (startPoint.StartsWith("origin/", StringComparison.OrdinalIgnoreCase))
                Fetch(repo);

            var startCommit = ResolveCommit(repo, startPoint)
                              ?? throw new NotFoundException($"Start point '{startPoint}' not found.");

            var newBranch = repo.Branches[newBranchName] ?? repo.CreateBranch(newBranchName, startCommit);

            if (checkout)
                Commands.Checkout(repo, newBranch);

            if (!pushToOrigin)
            {
                return;
            }

            var remote = repo.Network.Remotes[Origin]
                         ?? throw new NotFoundException("Remote 'origin' not found.");

            var refSpec = $"refs/heads/{newBranchName}";
            repo.Network.Push(remote, refSpec, new PushOptions { CredentialsProvider = GetCredentials });

            // настроим апстрим
            repo.Branches.Update(newBranch,
                b => b.Remote = Origin,
                b => b.UpstreamBranch = refSpec);
        }, ct);
    }

    public async Task DeleteBranchAsync(
        string repoPath,
        string branchName,
        bool deleteRemote = false,
        CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            using var repo = new Repository(repoPath);

            // нельзя удалить текущую ветку
            if (repo.Head.FriendlyName == branchName)
            {
                var fallback = repo.Branches["main"]
                               ?? repo.Branches["master"]
                               ?? repo.Branches.FirstOrDefault(b => !b.IsCurrentRepositoryHead)
                               ?? throw new InvalidOperationException(
                                   "No fallback branch to checkout before deletion.");
                Commands.Checkout(repo, fallback);
            }

            var local = repo.Branches[branchName];
            if (local != null)
                repo.Branches.Remove(local);

            if (!deleteRemote)
            {
                return;
            }

            var remote = repo.Network.Remotes[Origin]
                         ?? throw new NotFoundException("Remote 'origin' not found.");

            // удаление удалённой ветки — двоеточие перед ref
            repo.Network.Push(remote, $":refs/heads/{branchName}", new PushOptions
            {
                CredentialsProvider = GetCredentials
            });
        }, ct);
    }

    // ---------------- helpers ----------------

    private void Fetch(Repository repo)
    {
        var remote = repo.Network.Remotes[Origin] ?? throw new NotFoundException("Remote 'origin' not found.");
        Commands.Fetch(repo, remote.Name, [], new FetchOptions
        {
            CredentialsProvider = GetCredentials,
            Prune = true
        }, null);
    }

    private static Branch EnsureLocalBranch(Repository repo, string branchName)
    {
        var local = repo.Branches[branchName];
        if (local != null) return local;

        var remoteBranch = repo.Branches[$"{Origin}/{branchName}"]
                           ?? throw new NotFoundException($"Remote branch '{Origin}/{branchName}' not found.");

        var created = repo.CreateBranch(branchName, remoteBranch.Tip);

        // Привяжем к origin/branchName (в 0.31 работает через UpstreamBranch или TrackedBranch)
        repo.Branches.Update(created, b => b.UpstreamBranch = remoteBranch.CanonicalName);
        return created;
    }

    private static Commit? ResolveCommit(Repository repo, string spec)
    {
        // ветка
        var br = repo.Branches[spec] ?? repo.Branches[$"{Origin}/{spec}"];
        if (br != null) return br.Tip;

        // тег
        var tag = repo.Tags[spec];
        if (tag?.Target is Commit tagCommit) return tagCommit;
        if (tag?.PeeledTarget is Commit peeledCommit) return peeledCommit;

        // sha
        return repo.Lookup<Commit>(spec);
    }
}