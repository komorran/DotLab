using System.Text.Json.Serialization;
using DotLab.Database.Models.Releases;

namespace DotLab.API.Models.Releases;

public class ReleaseResponseDto
{
    [JsonPropertyName("id")]
    public Guid Id { get; init; }

    [JsonPropertyName("version_id")]
    public int VersionId { get; init; }

    [JsonPropertyName("created")]
    public DateTimeOffset Created { get; init; }

    [JsonPropertyName("planned_start")]
    public DateTimeOffset PlannedStart { get; init; }

    [JsonPropertyName("deadline")]
    public DateTimeOffset Deadline { get; init; }

    [JsonPropertyName("end")]
    public DateTimeOffset? End { get; init; }

    [JsonPropertyName("current_step")]
    public ReleaseSteps CurrentStep { get; init; }

    [JsonPropertyName("status")]
    public ReleaseStatus Status { get; init; }

    [JsonPropertyName("release_thread_id")]
    public string? ReleaseThreadId { get; init; }

    [JsonPropertyName("merge_request_id")]
    public int? MergeRequestId { get; init; }

    [JsonPropertyName("tasks")]
    public List<ReleaseTaskResponseDto> Tasks { get; set; } = [];
}