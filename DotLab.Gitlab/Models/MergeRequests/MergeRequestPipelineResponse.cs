using System.Text.Json.Serialization;
using DotLab.Gitlab.Models.Pipelines;

namespace DotLab.Gitlab.Models.MergeRequests;

public sealed record MergeRequestPipelineResponse
{
    [JsonPropertyName("id")]
    public required long Id { get; set; }

    [JsonPropertyName("sha")]
    public required string Sha { get; set; }

    [JsonPropertyName("ref")]
    public required string Ref { get; set; }

    [JsonPropertyName("status")]   
    public required PipelineStatus Status { get; set; }
}