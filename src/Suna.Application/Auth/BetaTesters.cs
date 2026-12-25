using Suna.Domain.Auth;

namespace Suna.Application.Auth;

/// <summary>Manages who can sign in during the closed Beta (SU-BR-006) and their data (SU-BR-071).</summary>
public sealed class BetaTesters(
    IAuthTransaction transaction,
    IBetaTesterStore testers,
    IMagicLinkStore links,
    ISessionStore sessions,
    TimeProvider clock)
{
    /// <summary>Invites an email, or gives access back to a revoked one. Its old sessions stay ended.</summary>
    public Task InviteAsync(string email, CancellationToken cancellationToken)
    {
        var address = EmailNormalizer.Normalize(email);

        return transaction.RunAsync(
            async () =>
            {
                var invitation = await links.LockInvitationAsync(address, cancellationToken);

                if (invitation is null)
                {
                    testers.Add(new BetaInvitation(Guid.CreateVersion7(), address, clock.GetUtcNow()));
                }

                invitation?.Reactivate();

                return true;
            },
            cancellationToken);
    }

    /// <summary>Ends the invitation, the unused links, and the sessions. Returns false without an invitation.</summary>
    public Task<bool> RevokeAsync(string email, CancellationToken cancellationToken)
    {
        var address = EmailNormalizer.Normalize(email);

        return transaction.RunAsync(
            async () =>
            {
                if (await links.LockInvitationAsync(address, cancellationToken) is not { } invitation)
                {
                    return false;
                }

                var now = clock.GetUtcNow();
                invitation.Revoke(now);
                await links.CancelAsync(address, now, cancellationToken);

                if (await sessions.FindAccountAsync(address, cancellationToken) is { } account)
                {
                    await sessions.RevokeSessionsAsync(account.Id, now, cancellationToken);
                }

                return true;
            },
            cancellationToken);
    }

    public Task<BetaTesterData> LocateAsync(string email, CancellationToken cancellationToken) =>
        testers.CountAsync(EmailNormalizer.Normalize(email), cancellationToken);

    /// <summary>Deletes the invitation, the links, and the account with everything it owns, for good.</summary>
    public Task DeleteDataAsync(string email, CancellationToken cancellationToken)
    {
        var address = EmailNormalizer.Normalize(email);

        return transaction.RunAsync(
            async () =>
            {
                await links.LockInvitationAsync(address, cancellationToken);
                await testers.DeleteAsync(address, cancellationToken);

                return true;
            },
            cancellationToken);
    }
}
