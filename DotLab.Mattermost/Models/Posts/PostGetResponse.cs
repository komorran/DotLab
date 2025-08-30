using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostGetResponse
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("channel_id")]
    public required string ChannelId { get; init; }

    [JsonPropertyName("root_id")]
    public required string RootId { get; init; }

    [JsonPropertyName("original_id")]
    public required string OriginalId { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }

    [JsonPropertyName("metadata")]
    public PostMetadata? Metadata { get; init; }
}