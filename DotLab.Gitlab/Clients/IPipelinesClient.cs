using DotLab.Gitlab.Models.Pipelines;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IPipelinesClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}")]
    public Task<ApiResponse<PipelineResponse>> GetPipelineAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/pipelines/latest")]
    public Task<ApiResponse<PipelineResponse>> GetLatestPipelineAsync(
        long projectId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/pipelines")]
    public Task<ApiResponse<List<PipelineResponse>>> ListPipelinesAsync(
        long projectId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines")]
    public Task<ApiResponse<PipelineResponse>> CreatePipelineAsync(
        long projectId,
        [AliasAs("ref")] string @ref,
        [Body] PipelineCreateRequest pipelineCreateRequest, 
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines/{pipelineId}/cancel")]
    public Task<ApiResponse<PipelineResponse>> CancelPipelineAsync(
        long projectId,
        long pipelineId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines/{pipelineId}/retry")]
    public Task<ApiResponse<PipelineResponse>> RetryPipelineAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);
}