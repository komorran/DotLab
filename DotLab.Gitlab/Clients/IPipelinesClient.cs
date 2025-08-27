using DotLab.Gitlab.Models.Pipelines;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IPipelinesClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}")]
    public Task<PipelineResponse> GetPipeline(long projectId, long pipelineId);
    
    [Get("/projects/{projectId}/pipelines/latest")]
    public Task<PipelineResponse> GetLatestPipeline(long projectId);
    
    [Get("/projects/{projectId}/pipelines")]
    public Task<List<PipelineResponse>> ListPipelines(long projectId);
    
    [Post("/projects/{projectId}/pipelines")]
    public Task<PipelineResponse> CreatePipeline(
        long projectId, 
        [AliasAs("ref")] string @ref,
        [Body] PipelineCreateRequest pipelineCreateRequest);
    
    [Post("/projects/{projectId}/pipelines/{pipelineId}/cancel")]
    public Task<PipelineResponse> CancelPipeline(long projectId, long pipelineId);
    
    [Post("/projects/{projectId}/pipelines/{pipelineId}/retry")]
    public Task<PipelineResponse> RetryPipeline(long projectId, long pipelineId);
}