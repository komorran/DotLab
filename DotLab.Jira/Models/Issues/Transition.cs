using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record Transition(
    
    [property: JsonPropertyName("id")]
    string Id,
    
    [property: JsonPropertyName("name")] 
    string Name,
    
    [property: JsonPropertyName("to")] 
    IssueStatus To
);