using DotLab.Gitlab.Models.Jobs;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IJobsClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}/jobs")]
    public Task<List<JobResponse>> ListPipelineJobsAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/jobs/{jobId}")]
    public Task<JobResponse> GetJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/retry")]
    public Task<JobResponse> RetryJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/cancel")]
    public Task<JobResponse> CancelJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/play")]
    public Task<JobResponse> RunJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default);
}