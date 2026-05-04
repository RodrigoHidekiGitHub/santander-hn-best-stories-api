using System.Text.Json;
using HackerNewsBestStoriesApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace HackerNewsBestStoriesApi.Services;

public class HackerNewsService : IHackerNewsService
{
    private const string BestStoryIdsCacheKey = "hn_best_story_ids";
    private const int MaxParallelRequests = 10;
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly SemaphoreSlim _semaphore = new(MaxParallelRequests, MaxParallelRequests);
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public HackerNewsService(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _cache = cache;
    }

    public async Task<IReadOnlyCollection<BestStoryResponse>> GetBestStoriesAsync(int n, CancellationToken cancellationToken = default)
    {
        if (n <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(n), "n must be greater than zero.");
        }

        var ids = await GetBestStoryIdsAsync(cancellationToken);

        var candidateIds = ids.Take(Math.Max(n * 3, n)).ToArray();
        var tasks = candidateIds.Select(id => GetStoryByIdAsync(id, cancellationToken));
        var items = await Task.WhenAll(tasks);

        var stories = items
            .Where(item => item is not null && item.Type == "story")
            .Select(item => new BestStoryResponse
            {
                Title = item!.Title ?? string.Empty,
                Uri = item.Url,
                PostedBy = item.By ?? string.Empty,
                Time = DateTimeOffset.FromUnixTimeSeconds(item.Time),
                Score = item.Score,
                CommentCount = item.Descendants
            })
            .OrderByDescending(story => story.Score)
            .Take(n)
            .ToList();

        return stories;
    }

    private async Task<IReadOnlyCollection<int>> GetBestStoryIdsAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(BestStoryIdsCacheKey, out IReadOnlyCollection<int>? cachedIds) && cachedIds is not null)
        {
            return cachedIds;
        }

        using var response = await _httpClient.GetAsync("beststories.json", cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var ids = await JsonSerializer.DeserializeAsync<int[]>(stream, _jsonOptions, cancellationToken) ?? Array.Empty<int>();

        _cache.Set(BestStoryIdsCacheKey, ids, TimeSpan.FromMinutes(2));

        return ids;
    }

    private async Task<HackerNewsItem?> GetStoryByIdAsync(int id, CancellationToken cancellationToken)
    {
        var cacheKey = $"hn_story_{id}";

        if (_cache.TryGetValue(cacheKey, out HackerNewsItem? cachedItem) && cachedItem is not null)
        {
            return cachedItem;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(cacheKey, out cachedItem) && cachedItem is not null)
            {
                return cachedItem;
            }

            using var response = await _httpClient.GetAsync($"item/{id}.json", cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var item = await JsonSerializer.DeserializeAsync<HackerNewsItem>(stream, _jsonOptions, cancellationToken);

            if (item is not null)
            {
                _cache.Set(cacheKey, item, TimeSpan.FromMinutes(5));
            }

            return item;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
