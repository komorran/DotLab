using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostEmoji
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }
}