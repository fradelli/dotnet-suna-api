using Microsoft.IdentityModel.Tokens;

namespace Suna.Infrastructure.Auth;

/// <summary>Keeps the public keys of Google in memory and downloads them again when they change.</summary>
internal sealed class GoogleSigningKeys(HttpMessageHandler handler, TimeProvider clock) : IDisposable
{
    private static readonly Uri _address = new("https://www.googleapis.com/oauth2/v3/certs");
    private static readonly TimeSpan _lifetime = TimeSpan.FromHours(1);

    /// <summary>Tokens with an invented key ID cause at most one download in this time.</summary>
    private static readonly TimeSpan _minimumInterval = TimeSpan.FromMinutes(1);

    private readonly HttpClient _http = new(handler) { Timeout = TimeSpan.FromSeconds(5) };
    private readonly SemaphoreSlim _download = new(1);

    private volatile KeySet? _current;

    public void Dispose()
    {
        _http.Dispose();
        _download.Dispose();
    }

    /// <summary>Returns null when Google has no such key. Throws when the download fails.</summary>
    public async Task<SecurityKey?> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (IsFresh(_current, id))
        {
            return _current!.Find(id);
        }

        await _download.WaitAsync(cancellationToken);

        try
        {
            // Another request can have downloaded the keys during the wait.
            if (!IsFresh(_current, id))
            {
                var json = await _http.GetStringAsync(_address, cancellationToken);
                _current = new KeySet(new JsonWebKeySet(json).GetSigningKeys(), clock.GetUtcNow());
            }

            return _current!.Find(id);
        }
        finally
        {
            _download.Release();
        }
    }

    private bool IsFresh(KeySet? keys, string id) =>
        keys is not null
        && clock.GetUtcNow() - keys.DownloadedAt < (keys.Find(id) is null ? _minimumInterval : _lifetime);

    private sealed record KeySet(IList<SecurityKey> Keys, DateTimeOffset DownloadedAt)
    {
        public SecurityKey? Find(string id) => Keys.FirstOrDefault(key => key.KeyId == id);
    }
}
