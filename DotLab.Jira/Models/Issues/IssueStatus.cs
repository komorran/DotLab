using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record IssueStatus(
    
    [property: JsonPropertyName("id")] 
    string Id,
    
    [property: JsonPropertyName("name")] 
    string Name
);