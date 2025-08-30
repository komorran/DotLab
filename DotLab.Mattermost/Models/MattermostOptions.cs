namespace DotLab.Mattermost.Models;

public sealed record MattermostOptions
{
    public required string BaseUrl { get; init; }

    public required string PersonalAccessToken { get; init; }
}