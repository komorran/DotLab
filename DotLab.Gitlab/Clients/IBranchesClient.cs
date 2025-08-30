using DotLab.Gitlab.Models.Branches;
using Refit;

namespace DotLab.Gitlab.Clients;

public interface IBranchesClient
{
    /// <summary>
    /// Retrieves details of a specific branch in a project by its name.
    /// </summary>
    /// <param name="projectId">The unique identifier of the project.</param>
    /// <param name="branchName">The name of the branch to retrieve details for.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the details of the branch as a <see cref="BranchResponse"/> object.</returns>
    [Get("/projects/{projectId}/repository/branches/{branchName}")]
    public Task<BranchResponse> GetBranch(long projectId, string branchName);

    /// <summary>
    /// Retrieves a list of all branches within a specific project.
    /// </summary>
    /// <param name="projectId">The unique identifier of the project.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of branches as <see cref="BranchResponse"/> objects.</returns>
    [Get("/projects/{projectId}/repository/branches")]
    public Task<List<BranchResponse>> ListBranches(long projectId);

    /// <summary>
    /// Creates a new branch in the specified project.
    /// </summary>
    /// <param name="projectId">The unique identifier of the project where the branch will be created.</param>
    /// <param name="branchName">The name of the branch to create.</param>
    /// <param name="ref">The branch or commit SHA that the new branch will be created from.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains details of the newly created branch as a <see cref="BranchResponse"/> object.</returns>
    [Post("projects/{projectId}/repository/branches")]
    public Task<BranchResponse> CreateBranch(
        long projectId,
        [AliasAs("branch")] string branchName,
        [AliasAs("ref")] string @ref);

    /// <summary>
    /// Deletes a specific branch from a project by its name.
    /// </summary>
    /// <param name="projectId">The unique identifier of the project.</param>
    /// <param name="branchName">The name of the branch to delete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [Delete("/projects/{projectId}/repository/branches/{branchName}")]
    public Task DeleteBranch(long projectId, string branchName);
}