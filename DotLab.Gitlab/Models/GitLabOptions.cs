namespace DotLab.Gitlab.Models;

public sealed record GitLabOptions
{
    public required string BaseUrl { get; init; }
    public required string PersonalAccessToken { get; init; }
}