using System.ComponentModel.DataAnnotations;

namespace DotLab.UI.Models;

public class ReleaseFormModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a project")]
    public int ProjectId { get; set; }
    
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a version")]
    public int VersionId { get; set; }
    
    // Separate date and time properties for UI binding
    [Required]
    public DateOnly PlannedStartDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    
    private string _plannedStartTimeString = DateTime.Now.ToString("HH:mm");
    public string PlannedStartTimeString 
    { 
        get => _plannedStartTimeString; 
        set => _plannedStartTimeString = value ?? "00:00"; 
    }
    
    [Required]
    public DateOnly DeadlineDate { get; set; } = DateOnly.FromDateTime(DateTime.Now.AddDays(7));
    
    private string _deadlineTimeString = DateTime.Now.AddDays(7).ToString("HH:mm");
    public string DeadlineTimeString 
    { 
        get => _deadlineTimeString; 
        set => _deadlineTimeString = value ?? "00:00"; 
    }
    
    public DateOnly? EndDate { get; set; }
    
    private string? _endTimeString;
    public string? EndTimeString 
    { 
        get => _endTimeString; 
        set => _endTimeString = value; 
    }
    
    // Computed properties for combined DateTime
    public DateTime PlannedStart 
    { 
        get 
        {
            if (TimeOnly.TryParse(PlannedStartTimeString, out var time))
                return PlannedStartDate.ToDateTime(time);
            return PlannedStartDate.ToDateTime(new TimeOnly(0, 0));
        }
        set 
        {
            PlannedStartDate = DateOnly.FromDateTime(value);
            PlannedStartTimeString = value.ToString("HH:mm");
        }
    }
    
    public DateTime Deadline 
    { 
        get 
        {
            if (TimeOnly.TryParse(DeadlineTimeString, out var time))
                return DeadlineDate.ToDateTime(time);
            return DeadlineDate.ToDateTime(new TimeOnly(0, 0));
        }
        set 
        {
            DeadlineDate = DateOnly.FromDateTime(value);
            DeadlineTimeString = value.ToString("HH:mm");
        }
    }
    
    public DateTime? End 
    { 
        get 
        {
            if (EndDate.HasValue && !string.IsNullOrEmpty(EndTimeString) && TimeOnly.TryParse(EndTimeString, out var time))
                return EndDate.Value.ToDateTime(time);
            return null;
        }
        set 
        {
            if (value.HasValue)
            {
                EndDate = DateOnly.FromDateTime(value.Value);
                EndTimeString = value.Value.ToString("HH:mm");
            }
            else
            {
                EndDate = null;
                EndTimeString = null;
            }
        }
    }
}