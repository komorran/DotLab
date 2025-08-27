using DotLab.Gitlab.Models.Pipelines;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IPipelinesClient
{
    /// <summary>
    /// Retrieves details of a specific pipeline for a given project.
    /// </summary>
    /// <param name="projectId">The ID of the project.</param>
    /// <param name="pipelineId">The ID of the pipeline to fetch details for.</param>
    /// <returns>A task representing the asynchronous operation, containing the pipeline details as a <see cref="PipelineResponse"/>.</returns>
    [Get("/projects/{projectId}/pipelines/{pipelineId}")]
    public Task<PipelineResponse> GetPipeline(long projectId, long pipelineId);

    /// <summary>
    /// Retrieves the latest pipeline details for a specified project.
    /// </summary>
    /// <param name="projectId">The unique identifier of the project.</param>
    /// <returns>A task representing the asynchronous operation, containing the latest pipeline details as a <see cref="PipelineResponse"/>.</returns>
    [Get("/projects/{projectId}/pipelines/latest")]
    public Task<PipelineResponse> GetLatestPipeline(long projectId);

    /// <summary>
    /// Retrieves a list of pipelines for a specified project.
    /// </summary>
    /// <param name="projectId">The ID of the project for which to retrieve the pipelines.</param>
    /// <returns>A task representing the asynchronous operation, containing a list of pipelines as a collection of <see cref="PipelineResponse"/> objects.</returns>
    [Get("/projects/{projectId}/pipelines")]
    public Task<List<PipelineResponse>> ListPipelines(long projectId);

    /// <summary>
    /// Creates a new pipeline for a specified project and branch or tag.
    /// </summary>
    /// <param name="projectId">The ID of the project where the pipeline will be created.</param>
    /// <param name="ref">The branch or tag name for which the pipeline will be created.</param>
    /// <param name="pipelineCreateRequest">The request details for the pipeline creation, including optional variables.</param>
    /// <returns>A task representing the asynchronous operation, containing the created pipeline details as a <see cref="PipelineResponse"/>.</returns>
    [Post("/projects/{projectId}/pipelines")]
    public Task<PipelineResponse> CreatePipeline(
        long projectId,
        [AliasAs("ref")] string @ref,
        [Body] PipelineCreateRequest pipelineCreateRequest);

    /// <summary>
    /// Cancels a specific pipeline for a given project.
    /// </summary>
    /// <param name="projectId">The ID of the project.</param>
    /// <param name="pipelineId">The ID of the pipeline to cancel.</param>
    /// <returns>A task representing the asynchronous operation, containing the canceled pipeline details as a <see cref="PipelineResponse"/>.</returns>
    [Post("/projects/{projectId}/pipelines/{pipelineId}/cancel")]
    public Task<PipelineResponse> CancelPipeline(long projectId, long pipelineId);

    /// <summary>
    /// Retries a specific pipeline for a given project.
    /// </summary>
    /// <param name="projectId">The ID of the project.</param>
    /// <param name="pipelineId">The ID of the pipeline to be retried.</param>
    /// <returns>A task representing the asynchronous operation, containing the retried pipeline's details as a <see cref="PipelineResponse"/>.</returns>
    [Post("/projects/{projectId}/pipelines/{pipelineId}/retry")]
    public Task<PipelineResponse> RetryPipeline(long projectId, long pipelineId);
}