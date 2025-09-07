using System.Text.Json.Serialization;

namespace DotLab.API.Models.Releases;

public sealed class ReleaseTaskResponseDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("release_id")]
    public Guid ReleaseId { get; set; }

    [JsonPropertyName("key")]
    public required string Key { get; set; }
}