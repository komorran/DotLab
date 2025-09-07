using System.Text.Json;
using System.Text.Json.Serialization;
using DotLab.Mattermost.Abstractions;
using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models;
using DotLab.Mattermost.Refit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace DotLab.Mattermost;

public static class Configuration
{
    public static IServiceCollection AddMattermostOptions(this IServiceCollection services)
    {
        services
            .AddOptions<MattermostOptions>()
            .BindConfiguration("Mattermost",
                binderOpts => binderOpts.ErrorOnUnknownConfiguration = true)
            .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), 
                "Mattermost:BaseUrl is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.PersonalAccessToken), 
                "Mattermost:PersonalAccessToken is required")
            .ValidateOnStart();
        
        return services;
    }

    public static IServiceCollection AddMattermostClients(this IServiceCollection services)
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

        services.AddTransient<MattermostAuthHandler>();

        services
            .AddMattermostRefitClient<IPostsClient>(refitSettings)
            .AddScoped<MattermostPostsClient>()
            .AddScoped<IMattermostPostsClient>(provider => provider.GetRequiredService<MattermostPostsClient>());

        return services;
    }
    
    private static IServiceCollection AddMattermostRefitClient<TClient>(
        this IServiceCollection services,
        RefitSettings settings) where TClient : class
    {
        services
            .AddRefitClient<TClient>(settings)
            .ConfigureMattermostHttpClient();

        return services;
    }
    
    private static IHttpClientBuilder ConfigureMattermostHttpClient(this IHttpClientBuilder builder) =>
        builder
            .ConfigureHttpClient((sp, c) =>
            {
                var options = sp.GetRequiredService<IOptions<MattermostOptions>>().Value;
                c.BaseAddress = new Uri(options.BaseUrl!);
                c.Timeout = TimeSpan.FromSeconds(100);
            })
            .AddHttpMessageHandler<MattermostAuthHandler>()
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

public sealed class MattermostAuthHandler(IOptionsMonitor<MattermostOptions> options) : DelegatingHandler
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