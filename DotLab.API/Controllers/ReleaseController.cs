using Microsoft.AspNetCore.Mvc;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]/releases")]
public class ReleaseController : ControllerBase
{
    [HttpPost("/startRelease")]
    public IActionResult StartRelease()
    {
        return Ok("Release Started");
    }

    [HttpGet("/getRelease")]
    public IActionResult GetRelease(string releaseId)
    {
        return Ok($"Release {releaseId} is ready");
    }
}