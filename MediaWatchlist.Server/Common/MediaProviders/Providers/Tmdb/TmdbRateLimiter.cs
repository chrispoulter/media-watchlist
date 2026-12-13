using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace MediaWatchlist.Server.Common.MediaProviders.Providers.Tmdb;

public sealed class TmdbRateLimiter : IDisposable
{
    private readonly RateLimiter _limiter;

    public TmdbRateLimiter(IOptions<TmdbSettings> tmdbSettings)
    {
        _limiter = new SlidingWindowRateLimiter(
            new SlidingWindowRateLimiterOptions
            {
                PermitLimit = tmdbSettings.Value.RateLimit.PermitLimit,
                Window = tmdbSettings.Value.RateLimit.Window,
                SegmentsPerWindow = 6,
                QueueLimit = 0,
            }
        );
    }

    public bool TryAcquire()
    {
        using var lease = _limiter.AttemptAcquire();

        return lease.IsAcquired;
    }

    public void Dispose()
    {
        _limiter.Dispose();
    }
}
