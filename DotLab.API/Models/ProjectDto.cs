using System.Text.Json.Serialization;

namespace DotLab.API.Models;

public sealed class ProjectDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
    
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("jira_project_id")]
    public int JiraProjectId { get; init; }
    
    [JsonPropertyName("jira_component_name")]
    public required string JiraComponentName { get; init; }

    [JsonPropertyName("gitlab_repository_id")]
    public int GitlabRepositoryId { get; init; }

    [JsonPropertyName("notifications_channel_id")]
    public required string NotificationsChannelId { get; init; }
}