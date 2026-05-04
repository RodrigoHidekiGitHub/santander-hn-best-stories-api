using HackerNewsBestStoriesApi.Models;
using HackerNewsBestStoriesApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HackerNewsBestStoriesApi.Controllers;

[ApiController]
[Route("api/stories")]
[Produces("application/json")]
public class StoriesController : ControllerBase
{
    private readonly IHackerNewsService _hackerNewsService;

    public StoriesController(IHackerNewsService hackerNewsService)
    {
        _hackerNewsService = hackerNewsService;
    }

    [HttpGet("best")]
    [ProducesResponseType(typeof(IReadOnlyCollection<BestStoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyCollection<BestStoryResponse>>> GetBestStories(
        [FromQuery] int n = 10,
        CancellationToken cancellationToken = default)
    {
        if (n <= 0)
        {
            return BadRequest("The query parameter 'n' must be greater than zero.");
        }

        var stories = await _hackerNewsService.GetBestStoriesAsync(n, cancellationToken);
        return Ok(stories);
    }
}
