using FluentValidation;
using MediaWatchlist.Data.WatchlistItems;
using MediaWatchlist.Server.Common.Validation;

namespace MediaWatchlist.Server.Features.Watchlist.AddToWatchlist;

public record AddToWatchlistRequest(
    string Source,
    string ExternalId,
    MediaType? MediaType,
    string Title,
    string? PosterUrl,
    string? Overview,
    DateOnly? ReleaseDate
);

public class AddToWatchlistRequestValidator : AbstractValidator<AddToWatchlistRequest>
{
    public AddToWatchlistRequestValidator()
    {
        RuleFor(x => x.Source).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ExternalId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MediaType).NotNull().IsInEnum();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
        RuleFor(x => x.PosterUrl).MaximumLength(2048).HttpUrl();
        RuleFor(x => x.Overview).MaximumLength(5000);
    }
}
