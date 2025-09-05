using DotLab.Jobs.Filters.Notifications;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotLab.Jobs;

public static class Configuration
{
    public static IServiceCollection ConfigureHangfire(this IServiceCollection services,
        WebApplicationBuilder builder)
    {
        var cs = builder.Configuration.GetConnectionString("Hangfire")!;
        var schema = builder.Configuration["Hangfire:Schema"] ?? "hangfire";

        builder.Services.AddHangfire((sp, cfg) => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(opt =>
                    opt.UseNpgsqlConnection(cs),
                new PostgreSqlStorageOptions
                {
                    SchemaName = schema,
                    PrepareSchemaIfNecessary = true,
                    QueuePollInterval = TimeSpan.FromSeconds(5),
                    DistributedLockTimeout = TimeSpan.FromMinutes(10),
                    InvisibilityTimeout      = TimeSpan.FromMinutes(5)
                }
            )
            .UseFilter(new NotifyOnFailureFilter(sp.GetRequiredService<IServiceScopeFactory>()))
            .UseFilter(new NotifyOnRetryFilter(sp.GetRequiredService<IServiceScopeFactory>()))
        );

        builder.Services.AddHangfireServer(options => {
            options.WorkerCount = Math.Max(Environment.ProcessorCount, 2);
            options.Queues = builder.Configuration.GetSection("Hangfire:Queues").Get<string[]>() ?? ["default"];
        });
        
        return services;
    }
}