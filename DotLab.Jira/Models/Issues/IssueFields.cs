using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Issues;

public class IssueFields
{
    [JsonPropertyName("fixVersions")]
    public List<IssueFixVersion> FixVersions { get; init; } = [];
}