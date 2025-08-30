using System.Runtime.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public enum PipelineVariableType
{
    [EnumMember(Value = "env_var")] 
    EnvVar,
     
    [EnumMember(Value = "file")]   
    File
}