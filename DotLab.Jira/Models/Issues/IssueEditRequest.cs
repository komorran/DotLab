using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record IssueEditRequest
{
    [JsonPropertyName("fields")]
    public required IssueFields Fields { get; init; }
}