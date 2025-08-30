using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Projects;

public sealed record ProjectStatus
{
    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("self")]
    public required string Self { get; init; }
}