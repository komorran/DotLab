using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public sealed record CustomFieldReplacementList
{
    [JsonPropertyName("customFieldId")]
    public long CustomFieldId { get; init; }

    [JsonPropertyName("moveTo")]
    public long MoveTo { get; init; }
}