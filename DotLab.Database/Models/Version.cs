using System.Security.AccessControl;
using DotLab.Database.Models.Releases;

namespace DotLab.Database.Models;

public sealed class Version
{
    public int Id { get; init; }

    public required string Name { get; init; }

    public string? JiraVersionId { get; set; }
    
    public int ProjectId { get; init; }

    public required Project Project { get; set; }

    public bool IsReleased { get; init; }

    public ICollection<Release> Releases { get; set; } = new List<Release>();
}