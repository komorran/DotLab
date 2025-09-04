using DotLab.Jira.Models.Versions;
using Refit;

namespace DotLab.Jira.Clients;

public interface IVersionsClient
{
    [Post("/version")]
    Task<ApiResponse<VersionResponse>> CreateVersionAsync(
        [Body] VersionCreateRequest versionCreateRequest,
        CancellationToken ct = default);

    [Get("/version/{versionId}")]
    Task<ApiResponse<VersionResponse>> GetVersionAsync(
        long versionId,
        CancellationToken ct = default);

    [Get("/project/{projectIdOrKey}/versions")]
    Task<ApiResponse<List<VersionResponse>>> GetVersionsAsync(
        string projectIdOrKey,
        CancellationToken ct = default);

    [Post("/version/{versionId}/removeAndSwap")]
    Task<ApiResponse<string>> RemoveAndSwapVersionAsync(
        long versionId,
        [Body] VersionRemoveAndReplaceRequest versionRemoveAndReplaceRequest,
        CancellationToken ct = default);

    [Put("/version/{versionId}")]
    Task<ApiResponse<VersionResponse>> UpdateVersionAsync(
        long versionId,
        [Body] VersionUpdateRequest versionUpdateRequest,
        CancellationToken ct = default);

    [Get("/version/{versionId}/unresolvedIssueCount")]
    Task<ApiResponse<VersionGetUnresolvedIssuesCountResponse>> GetUnresolvedIssuesCountAsync(
        long versionId,
        CancellationToken ct = default);
}