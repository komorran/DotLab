using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public record VersionGetUnresolvedIssuesCountResponse(
    
    [property: JsonPropertyName("issuesCount")]
    int IssuesCount,
    
    [property: JsonPropertyName("unresolvedIssuesCount")]
    int UnresolvedIssuesCount,
    
    [property: JsonPropertyName("self")]
    string Self
);