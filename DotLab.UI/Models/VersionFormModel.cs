using System.ComponentModel.DataAnnotations;

namespace DotLab.UI.Models;

public class VersionFormModel
{
    [Required]
    public string Name { get; set; } = "";
    
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a project")]
    public int ProjectId { get; set; }
    
    public bool IsReleased { get; set; } = false;
}