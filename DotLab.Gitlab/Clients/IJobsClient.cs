using DotLab.Gitlab.Models.Jobs;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IJobsClient
{
    [Get("/projects/{projectId}/pipelines/{pipelineId}/jobs")]
    public Task<List<JobResponse>> ListPipelineJobs(long projectId, long pipelineId);
    
    [Get("/projects/{projectId}/jobs/{jobId}")]
    public Task<JobResponse> GetJob(long projectId, long jobId);
    
    [Post("/projects/{projectId}/jobs/{jobId}/retry")]
    public Task<JobResponse> RetryJob(long projectId, long jobId);
    
    [Post("/projects/{projectId}/jobs/{jobId}/cancel")]
    public Task<JobResponse> CancelJob(long projectId, long jobId);
    
    [Post("/projects/{projectId}/jobs/{jobId}/play")]
    public Task<JobResponse> RunJob(long projectId, long jobId);
}