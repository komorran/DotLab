using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public record PostMetadata
{
    [JsonPropertyName("emojis")]
    public List<PostEmoji>? Emojis { get; set; }

    [JsonPropertyName("reactions")]   
    public List<PostReaction>? Reactions { get; set; }
}