namespace Suna.Application.Auth;

/// <summary>
/// Holds the requests until a background worker runs <see cref="SendMagicLink"/>. The response leaves before the
/// invitation check, so neither its body nor its duration reveals who is invited (SU-BR-008).
/// </summary>
public interface IMagicLinkRequests
{
    /// <summary>Returns false when too many requests wait.</summary>
    bool TryAdd(string email);
}
