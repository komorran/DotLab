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
}