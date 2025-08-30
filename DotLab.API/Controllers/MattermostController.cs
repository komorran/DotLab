using DotLab.Mattermost.Clients;
using DotLab.Mattermost.Models.Posts;
using Microsoft.AspNetCore.Mvc;

namespace DotLab.API.Controllers;

[ApiController]
[Route("[controller]/mattermost")]
public class MattermostController(IPostsClient postsClient) : ControllerBase
{
    [HttpPost("/createPost")]
    public async Task<PostCreateResponse> CreatePost()
    {
        return await postsClient.CreatePost(new PostCreateRequest
        {
            ChannelId = "dshpbo639fru8b68hgduxpemya",
            Message = "Hello from DotLab"       
        });
    }
    
    [HttpGet("/getPost")]
    public async Task<PostGetResponse> GetPost()
    {
        return await postsClient.GetPost("ka87jg9xkjgzjqhzgunwicpfih");
    }
}