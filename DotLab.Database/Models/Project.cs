namespace DotLab.Database.Models;

public class Project
{
    public int Id { get; init; }

    public required string Name { get; init; }
    
    public int JiraProjectId { get; init; }

    public required string JiraComponentName { get; init; }

    public int GitlabRepositoryId { get; init; }

    public required string NotificationsChannelId { get; init; }

    public ICollection<Version> Versions { get; init; } = new List<Version>();
}