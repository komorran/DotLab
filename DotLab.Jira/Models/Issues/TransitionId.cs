using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record TransitionId(
    
    [property: JsonPropertyName("id")]
    string Id
);