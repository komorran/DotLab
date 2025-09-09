using Microsoft.AspNetCore.Components;

namespace DotLab.UI.Components.Shared;

public class DataTableColumn<T>
{
    public string Header { get; set; } = "";
    public RenderFragment<T> Template { get; set; } = _ => builder => { };
    public bool Sortable { get; set; } = false;
    public string SortKey { get; set; } = "";
    public string HeaderClass { get; set; } = "";
    public string CellClass { get; set; } = "";
}