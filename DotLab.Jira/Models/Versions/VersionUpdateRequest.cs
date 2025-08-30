using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public record VersionUpdateRequest(
    
    [property: JsonPropertyName("archived")]
    bool Archived,
    
    [property: JsonPropertyName("description")]
    string Description,
    
    [property: JsonPropertyName("name")] 
    string Name,
    
    [property: JsonPropertyName("overdue")]
    bool Overdue,
    
    [property: JsonPropertyName("projectId")]
    long ProjectId,
    
    [property: JsonPropertyName("releaseDate")]
    DateOnly ReleaseDate,
    
    [property: JsonPropertyName("released")]
    bool Released
);