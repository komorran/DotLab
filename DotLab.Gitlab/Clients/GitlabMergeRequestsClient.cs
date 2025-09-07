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

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!,
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access MR {mergeRequestId} in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => null, // Merge request or project not found
            _ => throw new HttpRequestException(
                $"Failed to get MR {mergeRequestId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<MergeRequestCreateResponse> CreateMergeRequestAsync(
        long projectId,
        MergeRequestCreateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.CreateMergeRequestAsync(projectId, request, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Successfully created
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid merge request data. Required attributes may be missing or invalid. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to create merge request in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} not found or source/target branches do not exist. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Merge request already exists between these branches or there's a conflict. {ErrorText(resp)}"),
            (HttpStatusCode)422 => throw new HttpBadRequestException( // Unprocessable Entity
                $"Validation failed. The merge request data is invalid or incomplete. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to create merge request in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<MergeRequestResponse> UpdateMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        MergeRequestUpdateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.UpdateMergeRequestAsync(projectId, mergeRequestId, request, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully updated
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid update data for MR {mergeRequestId}. Required attributes may be missing or invalid. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to update MR {mergeRequestId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or merge request {mergeRequestId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Conflict while updating MR {mergeRequestId}. The merge request may have been modified concurrently. {ErrorText(resp)}"),
            (HttpStatusCode)422 => throw new HttpBadRequestException( // Unprocessable Entity
                $"Validation failed while updating MR {mergeRequestId}. The update data is invalid. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to update MR {mergeRequestId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<MergeRequestResponse> ApproveMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.ApproveMergeRequestAsync(projectId, mergeRequestId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Approval created successfully
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Bad request while approving MR {mergeRequestId}. Invalid parameters. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to approve MR {mergeRequestId}. User lacks approval permissions or cannot approve own MR. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or merge request {mergeRequestId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot approve MR {mergeRequestId}. SHA mismatch, outdated commit, or already approved. {ErrorText(resp)}"),
            (HttpStatusCode)422 => throw new HttpBadRequestException( // Unprocessable Entity
                $"Cannot approve MR {mergeRequestId}. The merge request may be in an invalid state for approval. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to approve MR {mergeRequestId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<List<MergeRequestPipelineResponse>> GetMergeRequestPipelinesAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.GetMergeRequestPipelinesAsync(projectId, mergeRequestId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully retrieved pipelines
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid request parameters for getting pipelines of MR {mergeRequestId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access pipelines for MR {mergeRequestId} in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or merge request {mergeRequestId} not found, or no pipelines exist. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to get pipelines for MR {mergeRequestId} in project {projectId}: {ErrorText(resp)}")
        };
    }
    
    public async Task<MergeRequestResponse> Merge(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default)
    {
        var resp = await api.Merge(projectId, mergeRequestId, ct);
        
        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully merged
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid merge request parameters for MR {mergeRequestId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to merge MR {mergeRequestId} in project {projectId}. Required approvals missing or insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or merge request {mergeRequestId} not found. {ErrorText(resp)}"),
            HttpStatusCode.MethodNotAllowed => throw new HttpRequestException(
                $"MR {mergeRequestId} cannot be merged. It may require approvals or be in an invalid state. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot merge MR {mergeRequestId}. SHA mismatch with HEAD of source branch or merge conflicts exist. {ErrorText(resp)}"),
            (HttpStatusCode)422 => throw new HttpBadRequestException( // Unprocessable Entity
                $"Cannot merge MR {mergeRequestId}. The merge request is not in a mergeable state. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to merge MR {mergeRequestId} in project {projectId}: {ErrorText(resp)}")
        };
    }
}