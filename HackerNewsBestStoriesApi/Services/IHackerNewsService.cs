using HackerNewsBestStoriesApi.Models;

namespace HackerNewsBestStoriesApi.Services;

public interface IHackerNewsService
{
    Task<IReadOnlyCollection<BestStoryResponse>> GetBestStoriesAsync(int n, CancellationToken cancellationToken = default);
}
