using MediaWatchlist.Data.WatchlistItems;

namespace MediaWatchlist.Server.Features.Search;

public record SearchResultResponse(
    string Source,
    string ExternalId,
    MediaType MediaType,
    string Title,
    string? PosterUrl,
    string? Overview,
    DateOnly? ReleaseDate,
    int? WatchlistItemId
);
