using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public record IssueResponse(
    
    [property: JsonPropertyName("id")]
    string Id,
    
    [property: JsonPropertyName("key")]
    string Key
);