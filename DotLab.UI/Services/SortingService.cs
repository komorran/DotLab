using System.Reflection;

namespace DotLab.UI.Services;

public static class SortingService
{
    public static List<T> ApplySort<T>(List<T> items, string? sortColumn, bool sortAscending)
    {
        if (string.IsNullOrEmpty(sortColumn) || !items.Any())
            return items;

        var property = typeof(T).GetProperty(sortColumn, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
        if (property == null)
            return items;

        return sortAscending
            ? items.OrderBy(item => property.GetValue(item)).ToList()
            : items.OrderByDescending(item => property.GetValue(item)).ToList();
    }
}