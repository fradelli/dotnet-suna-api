namespace Suna.Api.Http;

/// <summary>
/// Reads the client address that the hosting proxy adds. Turn it on only behind one proxy:
/// otherwise a client chooses its own address and escapes the rate limit.
/// </summary>
internal sealed class ProxyOptions
{
    public const string SectionName = "Proxy";

    public bool TrustForwardedHeaders { get; init; }
}
