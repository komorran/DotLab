using DotLab.Gitlab.Models.Branches;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IBranchesClient
{
    [Get("/projects/{projectId}/repository/branches/{branchName}")]
    public Task<BranchResponse> GetBranch(long projectId, string branchName);
    
    [Get("/projects/{projectId}/repository/branches")]
    public Task<List<BranchResponse>> ListBranches(long projectId);
    
    [Post("projects/{projectId}/repository/branches")]
    public Task<BranchResponse> CreateBranch(
        long projectId, 
        [AliasAs("branch")] string branchName,
        [AliasAs("ref")] string @ref);
    
    [Delete("/projects/{projectId}/repository/branches/{branchName}")]
    public Task DeleteBranch(long projectId, string branchName);
}