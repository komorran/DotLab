using DotLab.Mattermost.Models.Posts;
using Refit;

namespace DotLab.Mattermost.Clients;

public interface IPostsClient
{
    [Post("/posts")]
    Task<ApiResponse<PostCreateResponse>> CreatePostAsync(
        [Body] PostCreateRequest postCreateRequest,
        CancellationToken ct = default);

    [Get("/posts/{postId}")]
    Task<ApiResponse<PostGetResponse>> GetPostAsync(
        [AliasAs("postId")] string postId,
        CancellationToken ct = default);

    [Put("/posts/{postId}")]
    Task<ApiResponse<PostUpdateResponse>> UpdatePostAsync(
        [AliasAs("postId")] string postId,
        [Body] PostUpdateRequest postUpdateRequest,
        CancellationToken ct = default);
}