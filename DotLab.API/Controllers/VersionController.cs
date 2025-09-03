using AutoMapper;
using AutoMapper.QueryableExtensions;
using DotLab.API.Models.Versions;
using DotLab.API.Utils;
using DotLab.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Version = DotLab.Database.Models.Version;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]s")]
public class VersionController(AppDbContext dbContext, IMapper mapper) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<VersionResponseDto>>> GetAllVersions(CancellationToken ct)
        => await dbContext.Versions
            .ProjectTo<VersionResponseDto>(mapper.ConfigurationProvider)
            .ToListAsync(ct);
    
    [HttpGet("{id}", Name = "GetVersionById")]
    public async Task<ActionResult<VersionResponseDto>> GetById(int id, CancellationToken ct)
        => await dbContext.Versions
            .Where(p => p.Id == id)
            .ProjectTo<VersionResponseDto>(mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(ct) is { } dto
            ? dto
            : NotFound();
    
    [HttpPost]
    [ProducesResponseType(typeof(VersionResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VersionResponseDto>> CreateVersion([FromBody] VersionCreateDto version,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var versionEntity = mapper.Map<Version>(version);
        dbContext.Versions.Add(versionEntity);

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ValidationUtils.IsUniqueViolation(ex))
        {
            return Conflict(Problem(title: "Version already exists"));
        }

        var response = mapper.Map<VersionResponseDto>(versionEntity);
        return CreatedAtRoute(
            "GetVersionById", 
            new { id = versionEntity.Id }, 
            response);
    }
}