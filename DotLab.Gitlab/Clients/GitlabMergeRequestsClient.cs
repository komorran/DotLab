using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Gitlab.Models.MergeRequests;
using DotLab.Gitlab.Refit;

namespace DotLab.Gitlab.Clients;

public sealed class GitlabMergeRequestsClient(IMergeRequestsClient api)
    : IntegrationService
{
    public async Task<MergeRequestResponse?> GetMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.GetMergeRequestAsync(projectId, mergeRequestId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to get MR {mergeRequestId} in project {projectId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET MR {mergeRequestId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<MergeRequestCreateResponse> CreateMergeRequestAsync(
        long projectId,
        MergeRequestCreateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.CreateMergeRequestAsync(projectId, request, ct);

        if (resp.StatusCode is HttpStatusCode.BadRequest or (HttpStatusCode)422)
        {
            throw
                new HttpBadRequestException(
                    $"Create MR invalid: {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException(
                $"Merge request already exists or conflict between branches. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to create MR in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} or branches not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CREATE MR in project {projectId}");
        return resp.Content!;
    }

    public async Task<MergeRequestResponse> UpdateMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        MergeRequestUpdateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.UpdateMergeRequestAsync(projectId, mergeRequestId, request, ct);

        if (resp.StatusCode is HttpStatusCode.BadRequest or (HttpStatusCode)422)
        {
            throw
                new HttpBadRequestException(
                    $"Update MR invalid: {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException($"Conflict while updating MR {mergeRequestId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to update MR {mergeRequestId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or MR {mergeRequestId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"UPDATE MR {mergeRequestId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<MergeRequestResponse> ApproveMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.ApproveMergeRequestAsync(projectId, mergeRequestId, ct);

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw
                new HttpConflictException(
                    $"Approve failed: SHA mismatch or outdated commit. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to approve MR {mergeRequestId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or MR {mergeRequestId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"APPROVE MR {mergeRequestId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<List<MergeRequestPipelineResponse>> GetMergeRequestPipelinesAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.GetMergeRequestPipelinesAsync(projectId, mergeRequestId, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpBadRequestException($"Invalid request. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to get pipelines. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Resource for search not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET MR PIPELINES for MR {mergeRequestId} in project {projectId}");
        return resp.Content!;
    }
}