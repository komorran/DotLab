using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record TransitionRequest(

    [property: JsonPropertyName("transition")] 
    TransitionId Transition,
    
    [property: JsonPropertyName("fields")] 
    Dictionary<string, object>? Fields,
    
    [property: JsonPropertyName("update")] 
    Dictionary<string, object>? Update
);