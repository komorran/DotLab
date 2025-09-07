using DotLab.Gitlab.Models.MergeRequests;
using Refit;

namespace DotLab.Gitlab.Refit;

public interface IMergeRequestsClient
{
    [Get("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<ApiResponse<MergeRequestResponse>> GetMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/merge_requests")]
    public Task<ApiResponse<MergeRequestCreateResponse>> CreateMergeRequestAsync(
        long projectId,
        MergeRequestCreateRequest mergeRequestCreateRequest,
        CancellationToken ct = default);

    [Put("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<ApiResponse<MergeRequestResponse>> UpdateMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        MergeRequestUpdateRequest mergeRequestUpdateRequest,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/merge_requests/{mergeRequestId}/approve")]
    public Task<ApiResponse<MergeRequestResponse>> ApproveMergeRequestAsync(
        long projectId, 
        long mergeRequestId,
        CancellationToken ct = default);

    [Get("/projects/{projectId}/merge_requests/{mergeRequestId}/pipelines")]
    public Task<ApiResponse<List<MergeRequestPipelineResponse>>> GetMergeRequestPipelinesAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default);

    [Put("/projects/{projectId}/merge_requests/{mergeRequestId}/merge")]
    public Task<ApiResponse<MergeRequestResponse>> Merge(
        long projectId, 
        long mergeRequestId,
        CancellationToken ct = default);
}