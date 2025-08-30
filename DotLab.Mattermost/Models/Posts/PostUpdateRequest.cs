using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostUpdateRequest
{
    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonPropertyName("is_pinned")]
    public required bool IsPinned { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("has_reactions")]
    public required bool HasReactions { get; set; }
}