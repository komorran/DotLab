using DotLab.API.Models;
using VaultSharp.Extensions.Configuration;
using VaultSharp.V1.AuthMethods.AppRole;

namespace DotLab.API;

public static class VaultConfiguration
{
    public static IServiceCollection AddVaultBootstrapOptions(
        this IServiceCollection services)
    {
        services
            .AddOptions<VaultBootstrapOptions>()
            .BindConfiguration("Vault",
                binderOpts => binderOpts.ErrorOnUnknownConfiguration = true)
            .Validate(o => !string.IsNullOrWhiteSpace(o.BaseUrl),
                "Vault:BaseUrl is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.RoleId),
                "Vault:RoleId is required")
            .Validate(o => !string.IsNullOrWhiteSpace(o.SecretId),
                "Vault:SecretId is required")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection ConfigureVault(this IServiceCollection services, WebApplicationBuilder builder)
    {
        var vaultOptions = builder.Configuration
            .GetSection("Vault")
            .Get<VaultBootstrapOptions>() ?? throw new Exception("Vault bootstrap options are not configured");

        var auth = new AppRoleAuthMethodInfo(vaultOptions.RoleId, vaultOptions.SecretId);

        // общий префикс
        builder.Configuration.AddVaultConfiguration(
            () => new VaultOptions(
                vaultOptions.BaseUrl,
                auth,
                reloadOnChange: vaultOptions.ReloadOnChange,
                reloadCheckIntervalSeconds: vaultOptions.ReloadSeconds),
            vaultOptions.AppAlias,
            vaultOptions.Mount);

        // специфично для окружения (Development/Production и т.п.)
        builder.Configuration.AddVaultConfiguration(
            () => new VaultOptions(vaultOptions.BaseUrl, auth),
            $"{vaultOptions.AppAlias}/{builder.Environment.EnvironmentName}",
            vaultOptions.Mount);

        if (vaultOptions.ReloadOnChange)
        {
            builder.Services.AddHostedService<VaultChangeWatcher>();
        }

        return services;
    }
}