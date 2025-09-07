namespace DotLab.Database.Models.Releases;

public class ReleaseTask
{
    public int Id { get; init; }
    
    public Guid ReleaseId { get; init; }

    public Release Release { get; init; } = null!;

    public required string Key { get; init; }
}