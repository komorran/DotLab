using DotLab.API.Models.Releases;

namespace DotLab.UI.Services;

public static class DateFilterService
{
    public static bool IsInDateRange(ReleaseResponseDto release, string dateRange) => dateRange switch
    {
        "today" => release.PlannedStart.Date == DateTimeOffset.Now.Date || release.Deadline.Date == DateTimeOffset.Now.Date,
        "week" => IsInCurrentWeek(release.PlannedStart) || IsInCurrentWeek(release.Deadline),
        "month" => release.PlannedStart.Month == DateTimeOffset.Now.Month || release.Deadline.Month == DateTimeOffset.Now.Month,
        "overdue" => release.Deadline < DateTimeOffset.Now && !release.End.HasValue,
        _ => true
    };

    private static bool IsInCurrentWeek(DateTimeOffset date)
    {
        var now = DateTimeOffset.Now;
        var startOfWeek = now.AddDays(-(int)now.DayOfWeek);
        var endOfWeek = startOfWeek.AddDays(7);
        return date >= startOfWeek && date < endOfWeek;
    }
}