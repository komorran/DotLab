namespace DotLab.Database.Models;

public sealed class ProjectWorkflow
{
    public int Id { get; init; }
    
    public required string ReadyToReleaseStatusName { get; init; }

    public required string ReadyToReleaseStatusId { get; init; }
    
    public required string FinalStatusName { get; init; }

    public required string FinalStatusId { get; init; }

    public int ProjectId { get; init; }
    public Project Project { get; set; } = null!;
}