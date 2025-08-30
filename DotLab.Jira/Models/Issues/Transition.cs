using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record Transition
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("to")]
    public required IssueStatus To { get; init; }
}