using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Gitlab.Models.Branches;
using DotLab.Gitlab.Refit;
using Microsoft.Extensions.Logging;

namespace DotLab.Gitlab.Clients;

public sealed class GitlabBranchesClient(IBranchesClient api, ILogger<GitlabBranchesClient> log) : IntegrationService
{
    public async Task<BranchResponse?> GetBranchAsync(long projectId, string branchName, CancellationToken ct = default)
    {
        var resp = await api.GetBranchAsync(projectId, branchName, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        EnsureSuccessOrThrow(resp, $"GET branch '{branchName}' in project {projectId}");
        return resp.Content!;
    }

    public async Task<IReadOnlyList<BranchResponse>> ListBranchesAsync(long projectId, CancellationToken ct = default)
    {
        var resp = await api.ListBranchesAsync(projectId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} not found (404). {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"LIST branches of project {projectId}");
        return resp.Content ?? [];
    }

    public async Task<BranchResponse> CreateBranchAsync(long projectId, string branchName, string @ref,
        CancellationToken ct = default)
    {
        var resp = await api.CreateBranchAsync(projectId, branchName, @ref, ct);

        if (resp.StatusCode == HttpStatusCode.Created)
        {
            return resp.Content!;
        }

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            var msg = ErrorText(resp);
            if (msg.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                throw new HttpConflictException($"Branch '{branchName}' already exists. {msg}");
            if (msg.Contains("ref", StringComparison.OrdinalIgnoreCase) &&
                msg.Contains("invalid", StringComparison.OrdinalIgnoreCase))
                throw new HttpBadRequestException($"Ref '{@ref}' is invalid. {msg}");

            throw new HttpBadRequestException($"Bad request on create branch '{branchName}' from '{@ref}'. {msg}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to create branch '{branchName}' in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} or ref '{@ref}' not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CREATE branch '{branchName}' from '{@ref}' in project {projectId}");
        return resp.Content!;
    }

    public async Task<DeleteBranchOutcome> DeleteBranchAsync(long projectId, string branchName,
        CancellationToken ct = default)
    {
        var resp = await api.DeleteBranchAsync(projectId, branchName, ct);

        if (resp.StatusCode == HttpStatusCode.NoContent)
        {
            return DeleteBranchOutcome.Deleted;
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return DeleteBranchOutcome.NotFound;
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            return DeleteBranchOutcome.Forbidden;
        }

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            return DeleteBranchOutcome.ProtectedOrDefault;
        }

        log.LogError("DELETE branch '{Branch}' in project {ProjectId} failed: {Code} {Reason}",
            branchName, projectId, (int)resp.StatusCode, resp.ReasonPhrase);

        return DeleteBranchOutcome.UnknownError;
    }
}