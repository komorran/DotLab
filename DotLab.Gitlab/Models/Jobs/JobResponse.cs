using System.Text.Json.Serialization;
using DotLab.Gitlab.Models.Pipelines;

namespace DotLab.Gitlab.Models.Jobs;

public record JobResponse(
    
    [property: JsonPropertyName("id")] 
    long Id,
    
    [property: JsonPropertyName("source")] 
    string Source,
    
    [property: JsonPropertyName("name")] 
    string Name,
    
    [property: JsonPropertyName("ref")] 
    string Ref,
    
    [property: JsonPropertyName("stage")] 
    string Stage,
    
    [property: JsonPropertyName("status")] 
    JobStatus Status,
    
    [property: JsonPropertyName("pipeline")]
    JobPipeline Pipeline
);

public record JobPipeline(
    
    [property: JsonPropertyName("id")]
    long Id,

    [property: JsonPropertyName("ref")]
    string Ref,
    
    [property: JsonPropertyName("status")]
    PipelineStatus Status
);