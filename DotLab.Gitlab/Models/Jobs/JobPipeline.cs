using System.Text.Json.Serialization;
using DotLab.Gitlab.Models.Pipelines;

namespace DotLab.Gitlab.Models.Jobs;

public sealed record JobPipeline
{
    [JsonPropertyName("id")] 
    public long Id { get; init; }
    
    [JsonPropertyName("ref")] 
    public required string Ref { get; init; }
    
    [JsonPropertyName("status")]
    public PipelineStatus Status { get; init; }
}