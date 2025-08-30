using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record TransitionResponse
{
    [JsonPropertyName("transitions")]
    public required List<Transition> Transitions { get; init; }
}