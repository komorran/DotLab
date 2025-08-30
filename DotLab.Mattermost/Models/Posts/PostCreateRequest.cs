using System.Text.Json.Serialization;

namespace DotLab.Mattermost.Models.Posts;

public sealed record PostCreateRequest
{
    [JsonPropertyName("channel_id")]
    public required string ChannelId { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }
    
    [JsonPropertyName("root_id")]
    public string? RootId { get; set; }

    [JsonPropertyName("file_ids")] 
    public List<string>? FileIds { get; set; }
}