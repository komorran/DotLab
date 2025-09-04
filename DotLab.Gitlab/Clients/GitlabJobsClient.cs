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

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or pipeline {pipelineId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"LIST jobs of pipeline {pipelineId} in project {projectId}");
        return resp.Content ?? [];
    }

    public async Task<JobResponse?> GetJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.GetJobAsync(projectId, jobId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        EnsureSuccessOrThrow(resp, $"GET job {jobId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<JobResponse> CancelJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.CancelJobAsync(projectId, jobId, ct);

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to cancel job {jobId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CANCEL job {jobId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<JobResponse> RetryJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.RetryJobAsync(projectId, jobId, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest)
            throw new HttpBadRequestException(
                $"Job {jobId} is not retryable or request invalid. {ErrorText(resp)}");

        if (resp.StatusCode == HttpStatusCode.Conflict)
        {
            throw new HttpConflictException(
                $"Conflict while retrying job {jobId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to retry job {jobId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"RETRY job {jobId} in project {projectId}");
        return resp.Content!;
    }

    public async Task<JobResponse> RunJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default)
    {
        var resp = await api.RunJobAsync(projectId, jobId, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpBadRequestException(
                $"Job {jobId} is not manual (Unplayable Job) or request invalid. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to run manual job {jobId} in project {projectId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException(
                $"Project {projectId} or job {jobId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"PLAY job {jobId} in project {projectId}");
        return resp.Content!;
    }
}