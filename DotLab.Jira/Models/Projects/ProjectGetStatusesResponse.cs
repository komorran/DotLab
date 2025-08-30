using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Projects;

public record ProjectGetStatusesResponse(
    
    [property: JsonPropertyName("id")]
    string Id,
    
    [property: JsonPropertyName("name")]
    string Name,
    
    [property: JsonPropertyName("self")]
    string Self,
    
    [property: JsonPropertyName("statuses")]
    List<ProjectStatus> Statuses,
    
    [property: JsonPropertyName("subtask")]
    bool Subtask
);