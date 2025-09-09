using System.ComponentModel.DataAnnotations;

namespace DotLab.UI.Models;

public class ProjectFormModel
{
    [Required]
    public string Name { get; set; } = "";
    
    [Required]
    public int JiraProjectId { get; set; }
    
    [Required]
    public string JiraComponentName { get; set; } = "";
    
    [Required]
    public int GitlabRepositoryId { get; set; }
    
    public string GitProjectUrl { get; set; } = "";
    
    [Required]
    public string NotificationsChannelId { get; set; } = "";
    
    [Required]
    public ProjectWorkflowFormModel Workflow { get; set; } = new();
}

public class ProjectWorkflowFormModel
{
    [Required]
    public string ReadyToReleaseStatusName { get; set; } = "";
    
    [Required]
    public string ReadyToReleaseTransitionId { get; set; } = "";
    
    [Required]
    public string FinalStatusName { get; set; } = "";
    
    [Required]
    public string FinalTransitionId { get; set; } = "";
}