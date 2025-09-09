using AutoMapper;
using AutoMapper.QueryableExtensions;
using DotLab.API.Models.Releases;
using DotLab.API.Utils;
using DotLab.Database;
using DotLab.Database.Models.Releases;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]s")]
public class ReleaseController(AppDbContext dbContext, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ReleaseResponseDto>>> GetAllReleases([FromQuery] int? projectId, CancellationToken ct)
    {
        var query = dbContext.Releases
            .Include(x => x.Tasks)
            .Include(x => x.Version)
            .AsQueryable();

        if (projectId.HasValue)
        {
            query = query.Where(r => r.Version.ProjectId == projectId.Value);
        }

        return await query
            .ProjectTo<ReleaseResponseDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct);
    }
    
    [HttpGet("{id}", Name = "GetReleaseById")]
    public async Task<ActionResult<ReleaseResponseDto>> GetById(Guid id, CancellationToken ct)
        => await dbContext.Releases
            .Include(x => x.Tasks)
            .Where(p => p.Id == id)
            .ProjectTo<ReleaseResponseDto>(mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(ct) is { } dto
            ? dto
            : NotFound();
    
    [HttpPost]
    [ProducesResponseType(typeof(ReleaseResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReleaseResponseDto>> CreateRelease([FromBody] ReleaseCreateDto release,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var releaseEntity = mapper.Map<Release>(release);
        dbContext.Releases.Add(releaseEntity);
        
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ValidationUtils.IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Release already exists"));
        }

        var response = mapper.Map<ReleaseResponseDto>(releaseEntity);
        return CreatedAtRoute(
            "GetReleaseById", 
            new { id = releaseEntity.Id }, 
            response);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ReleaseResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReleaseResponseDto>> UpdateRelease(Guid id, [FromBody] ReleaseUpdateDto release,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var existingRelease = await dbContext.Releases
            .Include(x => x.Tasks)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (existingRelease == null)
        {
            return NotFound();
        }

        mapper.Map(release, existingRelease);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ValidationUtils.IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Release with this configuration already exists"));
        }

        var response = mapper.Map<ReleaseResponseDto>(existingRelease);
        return Ok(response);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRelease(Guid id, CancellationToken ct)
    {
        var existingRelease = await dbContext.Releases.FindAsync([id], ct);

        if (existingRelease == null)
        {
            return NotFound();
        }

        dbContext.Releases.Remove(existingRelease);
        await dbContext.SaveChangesAsync(ct);

        return NoContent();
    }
}