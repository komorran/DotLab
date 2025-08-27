using DotLab.Jira.Clients;
using DotLab.Jira.Models.Issues;
using Microsoft.AspNetCore.Mvc;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]")]
public class JiraController(IIssuesClient issuesClient) : ControllerBase
{
    [HttpGet("/getIssue")]
    public async Task<IssueResponse> GetIssue()
    {
        return await issuesClient.GetIssue("TEST-2");
    }
}