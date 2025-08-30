using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record TransitionId
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }
}