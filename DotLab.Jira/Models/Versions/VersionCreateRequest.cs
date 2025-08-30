using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public sealed record VersionCreateRequest
{
    [JsonPropertyName("archived")]
    public bool Archived { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("projectId")]
    public long ProjectId { get; init; }

    [JsonPropertyName("releaseDate")]
    public DateOnly? ReleaseDate { get; set; }

    [JsonPropertyName("released")]
    public bool Released { get; set; } = false;
}