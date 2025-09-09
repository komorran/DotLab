using System.Net.Http.Json;

namespace DotLab.UI.Services;

public abstract class DataServiceBase<TResponseDto, TCreateDto, TUpdateDto>
{
    protected readonly HttpClient Http;
    protected readonly string BaseEndpoint;

    protected DataServiceBase(HttpClient http, string baseEndpoint)
    {
        Http = http;
        BaseEndpoint = baseEndpoint;
    }

    public virtual async Task<List<TResponseDto>> GetAllAsync(string? queryParams = null)
    {
        try
        {
            var url = string.IsNullOrEmpty(queryParams) ? BaseEndpoint : $"{BaseEndpoint}?{queryParams}";
            return await Http.GetFromJsonAsync<List<TResponseDto>>(url) ?? new List<TResponseDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load {BaseEndpoint}: {ex.Message}");
            return new List<TResponseDto>();
        }
    }

    public virtual async Task<TResponseDto?> GetByIdAsync<TId>(TId id)
    {
        try
        {
            return await Http.GetFromJsonAsync<TResponseDto>($"{BaseEndpoint}/{id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to load {BaseEndpoint}/{id}: {ex.Message}");
            return default;
        }
    }

    public virtual async Task<TResponseDto?> CreateAsync(TCreateDto createDto)
    {
        try
        {
            var response = await Http.PostAsJsonAsync(BaseEndpoint, createDto);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<TResponseDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to create {BaseEndpoint}: {ex.Message}");
            return default;
        }
    }

    public virtual async Task<TResponseDto?> UpdateAsync<TId>(TId id, TUpdateDto updateDto)
    {
        try
        {
            var response = await Http.PutAsJsonAsync($"{BaseEndpoint}/{id}", updateDto);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<TResponseDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to update {BaseEndpoint}/{id}: {ex.Message}");
            return default;
        }
    }

    public virtual async Task<bool> DeleteAsync<TId>(TId id)
    {
        try
        {
            var response = await Http.DeleteAsync($"{BaseEndpoint}/{id}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to delete {BaseEndpoint}/{id}: {ex.Message}");
            return false;
        }
    }
}