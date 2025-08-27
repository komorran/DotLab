using DotLab.Jira.Models.Issues;
using Refit;

namespace DotLab.Jira.Clients;

public interface IIssuesClient
{
    /// <summary>
    /// Retrieves details of a specific issue given its key.
    /// </summary>
    /// <param name="issueKey">The key of the issue to retrieve.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the issue details as an <see cref="IssueResponse"/>.</returns>
    [Get("/issue/{issueKey}")]
    public Task<IssueResponse> GetIssue(string issueKey);

    /// <summary>
    /// Retrieves the available transitions for a specific issue.
    /// </summary>
    /// <param name="issueKey">The key of the issue for which to retrieve transitions.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the available transitions as a <see cref="TransitionResponse"/>.</returns>
    [Get("/issue/{issueKey}/transitions?expand=transitions.fields")]
    Task<TransitionResponse> GetTransitions(string issueKey);

    /// <summary>
    /// Executes a transition for a specified issue based on the given transition request.
    /// </summary>
    /// <param name="issueKey">The key of the issue to transition.</param>
    /// <param name="transitionRequest">The details of the transition, including the transition ID and optional fields or updates.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains an API response indicating the success or failure of the operation.</returns>
    [Post("/issue/{issueKey}/transitions")]
    Task<ApiResponse<string>> DoTransition(
        string issueKey,
        [Body] TransitionRequest transitionRequest);
}