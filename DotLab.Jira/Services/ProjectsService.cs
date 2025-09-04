using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Jira.Clients;
using DotLab.Jira.Models.Projects;

namespace DotLab.Jira.Services;

public sealed class ProjectsService(IProjectsClient api) : IntegrationService
{
    public async Task<ProjectGetStatusesResponse> GetAllProjectStatusesAsync(string projectIdOrKey,
        CancellationToken ct = default)
    {
        var resp = await api.GetAllProjectStatusesAsync(projectIdOrKey, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Invalid request for project {projectIdOrKey}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException(
                $"Forbidden to get statuses for project {projectIdOrKey}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Project {projectIdOrKey} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET project statuses for {projectIdOrKey}");
        return resp.Content!;
    }
}