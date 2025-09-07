using DotLab.Jira.Models.Projects;
using Refit;

namespace DotLab.Jira.Refit;

public interface IProjectsClient
{
    [Get("/project/{projectIdOrKey}/statuses")]
    Task<ApiResponse<ProjectGetStatusesResponse>> GetAllProjectStatusesAsync(
        string projectIdOrKey,
        CancellationToken ct = default);
}