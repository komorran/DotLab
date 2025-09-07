using AutoMapper;
using AutoMapper.QueryableExtensions;
using DotLab.API.Models.Projects;
using DotLab.API.Utils;
using DotLab.Database;
using DotLab.Database.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]s")]
public class ProjectController(AppDbContext dbContext, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProjectResponseDto>>> GetAllProjects(CancellationToken ct)
        => await dbContext.Projects
            .Include(x => x.Workflow)
            .ProjectTo<ProjectResponseDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct);
    
    [HttpGet("{id}", Name = "GetProjectById")]
    public async Task<ActionResult<ProjectResponseDto>> GetById(int id, CancellationToken ct)
        => await dbContext.Projects
            .Include(x => x.Workflow)
            .Where(p => p.Id == id)
            .ProjectTo<ProjectResponseDto>(mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(ct) is { } dto
            ? dto
            : NotFound();

    [HttpPost]
    [ProducesResponseType(typeof(ProjectResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponseDto>> CreateProject([FromBody] ProjectCreateDto project,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var projectEntity = mapper.Map<Project>(project);
        dbContext.Projects.Add(projectEntity);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ValidationUtils.IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Project already exists"));
        }

        var response = mapper.Map<ProjectResponseDto>(projectEntity);
        return CreatedAtRoute(
            "GetProjectById", 
            new { id = projectEntity.Id }, 
            response);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ProjectResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProjectResponseDto>> UpdateProject(int id, [FromBody] ProjectUpdateDto project,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var existingProject = await dbContext.Projects
            .Include(x => x.Workflow)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (existingProject == null)
        {
            return NotFound();
        }

        mapper.Map(project, existingProject);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ValidationUtils.IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Project with this configuration already exists"));
        }

        var response = mapper.Map<ProjectResponseDto>(existingProject);
        return Ok(response);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(int id, CancellationToken ct)
    {
        var existingProject = await dbContext.Projects.FindAsync([id], ct);

        if (existingProject == null)
        {
            return NotFound();
        }

        dbContext.Projects.Remove(existingProject);
        await dbContext.SaveChangesAsync(ct);

        return NoContent();
    }
}