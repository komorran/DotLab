using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public record VersionResponse(
    
    [property: JsonPropertyName("archived")]
    bool Archived,
    
    [property: JsonPropertyName("description")]
    string Description,
    
    [property: JsonPropertyName("id")]
    string Id,
    
    [property: JsonPropertyName("name")]
    string Name,
    
    [property: JsonPropertyName("project")]
    string Project,
    
    [property: JsonPropertyName("projectId")]
    long ProjectId,
    
    [property: JsonPropertyName("releaseDate")]
    DateOnly ReleaseDate,
    
    [property: JsonPropertyName("released")]
    bool Released,
    
    [property: JsonPropertyName("self")]
    string Self
);