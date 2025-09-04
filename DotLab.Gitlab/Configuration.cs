using System.Text.Json;
using System.Text.Json.Serialization;
using DotLab.Gitlab.Clients;
using DotLab.Gitlab.Models;
using DotLab.Gitlab.Services;
using DotLab.Gitlab.Services.Git;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Extensions.Http;
using Refit;

namespace DotLab.Gitlab;

public static class Configuration
{
    public static IServiceCollection AddGitLabOptions(
        this IServiceCollection services)
    {
        services
            .AddOptions<GitLabOptions>()
            .BindConfiguration("GitLab",
                binderOpts => binderOpts.ErrorOnUnknownConfiguration = true)
            .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl), 
                "GitLab:BaseUrl is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.PersonalAccessToken), 
                "GitLab:PersonalAccessToken is required")
            .ValidateOnStart();
        
        return services;
    }
    
    public static IServiceCollection AddGitLabClients(this IServiceCollection services)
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

        services.AddTransient<GitLabAuthHandler>();

        services
            .AddTransient<IGitRepositoryService, GitRepositoryService>()
            .AddGitLabRefitClient<IMergeRequestsClient>(refitSettings)
            .AddScoped<MergeRequestsService>()
            .AddGitLabRefitClient<IPipelinesClient>(refitSettings)
            .AddScoped<PipelinesService>()
            .AddGitLabRefitClient<IJobsClient>(refitSettings)
            .AddScoped<JobsService>()
            .AddGitLabRefitClient<IBranchesClient>(refitSettings)
            .AddScoped<BranchesService>();

        return services;
    }
    
    private static IServiceCollection AddGitLabRefitClient<TClient>(
        this IServiceCollection services,
        RefitSettings settings) where TClient : class
    {
        services
            .AddRefitClient<TClient>(settings)
            .ConfigureGitLabHttpClient();

        return services;
    }
    
    private static IHttpClientBuilder ConfigureGitLabHttpClient(this IHttpClientBuilder builder) =>
        builder
            .ConfigureHttpClient((sp, c) =>
            {
                var options = sp.GetRequiredService<IOptions<GitLabOptions>>().Value;
                c.BaseAddress = new Uri(options.BaseUrl!);
                c.Timeout = TimeSpan.FromSeconds(100);
            })
            .AddHttpMessageHandler<GitLabAuthHandler>()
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

public sealed class GitLabAuthHandler(IOptionsMonitor<GitLabOptions> options) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = options.CurrentValue.PersonalAccessToken;
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Remove("Private-Token");
            request.Headers.Add("Private-Token", token);
        }
        return base.SendAsync(request, cancellationToken);
    }
}