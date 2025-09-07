using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Gitlab.Models.Jobs;
using DotLab.Gitlab.Refit;

namespace DotLab.Gitlab.Clients;

public sealed class GitlabJobsClient(IJobsClient api) : IntegrationService
{
    public async Task<IReadOnlyList<JobResponse>> ListPipelineJobsAsync(
        long projectId,
        long pipelineId,
        CancellationToken ct = default)
    {
        var resp = await api.ListPipelineJobsAsync(projectId, pipelineId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content ?? [], // 200 - Successfully retrieved jobs list
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Invalid request parameters for listing jobs of pipeline {pipelineId}. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access jobs for pipeline {pipelineId} in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to list jobs for pipeline {pipelineId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<JobResponse?> GetJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.GetJobAsync(projectId, jobId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Successfully retrieved job
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to access job {jobId} in project {projectId}. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => null, // Job or project not found
            _ => throw new HttpRequestException(
                $"Failed to get job {jobId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<JobResponse> CancelJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.CancelJobAsync(projectId, jobId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Job successfully cancelled
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Cannot cancel job {jobId}. Job may not be in a cancellable state. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to cancel job {jobId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot cancel job {jobId}. Job may have already completed or been cancelled. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to cancel job {jobId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<JobResponse> RetryJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.RetryJobAsync(projectId, jobId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.Created => resp.Content!, // 201 - Job successfully retried
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Cannot retry job {jobId}. Job may not be in a retryable state or request is invalid. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to retry job {jobId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot retry job {jobId}. Job may already be running or in an invalid state for retry. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to retry job {jobId} in project {projectId}: {ErrorText(resp)}")
        };
    }

    public async Task<JobResponse> RunJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.RunJobAsync(projectId, jobId, ct);

        return resp.StatusCode switch
        {
            HttpStatusCode.OK => resp.Content!, // 200 - Manual job successfully triggered
            HttpStatusCode.BadRequest => throw new HttpBadRequestException(
                $"Cannot run job {jobId}. Job is not manual or not in a runnable state. {ErrorText(resp)}"),
            HttpStatusCode.Unauthorized => throw new HttpUnauthorizedException(
                $"Unauthorized access. Invalid or missing access token. {ErrorText(resp)}"),
            HttpStatusCode.Forbidden => throw new HttpForbiddenException(
                $"Forbidden to run manual job {jobId} in project {projectId}. Insufficient permissions. {ErrorText(resp)}"),
            HttpStatusCode.NotFound => throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}"),
            HttpStatusCode.Conflict => throw new HttpConflictException(
                $"Cannot run job {jobId}. Job may already be running or in an invalid state. {ErrorText(resp)}"),
            _ => throw new HttpRequestException(
                $"Failed to run job {jobId} in project {projectId}: {ErrorText(resp)}")
        };
    }
}