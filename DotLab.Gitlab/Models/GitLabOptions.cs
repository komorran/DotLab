namespace DotLab.Gitlab.Models;

public record GitLabOptions
{
    public string? BaseUrl { get; init; }
    public string? PersonalAccessToken { get; init; }
}