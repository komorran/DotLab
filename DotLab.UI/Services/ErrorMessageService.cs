using System.Net;

namespace DotLab.UI.Services;

public static class ErrorMessageService
{
    public static string GetUserFriendlyErrorMessage(Exception ex, string operation)
    {
        return ex switch
        {
            HttpRequestException httpEx => GetHttpErrorMessage(httpEx, operation),
            TaskCanceledException => $"The {operation} operation timed out. Please try again.",
            UnauthorizedAccessException => $"You don't have permission to {operation}.",
            ArgumentException => $"Invalid data provided for {operation}.",
            InvalidOperationException => $"Cannot {operation} at this time. Please try again later.",
            _ => $"Failed to {operation}. Please try again or contact support if the problem persists."
        };
    }

    private static string GetHttpErrorMessage(HttpRequestException ex, string operation)
    {
        var message = ex.Message.ToLower();
        
        if (message.Contains("404") || message.Contains("not found"))
            return $"The requested resource for {operation} was not found.";
            
        if (message.Contains("401") || message.Contains("unauthorized"))
            return $"You are not authorized to {operation}.";
            
        if (message.Contains("403") || message.Contains("forbidden"))
            return $"Access forbidden for {operation}.";
            
        if (message.Contains("409") || message.Contains("conflict"))
            return $"There was a conflict while trying to {operation}. The data may have been changed by another user.";
            
        if (message.Contains("422") || message.Contains("validation"))
            return $"The data provided for {operation} is invalid. Please check your input.";
            
        if (message.Contains("500") || message.Contains("internal server error"))
            return $"A server error occurred while trying to {operation}. Please try again later.";
            
        if (message.Contains("503") || message.Contains("service unavailable"))
            return $"The service is temporarily unavailable. Please try to {operation} again later.";
        
        return $"Network error occurred while trying to {operation}. Please check your connection and try again.";
    }
}