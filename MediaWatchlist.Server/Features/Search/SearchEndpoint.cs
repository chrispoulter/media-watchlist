using MediaWatchlist.Data;
using MediaWatchlist.Server.Common.Authentication;
using MediaWatchlist.Server.Common.Caching;
using MediaWatchlist.Server.Common.Infrastructure;
using MediaWatchlist.Server.Common.MediaProviders;
using MediaWatchlist.Server.Common.Validation;
using Microsoft.EntityFrameworkCore;

namespace MediaWatchlist.Server.Features.Search;

public class SearchEndpoint : IEndpoint
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapGet("/search", HandleAsync)
            .RequireAuthorization()
            .AddValidationFilter<SearchRequest>()
            .Produces<IEnumerable<SearchResultResponse>>()
            .WithTags(Tags.Search)
            .WithSummary("Search")
            .WithDescription(
                "Search for movies and TV shows, flagging any already in the current user's watchlist."
            );
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] SearchRequest request,
        IMediaProvider mediaProvider,
        ICacheService cacheService,
        CurrentUser currentUser,
        MediaWatchlistDbContext dbContext,
        CancellationToken cancellationToken
    )
    {
        var query = request.Query!.Trim().ToLowerInvariant();

        var results = await cacheService.GetOrCreateAsync(
            $"search:{mediaProvider.Source}:{query}",
            async token => await mediaProvider.SearchAsync(query, token),
            policyName: CachePolicies.Search,
            cancellationToken: CancellationToken.None
        );

        var externalIds = results.Select(m => m.ExternalId).Distinct().ToList();

        var watchlistItemIds = await dbContext
            .WatchlistItems.AsNoTracking()
            .Where(w =>
                w.UserId == currentUser.Id
                && w.Source == mediaProvider.Source
                && externalIds.Contains(w.ExternalId)
            )
            .ToDictionaryAsync(w => (w.ExternalId, w.MediaType), w => w.Id, cancellationToken);

        return Results.Ok(
            results.Select(m => new SearchResultResponse(
                mediaProvider.Source,
                m.ExternalId,
                m.MediaType,
                m.Title,
                m.PosterUrl,
                m.Overview,
                m.ReleaseDate,
                watchlistItemIds.TryGetValue((m.ExternalId, m.MediaType), out var id) ? id : null
            ))
        );
    }
}
