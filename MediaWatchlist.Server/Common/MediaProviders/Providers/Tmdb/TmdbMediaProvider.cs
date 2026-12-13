using System.Globalization;
using System.Net;
using System.Text.Json;
using MediaWatchlist.Data.WatchlistItems;
using Microsoft.Extensions.Options;

namespace MediaWatchlist.Server.Common.MediaProviders.Providers.Tmdb;

public class TmdbMediaProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<TmdbSettings> settings,
    TmdbRateLimiter rateLimiter,
    ILogger<TmdbMediaProvider> logger
) : IMediaProvider
{
    public const string HttpClientName = "Tmdb";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private readonly TmdbSettings _settings = settings.Value;

    public string Source => "tmdb";

    public async Task<IReadOnlyList<ProviderMedia>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default
    )
    {
        if (!rateLimiter.TryAcquire())
        {
            logger.LogWarning("Skipped TMDB search for {Query} as the rate limit was hit", query);

            throw new HttpRequestException(
                "TMDB rate limit exceeded.",
                null,
                HttpStatusCode.TooManyRequests
            );
        }

        var httpClient = httpClientFactory.CreateClient(HttpClientName);

        using var response = await httpClient.GetAsync(
            $"search/multi?query={Uri.EscapeDataString(query)}",
            cancellationToken
        );

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "TMDB search failed for {Query} with {StatusCode} {ReasonPhrase}",
                query,
                (int)response.StatusCode,
                response.ReasonPhrase
            );
        }

        response.EnsureSuccessStatusCode();

        var data = await response.Content.ReadFromJsonAsync<TmdbSearchResponse>(
            JsonOptions,
            cancellationToken
        );

        return
        [
            .. (data?.Results ?? [])
                .Where(item => item.MediaType is TmdbMediaType.Movie or TmdbMediaType.TvShow)
                .Select(item => new ProviderMedia(
                    item.Id.ToString(CultureInfo.InvariantCulture),
                    item.MediaType == TmdbMediaType.Movie ? MediaType.Movie : MediaType.TvShow,
                    (item.Title ?? item.Name)!,
                    string.IsNullOrEmpty(item.PosterPath)
                        ? null
                        : new Uri(_settings.ImageUrl, item.PosterPath.TrimStart('/')).ToString(),
                    string.IsNullOrWhiteSpace(item.Overview) ? null : item.Overview,
                    ParseDate(item.ReleaseDate ?? item.FirstAirDate)
                )),
        ];
    }

    private static DateOnly? ParseDate(string? value) =>
        DateOnly.TryParseExact(
            value,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date
        )
            ? date
            : null;

    private record TmdbSearchResponse(IReadOnlyList<TmdbSearchResult> Results);

    private record TmdbSearchResult(
        int Id,
        string MediaType,
        string? Title,
        string? Name,
        string? PosterPath,
        string? Overview,
        string? ReleaseDate,
        string? FirstAirDate
    );

    private static class TmdbMediaType
    {
        public const string Movie = "movie";
        public const string TvShow = "tv";
    }
}
