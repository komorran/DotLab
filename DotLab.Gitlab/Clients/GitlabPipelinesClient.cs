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

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to get pipeline {pipelineId} in project {projectId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET pipeline {pipelineId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<PipelineResponse?> GetLatestPipelineAsync(long projectId, CancellationToken ct = default)
    {
        var resp = await _api.GetLatestPipelineAsync(projectId, ct);

        if ((int)resp.StatusCode == 403)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET latest pipeline in project {projectId}");
        return resp.Content!;
    }

    public async Task<IReadOnlyList<PipelineResponse>> ListPipelinesAsync(long projectId,
        CancellationToken ct = default)
    {
        var resp = await _api.ListPipelinesAsync(projectId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"LIST pipelines of project {projectId}");
        return resp.Content ?? [];
    }

    public async Task<PipelineResponse> CreatePipelineAsync(long projectId, string @ref, PipelineCreateRequest request,
        CancellationToken ct = default)
    {
        var resp = await _api.CreatePipelineAsync(projectId, @ref, request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Create pipeline invalid for ref '{@ref}'. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to create pipeline in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectId} or ref '{@ref}' not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException($"Conflict while creating pipeline for ref '{@ref}'. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CREATE pipeline for ref '{@ref}' in project {projectId}");
        return resp.Content!;
    }

    public async Task<PipelineResponse> CancelPipelineAsync(long projectId, long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await _api.CancelPipelineAsync(projectId, pipelineId, ct);

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to cancel pipeline {pipelineId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CANCEL pipeline {pipelineId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<PipelineResponse> RetryPipelineAsync(long projectId, long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await _api.RetryPipelineAsync(projectId, pipelineId, ct);

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to retry pipeline {pipelineId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException($"Conflict while retrying pipeline {pipelineId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"RETRY pipeline {pipelineId} in project {projectId}");
        return resp.Content!;
    }
}