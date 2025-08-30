using System.Runtime.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public enum MergeRequestStateEvent
{
    [EnumMember(Value = "close")]  
    Close,
    
    [EnumMember(Value = "reopen")] 
    Reopen
}