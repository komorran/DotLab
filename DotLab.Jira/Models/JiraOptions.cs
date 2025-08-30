namespace DotLab.Jira.Models;

public sealed record JiraOptions
{
    public required string BaseUrl { get; init; }

    public required string PersonalAccessToken { get; init; }
}