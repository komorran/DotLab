using DotLab.Gitlab.Models.Jobs;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IJobsClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}/jobs")]
    public Task<ApiResponse<List<JobResponse>>> ListPipelineJobsAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/jobs/{jobId}")]
    public Task<ApiResponse<JobResponse>> GetJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/retry")]
    public Task<ApiResponse<JobResponse>> RetryJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/cancel")]
    public Task<ApiResponse<JobResponse>> CancelJobAsync(
        long projectId, 
        long jobId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/jobs/{jobId}/play")]
    public Task<ApiResponse<JobResponse>> RunJobAsync(
        long projectId,
        long jobId,
        CancellationToken ct = default);
}