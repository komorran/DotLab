using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public record MergeRequestResponse(
    
    [property: JsonPropertyName("id")]
    long Id,
    
    [property: JsonPropertyName("state")]
    string State,
    
    [property: JsonPropertyName("title")]
    string Title,
    
    [property: JsonPropertyName("source_branch")]
    string SourceBranch,
    
    [property: JsonPropertyName("target_branch")]
    string TargetBranch
);