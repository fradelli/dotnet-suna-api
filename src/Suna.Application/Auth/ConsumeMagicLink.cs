using Suna.Application.Results;
using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>Turns a magic link into a session, and creates the account on the first sign-in.</summary>
public sealed class ConsumeMagicLink(
    IAuthTransaction transaction,
    IMagicLinkStore links,
    ISessionStore sessions,
    SessionOpener opener,
    TimeProvider clock)
{
    public Task<Result<SignedInSession>> ExecuteAsync(string token, CancellationToken cancellationToken) =>
        transaction.RunAsync(() => ConsumeAsync(OpaqueToken.Hash(token), cancellationToken), cancellationToken);

    private async Task<Result<SignedInSession>> ConsumeAsync(string tokenHash, CancellationToken cancellationToken)
    {
        // The invitation is locked before the link is read, so two clicks at the same time open one session.
        if (await links.FindEmailAsync(tokenHash, cancellationToken) is not { } email
            || await links.LockInvitationAsync(email, cancellationToken) is not { IsActive: true }
            || await links.FindAsync(tokenHash, cancellationToken) is not { } link)
        {
            return AuthErrors.InvalidMagicLink;
        }

        var now = clock.GetUtcNow();

        if (link.UsedAt is not null)
        {
            return AuthErrors.MagicLinkAlreadyUsed;
        }

        if (link.CancelledAt is not null)
        {
            return AuthErrors.MagicLinkSuperseded;
        }

        if (link.IsExpired(now))
        {
            return AuthErrors.MagicLinkExpired;
        }

        link.Use(now);

        var account = await sessions.FindAccountAsync(email, cancellationToken);

        if (account is null)
        {
            account = new Account(Guid.CreateVersion7(), email, now);
            sessions.Add(account);
        }

        return opener.Open(account, SessionSource.MagicLink, now);
    }
}
