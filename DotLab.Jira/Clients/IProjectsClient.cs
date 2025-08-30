using DotLab.Jira.Models.Projects;
using Refit;

namespace DotLab.Jira.Clients;

public interface IProjectsClient
{
    [Get("/project/{projectIdOrKey}/statuses")]
    Task<ProjectGetStatusesResponse> GetAllProjectStatusesAsync(
        string projectIdOrKey,
        CancellationToken ct = default);
}