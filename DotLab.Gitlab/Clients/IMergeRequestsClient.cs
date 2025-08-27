using DotLab.Gitlab.Models.MergeRequests;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IMergeRequestsClient
{
    /// <summary>
    /// Retrieves a merge request by its ID for a specific project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the merge request.</param>
    /// <param name="mergeRequestId">The ID of the merge request to retrieve.</param>
    /// <returns>A task that represents the asynchronous operation, containing details of the merge request as a <see cref="MergeRequestResponse"/>.</returns>
    [Get("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> GetMergeRequest(long projectId, long mergeRequestId);

    /// <summary>
    /// Creates a new merge request for a specific project.
    /// </summary>
    /// <param name="projectId">The ID of the project where the merge request will be created.</param>
    /// <param name="mergeRequestCreateRequest">The details of the merge request to be created, including source branch, target branch, and title.</param>
    /// <returns>A task that represents the asynchronous operation, containing details of the created merge request as a <see cref="MergeRequestResponse"/>.</returns>
    [Post("/projects/{projectId}/merge_requests")]
    public Task<MergeRequestResponse> CreateMergeRequest(
        long projectId,
        MergeRequestCreateRequest mergeRequestCreateRequest);

    /// <summary>
    /// Updates an existing merge request for a specific project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the merge request to update.</param>
    /// <param name="mergeRequestId">The ID of the merge request to update.</param>
    /// <param name="mergeRequestUpdateRequest">The request object containing the updated details for the merge request.</param>
    /// <returns>A task that represents the asynchronous operation, containing the updated merge request as a <see cref="MergeRequestResponse"/>.</returns>
    [Put("/projects/{projectId}/merge_requests/{mergeRequestId}")]
    public Task<MergeRequestResponse> UpdateMergeRequest(
        long projectId,
        long mergeRequestId,
        MergeRequestUpdateRequest mergeRequestUpdateRequest);

    /// <summary>
    /// Approves a merge request by its ID for a specific project.
    /// </summary>
    /// <param name="projectId">The ID of the project containing the merge request.</param>
    /// <param name="mergeRequestId">The ID of the merge request to approve.</param>
    /// <returns>A task that represents the asynchronous operation, containing details of the approved merge request as a <see cref="MergeRequestResponse"/>.</returns>
    [Post("/projects/{projectId}/merge_requests/{mergeRequestId}/approve")]
    public Task<MergeRequestResponse> ApproveMergeRequest(long projectId, long mergeRequestId);
}