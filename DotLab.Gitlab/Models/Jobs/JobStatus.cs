using System.Runtime.Serialization;

namespace DotLab.Gitlab.Models.Jobs;

public enum JobStatus
{
    [EnumMember(Value = "pending")]
    Pending,
    
    [EnumMember(Value = "running")]
    Running,
    
    [EnumMember(Value = "success")]
    Success,
    
    [EnumMember(Value = "failed")]
    Failed,
    
    [EnumMember(Value = "canceled")]
    Canceled,
    
    [EnumMember(Value = "skipped")]
    Skipped,
    
    [EnumMember(Value = "manual")]
    Manual,
    
    [EnumMember(Value = "scheduled")]
    Scheduled
}