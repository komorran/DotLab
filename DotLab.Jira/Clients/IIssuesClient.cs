using DotLab.Jira.Models.Issues;
using Refit;

namespace DotLab.Jira.Clients;

public interface IIssuesClient
{
    [Get("/issue/{issueKey}")]
    public Task<ApiResponse<IssueResponse>> GetIssueAsync(
        string issueKey,
        CancellationToken ct = default);

    [Get("/issue/{issueKey}/transitions?expand=transitions.fields")]
    Task<ApiResponse<TransitionResponse>> GetTransitionsAsync(
        string issueKey,
        CancellationToken ct = default);

    [Post("/issue/{issueKey}/transitions")]
    Task<ApiResponse<string>> DoTransitionAsync(
        string issueKey,
        [Body] TransitionRequest transitionRequest,
        CancellationToken ct = default);

    [Get("/search")]
    Task<ApiResponse<List<IssueResponse>>> SearchAsync(
        [AliasAs("jql")] string jql, 
        CancellationToken ct = default);
}