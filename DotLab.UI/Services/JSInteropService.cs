using Microsoft.JSInterop;

namespace DotLab.UI.Services;

public class JSInteropService
{
    private readonly IJSRuntime _jsRuntime;

    public JSInteropService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<bool> ConfirmAsync(string message)
    {
        try
        {
            return await _jsRuntime.InvokeAsync<bool>("confirm", message);
        }
        catch (JSException)
        {
            // JavaScript not available during prerendering, return false for safety
            Console.WriteLine("JavaScript not available for confirmation dialog");
            return false;
        }
    }

    public async Task ConvertToLocalTimezoneAsync()
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("convertToLocalTimezone");
        }
        catch (JSException)
        {
            // JavaScript not available during prerendering, ignore
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to convert to local timezone: {ex.Message}");
        }
    }
}