using System.Text.Json.Serialization;

namespace DotLab.API.Models.Projects;

public class ProjectWorkflowResponseDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }
    
    [JsonPropertyName("project_id")]
    public int ProjectId { get; init; }
    
    [JsonPropertyName("ready_to_release_status_name")]
    public required string ReadyToReleaseStatusName { get; init; }

    [JsonPropertyName("ready_to_release_status_id")]
    public required string ReadyToReleaseStatusId { get; init; }
    
    [JsonPropertyName("final_status_name")]
    public required string FinalStatusName { get; init; }

    [JsonPropertyName("final_status_id")]
    public required string FinalStatusId { get; init; }
}