using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public sealed record PipelineVariable
{
    [JsonPropertyName("variable_type")]
    public PipelineVariableType? VariableType { get; init; }

    [JsonPropertyName("key")] 
    public required string Key { get; init; }
    
    [JsonPropertyName("value")] 
    public required string Value { get; init; }
}