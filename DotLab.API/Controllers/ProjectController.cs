using DotLab.API.Models;
using DotLab.Database;
using DotLab.Database.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]/projects")]
public class ProjectController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet("{id}", Name = "GetProjectById")]
    public async Task<ActionResult<ProjectDto>> GetById(int id, CancellationToken ct)
        => await dbContext.Projects.Where(p => p.Id == id)
            .Select(p => new ProjectDto
            {
                Id = p.Id,
                Name = p.Name,
                JiraComponentName = p.JiraComponentName,
                NotificationsChannelId = p.NotificationsChannelId,
                GitlabRepositoryId = p.GitlabRepositoryId,
                JiraProjectId = p.JiraProjectId,
            })
            .SingleOrDefaultAsync(ct) is { } dto
            ? dto
            : NotFound();

    [HttpPost("/createProject")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Project>> CreateProject([FromBody] ProjectDto project, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var entity = new Project
        {
            Name = project.Name,
            JiraComponentName = project.JiraComponentName,
            NotificationsChannelId = project.NotificationsChannelId,
            GitlabRepositoryId = project.GitlabRepositoryId,
            JiraProjectId = project.JiraProjectId
        };

        dbContext.Projects.Add(entity);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Project already exists"));
        }

        var dto = new ProjectDto
        {
            Id = entity.Id,
            Name = entity.Name,
            JiraComponentName = entity.JiraComponentName,
            NotificationsChannelId = entity.NotificationsChannelId,
            GitlabRepositoryId = entity.GitlabRepositoryId,
            JiraProjectId = entity.JiraProjectId,
        };

        return CreatedAtRoute("GetProjectById", new { id = entity.Id }, dto);
    }


    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true;
}