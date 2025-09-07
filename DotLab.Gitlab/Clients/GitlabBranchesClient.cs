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

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully retrieved branch
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access branch '{branchName}' in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => null, // Branch or project not found
            _ => throw new HttpRequestException(
                $"Failed to get branch '{branchName}' in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<IReadOnlyList<BranchResponse>> ListBranchesAsync(long projectId, CancellationToken ct = default)
    {
        var resp = await api.ListBranchesAsync(projectId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content ?? [], // 200 - Successfully retrieved branches list
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid request parameters for listing branches of project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access branches for project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} not found. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to list branches for project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<BranchResponse> CreateBranchAsync(long projectId, string branchName, string @ref,
        CancellationToken ct = default)
    {
        var resp = await api.CreateBranchAsync(projectId, branchName, @ref, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Branch successfully created
            HttpStatusCode.BadRequest => HandleCreateBranchBadRequest(branchName, @ref, resp),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to create branch '{branchName}' in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or reference '{@ref}' not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Branch '{branchName}' already exists in project {projectId}. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to create branch '{branchName}' from '{@ref}' in project {projectId}: {ErrorText(resp)}")
        };
    }

    private BranchResponse HandleCreateBranchBadRequest(string branchName, string @ref, global::Refit.ApiResponse<BranchResponse> resp)
    {
        var msg = ErrorText(resp);
        
        if (msg.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            throw new HttpConflictException($"Branch '{branchName}' already exists. {msg}");
        
        if (msg.Contains("ref", StringComparison.OrdinalIgnoreCase) &&
            msg.Contains("invalid", StringComparison.OrdinalIgnoreCase))
            throw new HttpBadRequestException($"Reference '{@ref}' is invalid or does not exist. {msg}");

        throw new HttpBadRequestException($"Invalid request to create branch '{branchName}' from '{@ref}'. {msg}");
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