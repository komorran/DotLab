using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public sealed record VersionRemoveAndReplaceRequest
{
    [JsonPropertyName("customFieldReplacementList")]
    public CustomFieldReplacementList? CustomFieldReplacementList { get; set; }

    [JsonPropertyName("moveAffectedIssuesTo")]
    public long? MoveAffectedIssuesTo { get; set; }

    [JsonPropertyName("moveFixIssuesTo")]
    public long? MoveFixIssuesTo { get; set; }
}