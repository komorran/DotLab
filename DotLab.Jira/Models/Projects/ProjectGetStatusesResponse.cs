using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Projects;

public sealed record ProjectGetStatusesResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("self")]
    public required string Self { get; init; }

    [JsonPropertyName("statuses")]
    public required List<ProjectStatus> Statuses { get; init; }

    [JsonPropertyName("subtask")]
    public bool Subtask { get; init; }
}