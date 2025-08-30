using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public record VersionRemoveAndReplaceRequest(
    
    [property: JsonPropertyName("customFieldReplacementList")]
    CustomFieldReplacementList? CustomFieldReplacementList,
    
    [property: JsonPropertyName("moveAffectedIssuesTo")]
    long? MoveAffectedIssuesTo,
    
    [property: JsonPropertyName("moveFixIssuesTo")]
    long? MoveFixIssuesTo
);