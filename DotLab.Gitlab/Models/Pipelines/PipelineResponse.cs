using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public sealed record PipelineResponse
{
    [JsonPropertyName("id")] 
    public long Id { get; init; }
    
    [JsonPropertyName("status")] 
    public PipelineStatus Status { get; init; }
    
    [JsonPropertyName("ref")] 
    public required string Ref { get; init; }
}