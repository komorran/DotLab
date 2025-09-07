using DotLab.Mattermost.Models.Posts;

namespace DotLab.Mattermost.Abstractions;

public interface IMattermostPostsClient
{
    Task<PostCreateResponse> CreatePostAsync(PostCreateRequest request, CancellationToken ct = default);
    Task<PostGetResponse?> GetPostAsync(string postId, CancellationToken ct = default);
    Task<PostUpdateResponse> UpdatePostAsync(string postId, PostUpdateRequest request, CancellationToken ct = default);
}