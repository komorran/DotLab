using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostMetadata
{
    [JsonPropertyName("emojis")]
    public List<PostEmoji>? Emojis { get; set; }

    [JsonPropertyName("reactions")]   
    public List<PostReaction>? Reactions { get; set; }
}