using System.Text.Json.Serialization;
using DotLab.Gitlab.Models.Pipelines;

namespace DotLab.Gitlab.Models.MergeRequests;

public sealed record MergeRequestResponse
{
    [JsonPropertyName("id")] 
    public long Id { get; init; }
    
    [JsonPropertyName("iid")]
    public long InternalId { get; init; }
    
    [JsonPropertyName("state")] 
    public required string State { get; init; }
    
    [JsonPropertyName("title")] 
    public required string Title { get; init; }
    
    [JsonPropertyName("source_branch")]
    public required string SourceBranch { get; init; }

    [JsonPropertyName("target_branch")]
    public required string TargetBranch { get; init; }

    [JsonPropertyName("head_pipeline")]
    public required PipelineResponse HeadPipeline { get; init; }
}