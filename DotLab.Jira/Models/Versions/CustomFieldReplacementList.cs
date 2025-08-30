using System.Text.Json.Serialization;

namespace DotLab.Jira.Models.Versions;

public record CustomFieldReplacementList(
    
    [property: JsonPropertyName("customFieldId")]
    long CustomFieldId,
    
    [property: JsonPropertyName("moveTo")]
    long MoveTo
);