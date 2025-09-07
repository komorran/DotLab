using System.Net;
using DotLab.Clients.Base;
using DotLab.Clients.Base.Exceptions;
using DotLab.Mattermost.Abstractions;
using DotLab.Mattermost.Models.Posts;
using DotLab.Mattermost.Refit;

namespace DotLab.Mattermost.Clients;

public sealed class MattermostPostsClient(IPostsClient api) : IntegrationService, IMattermostPostsClient
{
    public async Task<PostCreateResponse> CreatePostAsync(PostCreateRequest request, CancellationToken ct = default)
    {
        var resp = await api.CreatePostAsync(request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Invalid create post request. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new HttpUnauthorizedException($"Unauthorized to create post. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to create post. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Resource for creating post not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"CREATE post");
        return resp.Content!;
    }

    public async Task<PostGetResponse?> GetPostAsync(string postId, CancellationToken ct = default)
    {
        var resp = await api.GetPostAsync(postId, ct);

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new HttpUnauthorizedException($"Unauthorized to get post {postId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to get post {postId}. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"GET post {postId}");
        return resp.Content!;
    }

    public async Task<PostUpdateResponse> UpdatePostAsync(string postId, PostUpdateRequest request,
        CancellationToken ct = default)
    {
        var resp = await api.UpdatePostAsync(postId, request, ct);

        if (resp.StatusCode == HttpStatusCode.BadRequest || (int)resp.StatusCode == 422)
        {
            throw new HttpBadRequestException($"Invalid update post request for {postId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new HttpUnauthorizedException($"Unauthorized to update post {postId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new HttpForbiddenException($"Forbidden to update post {postId}. {ErrorText(resp)}");
        }

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            throw new HttpNotFoundException($"Post {postId} not found. {ErrorText(resp)}");
        }

        EnsureSuccessOrThrow(resp, $"UPDATE post {postId}");
        return resp.Content!;
    }
}