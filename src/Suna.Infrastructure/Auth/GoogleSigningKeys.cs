using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Suna.Application.Auth;
using Suna.Application.Results;

namespace Suna.Infrastructure.Auth;

/// <summary>Keeps the public keys of Google in memory and downloads them again when they change.</summary>
internal sealed partial class GoogleSigningKeys(
    HttpMessageHandler handler,
    TimeProvider clock,
    ILogger<GoogleSigningKeys> logger) : IDisposable
{
    private static readonly Uri _address = new("https://www.googleapis.com/oauth2/v3/certs");
    private static readonly TimeSpan _lifetime = TimeSpan.FromHours(1);

    /// <summary>How long a known key still works while the downloads fail.</summary>
    private static readonly TimeSpan _outageLifetime = TimeSpan.FromHours(6);

    /// <summary>Tokens with an invented key ID cause at most one download in this time.</summary>
    private static readonly TimeSpan _minimumInterval = TimeSpan.FromMinutes(1);

    /// <summary>Short, so sign-in returns soon after Google does.</summary>
    private static readonly TimeSpan _failureInterval = TimeSpan.FromSeconds(5);

    private readonly HttpClient _http = new(handler) { Timeout = TimeSpan.FromSeconds(5) };
    private readonly SemaphoreSlim _download = new(1);

    private volatile KeySet? _current;
    private DateTimeOffset _nextDownload;

    public void Dispose()
    {
        _http.Dispose();
        _download.Dispose();
    }

    public async Task<Result<SecurityKey>> FindAsync(string id, CancellationToken cancellationToken)
    {
        if (IsFresh(_current, id))
        {
            return Find(_current, id);
        }

        await _download.WaitAsync(cancellationToken);

        try
        {
            // Another request can have downloaded the keys, or failed, during the wait.
            if (!IsFresh(_current, id) && clock.GetUtcNow() >= _nextDownload)
            {
                await DownloadAsync();
            }

            return Find(_current, id);
        }
        finally
        {
            _download.Release();
        }
    }

    /// <summary>Does not stop with the request that started it, because other requests wait for the result.</summary>
    private async Task DownloadAsync()
    {
        try
        {
            var json = await _http.GetStringAsync(_address, CancellationToken.None);
            _current = new KeySet(new JsonWebKeySet(json).GetSigningKeys(), clock.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            _nextDownload = clock.GetUtcNow() + _failureInterval;
            LogFailure(exception.GetType().FullName);
        }
    }

    private Result<SecurityKey> Find(KeySet? keys, string id)
    {
        if (keys?.Find(id) is { } key && clock.GetUtcNow() - keys.DownloadedAt < _outageLifetime)
        {
            return key;
        }

        return IsFresh(keys, id) ? AuthErrors.InvalidGoogleCredential : AuthErrors.GoogleUnavailable;
    }

    private bool IsFresh(KeySet? keys, string id) =>
        keys is not null
        && clock.GetUtcNow() - keys.DownloadedAt < (keys.Find(id) is null ? _minimumInterval : _lifetime);

    [LoggerMessage(Level = LogLevel.Error, Message = "The keys of Google could not be read: {ExceptionType}")]
    private partial void LogFailure(string? exceptionType);

    private sealed record KeySet(IList<SecurityKey> Keys, DateTimeOffset DownloadedAt)
    {
        public SecurityKey? Find(string id) => Keys.FirstOrDefault(key => key.KeyId == id);
    }
}
