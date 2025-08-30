using Microsoft.AspNetCore.Mvc;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]/release")]
public class ReleaseController : ControllerBase
{
    [HttpPost("/startRelease")]
    public IActionResult GetMergeRequest()
    {
        return Ok("Release Started");
    }

    [HttpGet("/getRelease")]
    public IActionResult GetRelease(string releaseId)
    {
        return Ok($"Release {releaseId} is ready");
    }
}