using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public sealed record PipelineCreateRequest
{
     [JsonPropertyName("variables")]
     public required List<PipelineVariable> Variables { get; init; }
}