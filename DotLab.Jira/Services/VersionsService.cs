using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Versions;
using Refit;

namespace DotLab.Jira.Services;

public sealed class VersionsService(IVersionsClient api) : IntegrationService
{
    public async Task<VersionResponse?> TryGetAsync(long versionId, CancellationToken ct = default)
    {
        var resp = await api.GetVersionAsync(versionId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to get version {versionId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET version {versionId}");
        return resp.Content!;
    }

    public async Task<IReadOnlyList<VersionResponse>> ListAsync(string projectIdOrKey, CancellationToken ct = default)
    {
        var resp = await api.GetVersionsAsync(projectIdOrKey, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectIdOrKey} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to list versions for project {projectIdOrKey}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"LIST versions for project {projectIdOrKey}");
        return resp.Content ?? [];
    }

    public async Task<VersionResponse> CreateAsync(VersionCreateRequest request, CancellationToken ct = default)
    {
        var resp = await api.CreateVersionAsync(request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Invalid version create request. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException($"Version conflict. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to create version. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CREATE version");
        return resp.Content!;
    }

    public async Task<VersionResponse> UpdateAsync(long versionId, VersionUpdateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.UpdateVersionAsync(versionId, request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Invalid version update request for {versionId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to update version {versionId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Version {versionId} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException($"Conflict while updating version {versionId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"UPDATE version {versionId}");
        return resp.Content!;
    }

    public async Task<string> RemoveAndSwapAsync(long versionId, VersionRemoveAndReplaceRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.RemoveAndSwapVersionAsync(versionId, request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException(
                $"Invalid remove/swap request for version {versionId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to remove/swap version {versionId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Version {versionId} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException(
                $"Conflict while removing/swapping version {versionId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"REMOVE_AND_SWAP version {versionId}");
        return resp.Content!;
    }

    public async Task<VersionGetUnresolvedIssuesCountResponse> GetUnresolvedIssuesCountAsync(long versionId,
        CancellationToken ct = default)
    {
        var resp = await api.GetUnresolvedIssuesCountAsync(versionId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Version {versionId} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to get unresolved issue count for version {versionId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET unresolved issue count for version {versionId}");
        return resp.Content!;
    }
}