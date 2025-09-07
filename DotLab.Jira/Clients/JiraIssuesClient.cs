using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Jira.Models.Issues;
using DotLab.Jira.Refit;

namespace DotLab.Jira.Clients;

public sealed class JiraIssuesClient(IIssuesClient api) : IntegrationService
{
    public async Task<IssueResponse?> GetIssueAsync(string issueKey, CancellationToken ct = default)
    {
        var resp = await api.GetIssueAsync(issueKey, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to get issue {issueKey}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET issue {issueKey}");
        return resp.Content!;
    }

    public async Task<TransitionResponse> GetTransitionsAsync(string issueKey, CancellationToken ct = default)
    {
        var resp = await api.GetTransitionsAsync(issueKey, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Issue {issueKey} not found. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to get transitions for {issueKey}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET transitions for {issueKey}");
        return resp.Content!;
    }

    public async Task<bool> DoTransitionAsync(string issueKey, TransitionRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.DoTransitionAsync(issueKey, request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpBadRequestException($"Invalid transition for {issueKey}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to transition {issueKey}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Issue {issueKey} not found. {ErrorText(resp)}");
        }

        if (resp.IsSuccessStatusCode)
        {
            return true;
        }

        EnsureSuccessOrThrow(resp, $"TRANSITION issue {issueKey}");
        return true;
    }

    public async Task<IssueSearchResponse> SearchAsync(string jql, CancellationToken ct = default)
    {
        var resp = await api.SearchAsync(jql, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpBadRequestException($"Invalid JQL. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to search issues. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Resource for search not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"SEARCH issues");
        return resp.Content!;
    }

    public async Task<IssueResponse> EditIssueAsync(string issueKey, IssueEditRequest issueEditRequest, CancellationToken ct = default)
    {
        var resp = await api.EditIssueAsync(issueKey, issueEditRequest, ct);
        
        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new HttpBadRequestException($"Invalid edit request. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to edit issues. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Issue {issueKey} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"EDIT issue");
        return resp.Content!;
    }
}