using DotLab.Mattermost.Models.Posts;
using Refit;

namespace DotLab.Mattermost.Clients;

public interface IPostsClient
{
    [Post("/posts")]
    Task<PostCreateResponse> CreatePostAsync(
        [Body] PostCreateRequest postCreateRequest,
        CancellationToken ct = default);

    [Get("/posts/{postId}")]
    Task<PostGetResponse> GetPostAsync(
        [AliasAs("postId")] string postId,
        CancellationToken ct = default);

    [Put("/posts/{postId}")]
    Task<PostUpdateResponse> UpdatePostAsync(
        [AliasAs("postId")] string postId,
        [Body] PostUpdateRequest postUpdateRequest,
        CancellationToken ct = default);
}