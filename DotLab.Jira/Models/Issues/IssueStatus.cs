using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record IssueStatus
{
    [JsonPropertyName("id")] 
    public required string Id { get; init; }
    
    [JsonPropertyName("name")] 
    public required string Name { get; init; }
}