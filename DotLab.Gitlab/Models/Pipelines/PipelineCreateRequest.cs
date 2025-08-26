using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public record PipelineCreateRequest(
     
     [property: JsonPropertyName("variables")]
     List<PipelineVariable> Variables
);

public sealed record PipelineVariable(
     
     [property: JsonPropertyName("key")]
     string Key,
     
     [property: JsonPropertyName("value")]
     string Value)
{
     
     [JsonPropertyName("variable_type")]
     public PipelineVariableType? VariableType { get; init; }
}

public enum PipelineVariableType
{
     [EnumMember(Value = "env_var")] 
     EnvVar,
     
     [EnumMember(Value = "file")]   
     File
}
