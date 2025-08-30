using DotLab.Gitlab.Models.Branches;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IBranchesClient
{
    [Get("/projects/{projectId}/repository/branches/{branchName}")]
    public Task<BranchResponse> GetBranchAsync(
        long projectId,
        string branchName,
        CancellationToken ct = default);
    
    [Get("/projects/{projectId}/repository/branches")]
    public Task<List<BranchResponse>> ListBranchesAsync(
        long projectId, 
        CancellationToken ct = default);
    
    [Post("projects/{projectId}/repository/branches")]
    public Task<BranchResponse> CreateBranchAsync(
        long projectId,
        [AliasAs("branch")] string branchName,
        [AliasAs("ref")] string @ref,
        CancellationToken ct = default);

    
    [Delete("/projects/{projectId}/repository/branches/{branchName}")]
    public Task DeleteBranchAsync(
        long projectId, 
        string branchName,
        CancellationToken ct = default);
}