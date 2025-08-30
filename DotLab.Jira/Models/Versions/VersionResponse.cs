using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public sealed record VersionResponse
{
    [JsonPropertyName("archived")]
    public bool Archived { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("project")]
    public required string Project { get; init; }

    [JsonPropertyName("projectId")]
    public long ProjectId { get; init; }

    [JsonPropertyName("releaseDate")]
    public DateOnly ReleaseDate { get; init; }

    [JsonPropertyName("released")]
    public bool Released { get; init; }

    [JsonPropertyName("self")]
    public required string Self { get; init; }
}