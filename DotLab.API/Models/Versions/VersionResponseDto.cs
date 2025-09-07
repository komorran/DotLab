using System.Text.Json.Serialization;

namespace DotLab.API.Models.Versions;

public class VersionResponseDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }
    
    [JsonPropertyName("project_id")]
    public int ProjectId { get; init; }

    [JsonPropertyName("released")]
    public bool IsReleased { get; init; }
}