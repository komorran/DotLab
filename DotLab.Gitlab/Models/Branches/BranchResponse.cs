using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Branches;

public record BranchResponse(
    [property: JsonPropertyName("name")] 
    string Name,
    
    [property: JsonPropertyName("merged")] 
    bool Merged,
    
    [property: JsonPropertyName("protected")]
    bool Protected,
    
    [property: JsonPropertyName("default")]
    bool Default
);