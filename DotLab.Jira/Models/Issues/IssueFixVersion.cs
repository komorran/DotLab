using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record IssueFixVersion
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }
}