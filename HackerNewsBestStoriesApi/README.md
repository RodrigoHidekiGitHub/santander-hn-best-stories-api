# Hacker News Best Stories API

A simple ASP.NET Core Web API that returns the best `n` stories from the official Hacker News API, ordered by score in descending order.

## Requirements

- .NET 8 SDK

## How to run

```bash
dotnet restore
dotnet run --project HackerNewsBestStoriesApi/HackerNewsBestStoriesApi.csproj
```

The API will start locally and Swagger will be available at:

```text
http://localhost:5078/swagger
```

## Endpoint

```http
GET /api/stories/best?n=10
```

## Example response

```json
[
  {
    "title": "A uBlock Origin update was rejected from the Chrome Web Store",
    "uri": "https://github.com/uBlockOrigin/uBlock-issues/issues/745",
    "postedBy": "ismaildonmez",
    "time": "2019-10-12T13:43:01+00:00",
    "score": 1716,
    "commentCount": 572
  }
]
```

## Assumptions

- The source of truth for the best stories is the official Hacker News API.
- The endpoint returns story items only.
- If `n` is greater than zero, the API returns up to `n` stories.
- The result is always sorted by score in descending order.

## Performance considerations

To avoid overloading the Hacker News API and to support a large number of requests efficiently:

- The list of best story IDs is cached in memory for 2 minutes.
- Individual story details are cached in memory for 5 minutes.
- Concurrent outbound requests are limited with `SemaphoreSlim`.
- `HttpClient` is managed through dependency injection.

## Improvements I would add with more time

- Unit and integration tests
- Distributed cache such as Redis for multi-instance deployments
- Retry / circuit breaker policies with Polly
- Structured logging and metrics
- Request validation and configurable limits for `n`
