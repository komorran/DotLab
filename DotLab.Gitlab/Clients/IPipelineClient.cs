using DotLab.Gitlab.Models.Pipelines;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IPipelineClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}")]
    public Task<PipelineResponse> GetPipeline(long projectId, long pipelineId);
    
    [Post("/projects/{projectId}/pipelines")]
    public Task<PipelineResponse> CreatePipeline(
        long projectId, 
        [AliasAs("ref")] string @ref,
        [Body] PipelineCreateRequest pipelineCreateRequest);
}