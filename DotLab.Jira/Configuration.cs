using System.Text.Json;
using System.Text.Json.Serialization;
using DotLab.Jira.Clients;
using DotLab.Jira.Models;
using DotLab.Jira.Refit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace DotLab.Jira;

public static class Configuration
{
    public static IServiceCollection AddJiraOptions(this IServiceCollection services)
    {
        services
            .AddOptions<JiraOptions>()
            .BindConfiguration("Jira",
                binderOpts => binderOpts.ErrorOnUnknownConfiguration = true)
            .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), 
                "Jira:BaseUrl is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.PersonalAccessToken), 
                "Jira:PersonalAccessToken is required")
            .ValidateOnStart();
        
        return services;
    }

    public static IServiceCollection AddJiraClients(this IServiceCollection services)
    {
        var jsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        var refitSettings = new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer(jsonOptions)
        };

        services.AddTransient<JiraAuthHandler>();

        services
            .AddJiraRefitClient<IIssuesClient>(refitSettings)
            .AddScoped<JiraIssuesClient>()
            .AddJiraRefitClient<IVersionsClient>(refitSettings)
            .AddScoped<JiraVersionsClient>()
            .AddJiraRefitClient<IProjectsClient>(refitSettings)
            .AddScoped<JiraProjectsClient>();

        return services;
    }
    
    private static IServiceCollection AddJiraRefitClient<TClient>(
        this IServiceCollection services,
        RefitSettings settings) where TClient : class
    {
        services
            .AddRefitClient<TClient>(settings)
            .ConfigureJiraHttpClient();

        return services;
    }
    
    private static IHttpClientBuilder ConfigureJiraHttpClient(this IHttpClientBuilder builder) =>
        builder
            .ConfigureHttpClient((sp, c) =>
            {
                var options = sp.GetRequiredService<IOptions<JiraOptions>>().Value;
                c.BaseAddress = new Uri(options.BaseUrl!);
                c.Timeout = TimeSpan.FromSeconds(100);
            })
            .AddHttpMessageHandler<JiraAuthHandler>()
            .AddPolicyHandler(GetRetryPolicy())
            .AddPolicyHandler(GetTimeoutPolicy());

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy() =>
        HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(r => (int)r.StatusCode == 429)
            .WaitAndRetryAsync(3, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

    private static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy() =>
        Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(30));
}

public sealed class JiraAuthHandler(IOptionsMonitor<JiraOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = options.CurrentValue.PersonalAccessToken;
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Remove("Authorization");
            request.Headers.Add("Authorization", $"Bearer {token}");
        }
        return base.SendAsync(request, cancellationToken);
    }
}