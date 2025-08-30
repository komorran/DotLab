using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using DotLab.Jira.Models.Versions;
using Microsoft.AspNetCore.Mvc;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]/jira")]
public class JiraController(IIssuesClient issuesClient, IVersionsClient versionsClient) : ControllerBase
{
    [HttpGet("/getIssue")]
    public async Task<IssueResponse> GetIssue()
    {
        return await issuesClient.GetIssue("TEST-2");
    }

    [HttpPost("/removeAndSwapVersion")]
    public async Task<IActionResult> RemoveAndSwapVersion()
    {
        var response = await versionsClient.RemoveAndSwapVersion(
            10101, 
            new VersionRemoveAndReplaceRequest(null, null, null));
        
        return response.IsSuccessStatusCode
            ? Ok()
            : BadRequest();
    }
}