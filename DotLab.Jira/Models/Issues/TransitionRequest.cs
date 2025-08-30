using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record TransitionRequest
{
    [JsonPropertyName("transition")]
    public required TransitionId Transition { get; init; }

    [JsonPropertyName("fields")]
    public Dictionary<string, object>? Fields { get; set; }

    [JsonPropertyName("update")]
    public Dictionary<string, object>? Update { get; set; }
}