using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Projects;

public record ProjectStatus(
    
    [property: JsonPropertyName("description")]
    string Description,
    
    [property: JsonPropertyName("id")]
    string Id,
    
    [property: JsonPropertyName("name")]
    string Name,
    
    [property: JsonPropertyName("self")]
    string Self
);