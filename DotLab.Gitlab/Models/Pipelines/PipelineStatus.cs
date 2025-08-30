using System.Runtime.Serialization;

namespace DotLab.Gitlab.Models.Pipelines;

public enum PipelineStatus
{
    [EnumMember(Value = "created")]
    Created,
    
    [EnumMember(Value = "waiting_for_resource")]
    WaitingForResource,
    
    [EnumMember(Value = "preparing")]
    Preparing,
    
    [EnumMember(Value = "pending")]
    Pending,
    
    [EnumMember(Value = "running")]
    Running,
    
    [EnumMember(Value = "success")]
    Success,
    
    [EnumMember(Value = "failed")]
    Failed,
    
    [EnumMember(Value = "skipped")]
    Skipped,
    
    [EnumMember(Value = "canceled")]
    Canceled,
    
    [EnumMember(Value = "manual")]
    Manual,
    
    [EnumMember(Value = "scheduled")]
    Scheduled
}