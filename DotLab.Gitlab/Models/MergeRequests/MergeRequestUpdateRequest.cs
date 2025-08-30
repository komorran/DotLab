using System.Text.Json.Serialization;

namespace DotLab.Gitlab.Models.MergeRequests;

public sealed record MergeRequestUpdateRequest
{
    [JsonPropertyName("state_event")]
    public MergeRequestStateEvent? StateEvent { get; init; }
}