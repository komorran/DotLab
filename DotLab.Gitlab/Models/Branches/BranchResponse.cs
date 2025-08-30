using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Branches;

public sealed record BranchResponse
{
    [JsonPropertyName("name")] 
    public required string Name { get; init; }
    
    [JsonPropertyName("merged")] 
    public bool Merged { get; init; }

    [JsonPropertyName("protected")]
    public bool Protected { get; init; }

    [JsonPropertyName("default")]
    public bool Default { get; init; }
}