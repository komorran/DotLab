using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public sealed record VersionGetUnresolvedIssuesCountResponse
{
    [JsonPropertyName("issuesCount")]
    public int IssuesCount { get; init; }

    [JsonPropertyName("unresolvedIssuesCount")]
    public int UnresolvedIssuesCount { get; init; }

    [JsonPropertyName("self")]
    public required string Self { get; init; }
}