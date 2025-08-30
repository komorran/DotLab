using DotLab.Jira.Models.Versions;
using Refit;

namespace DotLab.Jira.Clients;

public interface IVersionsClient
{
    /// <summary>
    /// Creates a new version with the specified details.
    /// </summary>
    /// <param name="versionCreateRequest">The details of the version to be created, encapsulated in a <see cref="VersionCreateRequest"/> object.</param>
    /// <returns>A task that represents the asynchronous operation, containing a <see cref="VersionResponse"/> object with the details of the created version.</returns>
    [Post("/version")]
    Task<VersionResponse> CreateVersion([Body] VersionCreateRequest versionCreateRequest);

    /// <summary>
    /// Retrieves the details of a version by its unique identifier.
    /// </summary>
    /// <param name="versionId">The unique identifier of the version to be retrieved.</param>
    /// <returns>A task that represents the asynchronous operation, containing a <see cref="VersionResponse"/> object with the details of the specified version.</returns>
    [Get("/version/{versionId}")]
    Task<VersionResponse> GetVersion(long versionId);

    /// <summary>
    /// Retrieves a list of versions for the specified project.
    /// </summary>
    /// <param name="projectIdOrKey">The unique identifier or key of the project for which to retrieve versions.</param>
    /// <returns>A task that represents the asynchronous operation, containing a list of <see cref="VersionResponse"/> objects representing the versions of the project.</returns>
    [Get("/project/{projectIdOrKey}/versions")]
    Task<List<VersionResponse>> GetVersions(string projectIdOrKey);

    /// <summary>
    /// Removes a version and optionally replaces it with another version in related issues or fields.
    /// </summary>
    /// <param name="versionId">The ID of the version to be removed.</param>
    /// <param name="versionRemoveAndReplaceRequest">An object containing details for removing and replacing the version, encapsulated in a <see cref="VersionRemoveAndReplaceRequest"/>.</param>
    /// <returns>A task that represents the asynchronous operation, containing an <see cref="ApiResponse{T}"/> with a string indicating the result of the operation.</returns>
    [Post("/version/{versionId}/removeAndSwap")]
    Task<ApiResponse<string>> RemoveAndSwapVersion(
        long versionId,
        [Body] VersionRemoveAndReplaceRequest versionRemoveAndReplaceRequest);

    /// <summary>
    /// Updates an existing version with the specified details.
    /// </summary>
    /// <param name="versionId">The unique identifier of the version to update.</param>
    /// <param name="versionUpdateRequest">The details of the version to be updated, encapsulated in a <see cref="VersionUpdateRequest"/> object.</param>
    /// <returns>A task that represents the asynchronous operation, containing a <see cref="VersionResponse"/> object with the updated version details.</returns>
    [Put("/version/{versionId}")]
    Task<VersionResponse> UpdateVersion(
        long versionId,
        [Body] VersionUpdateRequest versionUpdateRequest);

    /// <summary>
    /// Retrieves the counts of issues and unresolved issues associated with the specified version.
    /// </summary>
    /// <param name="versionId">The unique identifier of the version whose unresolved issues count is to be retrieved.</param>
    /// <returns>A task that represents the asynchronous operation, containing a <see cref="VersionGetUnresolvedIssuesCountResponse"/> object with issue count details.</returns>
    [Get("/version/{versionId}/unresolvedIssueCount")]
    Task<VersionGetUnresolvedIssuesCountResponse> GetUnresolvedIssuesCount(long versionId);
}