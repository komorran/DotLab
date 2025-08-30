using DotLab.Gitlab.Models.Pipelines;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IPipelinesClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}")]
    public Task<PipelineResponse> GetPipelineAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/pipelines/latest")]
    public Task<PipelineResponse> GetLatestPipelineAsync(
        long projectId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/pipelines")]
    public Task<List<PipelineResponse>> ListPipelinesAsync(
        long projectId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines")]
    public Task<PipelineResponse> CreatePipelineAsync(
        long projectId,
        [AliasAs("ref")] string @ref,
        [Body] PipelineCreateRequest pipelineCreateRequest, 
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines/{pipelineId}/cancel")]
    public Task<PipelineResponse> CancelPipelineAsync(
        long projectId,
        long pipelineId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/pipelines/{pipelineId}/retry")]
    public Task<PipelineResponse> RetryPipelineAsync(
        long projectId, 
        long pipelineId,
        CancellationToken ct = default);
}