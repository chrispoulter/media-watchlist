namespace MediaWatchlist.Server.Common.MediaProviders;

public interface IMediaProvider
{
    string Source { get; }

    Task<IReadOnlyList<ProviderMedia>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default
    );
}
