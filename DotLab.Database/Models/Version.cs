using DotLab.Database.Models.Releases;

namespace DotLab.Database.Models;

public class Version
{
    public int Id { get; init; }

    public required string Name { get; init; }
    
    public int ProjectId { get; init; }

    public required Project Project { get; init; }

    public bool IsReleased { get; init; }

    public ICollection<Release> Releases { get; init; } = new List<Release>();
}