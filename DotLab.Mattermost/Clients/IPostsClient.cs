using DotLab.Mattermost.Models.Posts;
using Refit;

namespace DotLab.Mattermost.Clients;

public interface IPostsClient
{
    /// <summary>
    /// Creates a new post in the specified channel.
    /// </summary>
    /// <param name="postCreateRequest">
    /// The request containing the necessary data to create the post, such as channel ID, message, optional root ID for threading, and optional file IDs.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the response of the created post including its ID, channel ID, root ID, message, and other details.
    /// </returns>
    [Post("/posts")]
    Task<PostCreateResponse> CreatePost([Body] PostCreateRequest postCreateRequest);

    /// <summary>
    /// Retrieves the details of a specific post by its ID.
    /// </summary>
    /// <param name="postId">
    /// The unique identifier of the post to retrieve.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the response with post details, including its ID, channel ID, root ID, message, metadata, and other relevant information.
    /// </returns>
    [Get("/posts/{postId}")]
    Task<PostGetResponse> GetPost([AliasAs("postId")] string postId);

    /// <summary>
    /// Updates an existing post in the specified channel with new data.
    /// </summary>
    /// <param name="postId">
    /// The unique identifier of the post to be updated.
    /// </param>
    /// <param name="postUpdateRequest">
    /// The request containing the updated post data, such as a new message, pinned status, and reaction details.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous operation. The task result contains the response of the updated post, including its ID, channel ID, root ID, original ID, and updated message.
    /// </returns>
    [Put("/posts/{postId}")]
    Task<PostUpdateResponse> UpdatePost(
        [AliasAs("postId")] string postId,
        [Body] PostUpdateRequest postUpdateRequest);
}