namespace DotLab.Gitlab.Models;

public record GitLabOptions
{
    public required string BaseUrl { get; init; }
    public required string PersonalAccessToken { get; init; }
}