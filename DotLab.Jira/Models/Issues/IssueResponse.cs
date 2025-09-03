using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record IssueResponse
{
    [JsonPropertyName("id")] 
    public required string Id { get; init; }
    
    [JsonPropertyName("key")]
    public required string Key { get; init; }

    [JsonPropertyName("self")]
    public required string Self { get; init; }
}