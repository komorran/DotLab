using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public sealed record IssueSearchResponse
{
    [JsonPropertyName("issues")]
    public List<IssueResponse> Issues { get; init; } = [];
}