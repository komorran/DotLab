using DotLab.Jira.Models.Versions;
using Refit;

namespace DotLab.Jira.Clients;

public interface IVersionsClient
{
    [Post("/version")]
    Task<VersionResponse> CreateVersionAsync(
        [Body] VersionCreateRequest versionCreateRequest,
        CancellationToken ct = default);

    [Get("/version/{versionId}")]
    Task<VersionResponse> GetVersionAsync(
        long versionId,
        CancellationToken ct = default);

    [Get("/project/{projectIdOrKey}/versions")]
    Task<List<VersionResponse>> GetVersionsAsync(
        string projectIdOrKey,
        CancellationToken ct = default);

    [Post("/version/{versionId}/removeAndSwap")]
    Task<ApiResponse<string>> RemoveAndSwapVersionAsync(
        long versionId,
        [Body] VersionRemoveAndReplaceRequest versionRemoveAndReplaceRequest,
        CancellationToken ct = default);

    [Put("/version/{versionId}")]
    Task<VersionResponse> UpdateVersionAsync(
        long versionId,
        [Body] VersionUpdateRequest versionUpdateRequest,
        CancellationToken ct = default);

    [Get("/version/{versionId}/unresolvedIssueCount")]
    Task<VersionGetUnresolvedIssuesCountResponse> GetUnresolvedIssuesCountAsync(
        long versionId,
        CancellationToken ct = default);
}