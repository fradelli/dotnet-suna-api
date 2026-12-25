using Suna.Domain.Auth;

namespace Suna.Application.Auth;

public interface IMagicLinkStore
{
    /// <summary>
    /// Makes every other sign-in, link request, and revocation of the email wait for the end of the transaction.
    /// </summary>
    Task<BetaInvitation?> LockInvitationAsync(string email, CancellationToken cancellationToken);

    /// <summary>Finds the email of a link, without a lock.</summary>
    Task<string?> FindEmailAsync(string tokenHash, CancellationToken cancellationToken);

    Task<MagicLink?> FindAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Cancels the unused links of the email.</summary>
    Task CancelAsync(string email, DateTimeOffset now, CancellationToken cancellationToken);

    void Add(MagicLink link);
}
