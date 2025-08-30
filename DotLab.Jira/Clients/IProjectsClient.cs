using DotLab.Jira.Models.Projects;
using Refit;

namespace DotLab.Jira.Clients;

public interface IProjectsClient
{
    /// <summary>
    /// Retrieves all statuses for a specific project by project ID or key.
    /// </summary>
    /// <param name="projectIdOrKey">The unique identifier or key of the project.</param>
    /// <returns>A task representing the asynchronous operation, containing a <see cref="ProjectGetStatusesResponse"/> with the project's statuses.</returns>
    [Get("/project/{projectIdOrKey}/statuses")]
    Task<ProjectGetStatusesResponse> GetAllProjectStatuses(string projectIdOrKey);
}