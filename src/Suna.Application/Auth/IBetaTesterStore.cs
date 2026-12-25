using Suna.Domain.Auth;

namespace Suna.Application.Auth;

public interface IBetaTesterStore
{
    void Add(BetaInvitation invitation);

    Task<BetaTesterData> CountAsync(string email, CancellationToken cancellationToken);

    /// <summary>Deletes every row about the email.</summary>
    Task DeleteAsync(string email, CancellationToken cancellationToken);
}

/// <summary>How many rows each table has about one email.</summary>
public sealed record BetaTesterData(
    int Invitations,
    int MagicLinks,
    int Accounts,
    int ExternalIdentities,
    int Sessions,
    int PlayerProfiles);
