using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public sealed record MergeRequestCreateResponse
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
}