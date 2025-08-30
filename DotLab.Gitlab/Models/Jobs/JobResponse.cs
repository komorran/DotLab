using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Jobs;

public sealed record JobResponse
{
    [JsonPropertyName("id")] 
    public long Id { get; init; }
    
    [JsonPropertyName("source")] 
    public required string Source { get; init; }
    
    [JsonPropertyName("name")] 
    public required string Name { get; init; }
    
    [JsonPropertyName("ref")] 
    public required string Ref { get; init; }
    
    [JsonPropertyName("stage")] 
    public required string Stage { get; init; }
    
    [JsonPropertyName("status")]
    public JobStatus Status { get; init; }

    [JsonPropertyName("pipeline")]
    public required JobPipeline Pipeline { get; init; }
}