using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record TransitionResponse(
    
    [property: JsonPropertyName("transitions")]
    List<Transition> Transitions
);