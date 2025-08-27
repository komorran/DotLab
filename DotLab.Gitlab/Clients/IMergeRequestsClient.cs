using DotLab.Gitlab.Models.MergeRequests;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IMergeRequestsClient
{
    [Get("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> GetMergeRequest(long projectId, long mergeRequestId);
    
    [Post("/projects/{projectId}/merge_requests")]
    public Task<MergeRequestResponse> CreateMergeRequest(
        long projectId, 
        MergeRequestCreateRequest mergeRequestCreateRequest);
    
    [Put("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> UpdateMergeRequest(
        long projectId, 
        long mergeRequestId, 
        MergeRequestUpdateRequest mergeRequestUpdateRequest);
    
    [Post("/projects/{projectId}/merge_requests/{mergeRequestId}/approve")]
    public Task<MergeRequestResponse> ApproveMergeRequest(long projectId, long mergeRequestId);
}