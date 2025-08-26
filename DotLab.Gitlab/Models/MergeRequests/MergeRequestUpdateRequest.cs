using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public record MergeRequestUpdateRequest(
    
    [property: JsonPropertyName("state_event")]
    MergeRequestStateEvent? StateEvent
);

public enum MergeRequestStateEvent
{
    [EnumMember(Value = "close")]  
    Close,
    
    [EnumMember(Value = "reopen")] 
    Reopen
}