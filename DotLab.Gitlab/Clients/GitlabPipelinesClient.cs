using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Gitlab.Models.Pipelines;
using DotLab.Gitlab.Refit;

namespace DotLab.Gitlab.Clients;

public sealed class GitlabPipelinesClient : IntegrationService
{
    private readonly IPipelinesClient _api;

    public GitlabPipelinesClient(IPipelinesClient api)
    {
        _api = api;
    }

    public async Task<PipelineResponse?> GetPipelineAsync(long projectId, long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await _api.GetPipelineAsync(projectId, pipelineId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully retrieved pipeline
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access pipeline {pipelineId} in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => null, // Pipeline or project not found
            _ => throw new HttpRequestException(
                $"Failed to get pipeline {pipelineId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<PipelineResponse?> GetLatestPipelineAsync(long projectId, CancellationToken ct = default)
    {
        var resp = await _api.GetLatestPipelineAsync(projectId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully retrieved latest pipeline
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => null, // No access to pipelines, return null instead of throwing
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} not found. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to get latest pipeline in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<IReadOnlyList<PipelineResponse>> ListPipelinesAsync(long projectId,
        CancellationToken ct = default)
    {
        var resp = await _api.ListPipelinesAsync(projectId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content ?? [], // 200 - Successfully retrieved pipelines list
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid request parameters for listing pipelines of project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access pipelines for project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} not found. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to list pipelines for project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<PipelineResponse> CreatePipelineAsync(long projectId, string @ref, PipelineCreateRequest request,
        CancellationToken ct = default)
    {
        var resp = await _api.CreatePipelineAsync(projectId, @ref, request, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Pipeline successfully created
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid pipeline creation request for ref '{@ref}' in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to create pipeline in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or reference '{@ref}' not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Pipeline already exists or conflict while creating pipeline for ref '{@ref}'. {ErrorText(resp)}"),
            (HttpStatusCode)422 => throw new HttpBadRequestException( // Unprocessable Entity
                $"Pipeline creation validation failed for ref '{@ref}'. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to create pipeline for ref '{@ref}' in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<PipelineResponse> CancelPipelineAsync(long projectId, long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await _api.CancelPipelineAsync(projectId, pipelineId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Pipeline successfully cancelled
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Cannot cancel pipeline {pipelineId}. Pipeline may not be in a cancellable state. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to cancel pipeline {pipelineId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot cancel pipeline {pipelineId}. Pipeline may have already completed or been cancelled. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to cancel pipeline {pipelineId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<PipelineResponse> RetryPipelineAsync(long projectId, long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await _api.RetryPipelineAsync(projectId, pipelineId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Pipeline successfully retried
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Cannot retry pipeline {pipelineId}. Pipeline may not be in a retryable state. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to retry pipeline {pipelineId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot retry pipeline {pipelineId}. Pipeline may already be running or in an invalid state. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to retry pipeline {pipelineId} in project {projectId}: {ErrorText(resp)}")
        };
    }
}