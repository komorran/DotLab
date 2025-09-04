using Refit;

namespace DotLab.Clients.Base;

public abstract class IntegrationService
{
    protected static void EnsureSuccessOrThrow<T>(ApiResponse<T> resp, string action)
    {
        if (resp.IsSuccessStatusCode)
        {
            return;
        }

        var msg = ErrorText(resp);
        if (resp.Error != null)
        {
            throw resp.Error;
        }

        throw new HttpRequestException($"{action}: HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}. {msg}");
    }

    protected static string ErrorText<T>(ApiResponse<T> resp)
        => !string.IsNullOrWhiteSpace(resp.Error?.Content)
            ? resp.Error!.Content!
            : $"HTTP {(int)resp.StatusCode} {resp.ReasonPhrase}";
}