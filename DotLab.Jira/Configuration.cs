using Microsoft.Extensions.DependencyInjection;

namespace DotLab.Jira;

public static class Configuration
{
    public static IServiceCollection AddJiraOptions(this IServiceCollection services)
    {
        return services;
    }

    public static IServiceCollection AddJiraClients(this IServiceCollection services)
    {
        return services;
    }
}