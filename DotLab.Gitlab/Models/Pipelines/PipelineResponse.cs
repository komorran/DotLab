using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public record PipelineResponse(
    
    [property: JsonPropertyName("id")]
    long Id,
    
    [property: JsonPropertyName("status")]
    PipelineStatus Status,
    
    [property: JsonPropertyName("ref")]
    string Ref
);