using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostReaction
{
    [JsonPropertyName("user_id")]
    public required string UserId { get; init; }

    [JsonPropertyName("post_id")]
    public required string PostId { get; init; }

    [JsonPropertyName("emoji_name")]
    public required string EmojiName { get; init; }
}