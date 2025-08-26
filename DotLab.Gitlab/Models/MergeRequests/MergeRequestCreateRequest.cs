using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public record MergeRequestCreateRequest(
    
    [property: JsonPropertyName("id")] 
    long ProjectId,
    
    [property: JsonPropertyName("source_branch")]
    string SourceBranch,
    
    [property: JsonPropertyName("target_branch")]
    string TargetBranch,
    
    [property: JsonPropertyName("title")]
    string Title
);