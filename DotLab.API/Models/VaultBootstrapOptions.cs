namespace DotLab.API.Models;

public sealed record VaultBootstrapOptions
{
    public required string BaseUrl { get; init; }

    public required string RoleId { get; init; }

    public required string SecretId { get; init; }

    public required string Mount { get; init; }

    public required string AppAlias { get; init; }

    public bool ReloadOnChange { get; init; } = true;

    public int ReloadSeconds { get; init; } = 60;
}