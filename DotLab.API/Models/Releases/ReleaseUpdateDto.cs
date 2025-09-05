using System.Text.Json.Serialization;

namespace DotLab.API.Models.Releases;

public class ReleaseUpdateDto
{
    [JsonPropertyName("version_id")]
    public int VersionId { get; init; }

    [JsonPropertyName("planned_start")]
    public DateTimeOffset PlannedStart { get; init; }

    [JsonPropertyName("deadline")]
    public DateTimeOffset Deadline { get; init; }

    [JsonPropertyName("end")]
    public DateTimeOffset? End { get; init; }
}