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
    public async Task<ActionResult<List<ReleaseResponseDto>>> GetAllReleases(CancellationToken ct)
        => await dbContext.Releases
            .Include(x => x.Tasks)
            .ProjectTo<ReleaseResponseDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct);
    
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
}