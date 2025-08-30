using DotLab.Gitlab.Models.Jobs;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IJobsClient
{
    /// <summary>
    /// Retrieves a list of all jobs associated with a specific pipeline in a given project.
    /// </summary>
    /// <param name="projectId">The ID of the project where the pipeline resides.</param>
    /// <param name="pipelineId">The ID of the pipeline from which to retrieve jobs.</param>
    /// <returns>A task representing the asynchronous operation, containing a list of jobs associated with the specified pipeline.</returns>
    [Get("/projects/{projectId}/pipelines/{pipelineId}/jobs")]
    public Task<List<JobResponse>> ListPipelineJobs(long projectId, long pipelineId);

    /// <summary>
    /// Retrieves detailed information about a specific job in a project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the job.</param>
    /// <param name="jobId">The ID of the job to retrieve.</param>
    /// <returns>A task representing the asynchronous operation, containing the details of the specified job.</returns>
    [Get("/projects/{projectId}/jobs/{jobId}")]
    public Task<JobResponse> GetJob(long projectId, long jobId);

    /// <summary>
    /// Retries a previously executed job within a specified project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the job to be retried.</param>
    /// <param name="jobId">The ID of the job to retry.</param>
    /// <returns>A task representing the asynchronous operation, containing the details of the retried job.</returns>
    [Post("/projects/{projectId}/jobs/{jobId}/retry")]
    public Task<JobResponse> RetryJob(long projectId, long jobId);

    /// <summary>
    /// Cancels a specific job within a given project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the job to be canceled.</param>
    /// <param name="jobId">The ID of the job to cancel.</param>
    /// <returns>A task representing the asynchronous operation, containing the details of the canceled job.</returns>
    [Post("/projects/{projectId}/jobs/{jobId}/cancel")]
    public Task<JobResponse> CancelJob(long projectId, long jobId);

    /// <summary>
    /// Executes a specific job in a project, transitioning it to a running state.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the job to be run.</param>
    /// <param name="jobId">The ID of the job to execute.</param>
    /// <returns>A task representing the asynchronous operation, containing the details of the executed job.</returns>
    [Post("/projects/{projectId}/jobs/{jobId}/play")]
    public Task<JobResponse> RunJob(long projectId, long jobId);
}