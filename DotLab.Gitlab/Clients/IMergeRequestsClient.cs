using DotLab.Gitlab.Models.MergeRequests;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IMergeRequestsClient
{
    [Get("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> GetMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/merge_requests")]
    public Task<MergeRequestResponse> CreateMergeRequestAsync(
        long projectId,
        MergeRequestCreateRequest mergeRequestCreateRequest,
        CancellationToken ct = default);

    [Put("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> UpdateMergeRequestAsync(
        long projectId,
        long mergeRequestId,
        MergeRequestUpdateRequest mergeRequestUpdateRequest,
        CancellationToken ct = default);

    [Post("/projects/{projectId}/merge_requests/{mergeRequestId}/approve")]
    public Task<MergeRequestResponse> ApproveMergeRequestAsync(
        long projectId, 
        long mergeRequestId,
        CancellationToken ct = default);
}